using Aspire.Hosting.Docker.Resources.ServiceNodes;
using Rotamo.AppHost.Compose;
using Rotamo.AppHost.Enums;
using Rotamo.AppHost.Extensions;
using Rotamo.AppHost.Profiles;

var builder = DistributedApplication.CreateBuilder(args);

// "--profile <name>" starts one service with only what it needs; the default starts everything (see RunProfiles).
var profile = RunProfiles.FromArguments(args);

// "aspire publish -o deploy/compose" generates the Compose file from this same model. What Compose needs and the model
// does not say (healthchecks, host ports, image builds) is set on each resource with PublishToCompose.
builder.AddRotamoComposeEnvironment();

// Local infrastructure. Every resource listens on a fixed host port, so tools and the generated Compose file can rely
// on the same addresses. Image tags are pinned: a new tag is a reviewed change.
//
// Containers with a persistent lifetime and a data volume survive AppHost restarts. Their passwords are parameters:
// appsettings.Development.json has development values, so the first run needs no manual step, and the AppHost user
// secrets (Parameters:<name>) override them. Changing a password after the first run requires removing the container
// and its volume, because the server keeps the original one.

var sqlPassword = builder.AddParameter("sql-password", secret: true);

var sql = builder.AddSqlServer("sql", sqlPassword, port: 14333)
    .WithImageTag("2025-CU9-ubuntu-24.04")
    .WithDataVolume("rotamo-sql-data")
    .WithLifetime(ContainerLifetime.Persistent)
    .PublishToCompose(ComposeHealthchecks.SqlServer, ["14333:1433"]);

var redis = profile.Includes(AppHostResource.Redis)
    ? builder.AddRedis("redis", port: 6380)
        .WithImageTag("8.12.2")
        .WithDataVolume("rotamo-redis-data")
        .WithLifetime(ContainerLifetime.Persistent)
        .PublishToCompose(ComposeHealthchecks.Redis, ["6380:6379"])
    : null;

var rabbitMqUser = builder.AddParameter("rabbitmq-user", secret: true);
var rabbitMqPassword = builder.AddParameter("rabbitmq-password", secret: true);

var rabbitMq = builder.AddRabbitMQ("rabbitmq", rabbitMqUser, rabbitMqPassword, port: 5672)
    .WithManagementPlugin(port: 15672)
    .WithImageTag("4.4.1-management")
    .WithDataVolume("rotamo-rabbitmq-data")
    .WithLifetime(ContainerLifetime.Persistent)
    // RabbitMQ names its data directory after the host name, so a fixed one keeps the data of a recreated container.
    .PublishToCompose(
        ComposeHealthchecks.RabbitMq,
        ["5672:5672", "15672:15672"],
        service => service.Hostname = "rabbitmq");

// Only the Blob service is used (files of the Files service, raw telemetry, receipts). The "blobs" resource is
// what services reference, and it carries the health check shown in the dashboard.
// The Azure integration publishes to Azure, not to Compose, so the Compose file declares the emulator as a plain
// container with the image and arguments of RunAsEmulator.
//
// "blobs" is the connection string of the Blob service that services reference. storageResource is what a service waits
// for: the emulator in the run mode, the container in the Compose file.
IResourceBuilder<IResourceWithConnectionString>? blobs = null;
IResourceBuilder<IResource>? storageResource = null;

if (profile.Includes(AppHostResource.Storage) && builder.ExecutionContext.IsPublishMode)
{
    var storage = builder.AddContainer("storage", "azure-storage/azurite", "3.37.0")
        .WithImageRegistry("mcr.microsoft.com")
        .WithArgs(
            "azurite",
            "-l",
            "/data",
            "--blobHost",
            "0.0.0.0",
            "--queueHost",
            "0.0.0.0",
            "--tableHost",
            "0.0.0.0",
            "--disableProductStyleUrl",
            "--skipApiVersionCheck")
        .WithVolume("rotamo-azurite-data", "/data")
        .PublishToCompose(ComposeHealthchecks.Azurite, ["10000:10000"]);

    // The account name and key are the public, well-known ones of the Azurite emulator, not a secret.
    blobs = builder.AddConnectionString("blobs", ReferenceExpression.Create(
        $"DefaultEndpointsProtocol=http;AccountName=devstoreaccount1;AccountKey=Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw==;BlobEndpoint=http://storage:10000/devstoreaccount1;"));
    storageResource = storage;
}
else if (profile.Includes(AppHostResource.Storage))
{
    var blobService = builder.AddAzureStorage("storage")
        .RunAsEmulator(azurite => azurite
            .WithBlobPort(10000)
            .WithDataVolume("rotamo-azurite-data")
            .WithLifetime(ContainerLifetime.Persistent))
        .AddBlobs("blobs");

    blobs = blobService;
    storageResource = blobService;
}

// Mailpit keeps no data between runs: it only captures the e-mails sent during a session. The integration already
// adds its /readyz health check.
if (profile.Includes(AppHostResource.MailPit))
{
    builder.AddMailPit("mailpit", httpPort: 8025, smtpPort: 1025)
        .PublishToCompose(ComposeHealthchecks.MailPit, ["8025:8025", "1025:1025"]);
}

// Identity and secrets run from project images (infra/keycloak and infra/openbao) and keep no data: the realm and the
// seed are baked into the images, so every start is identical and needs no manual step.
//
// KC_HOSTNAME fixes the public issuer, while the backchannel stays dynamic so services in containers can reach
// Keycloak by its internal address. The management endpoint (host port 19000) serves the health checks.
// Every client of the Keycloak realm has a secret parameter. The same value goes into the realm import (placeholders in
// realm-rotamo.json) and into the OpenBao seed (secret/rotamo/<client>/keycloak), so a service reads from OpenBao
// exactly what Keycloak expects.
var clientSecrets = new Dictionary<string, IResourceBuilder<ParameterResource>>();

// Each client also has an OpenBao AppRole that reads only secret/rotamo/<client>/*. The secret id is the only secret a
// service receives outside the vault: the same parameter goes to the seed, which registers it, and to the service,
// which logs in with it. The role id is not secret and is rotamo-<client>.
var approleSecretIds = new Dictionary<string, IResourceBuilder<ParameterResource>>();

foreach (var client in new[] { "accounts", "files", "fleet", "rides", "billing", "payments", "notifications", "simulator", "backoffice" })
{
    clientSecrets.Add(client, builder.AddParameter($"keycloak-client-{client}-secret", secret: true));
    approleSecretIds.Add(client, builder.AddParameter($"openbao-approle-{client}-secret-id", secret: true));
}

IResourceBuilder<ContainerResource>? keycloak = null;

if (profile.Includes(AppHostResource.Keycloak))
{
    var keycloakAdminUser = builder.AddParameter("keycloak-admin-user", secret: true);
    var keycloakAdminPassword = builder.AddParameter("keycloak-admin-password", secret: true);

    keycloak = builder.AddDockerfile("keycloak", "../../../infra/keycloak")
        .WithHttpEndpoint(port: 18080, targetPort: 8080, name: "http")
        .WithHttpEndpoint(port: 19000, targetPort: 9000, name: "management")
        .WithArgs("start-dev", "--import-realm")
        .WithEnvironment("KC_BOOTSTRAP_ADMIN_USERNAME", keycloakAdminUser)
        .WithEnvironment("KC_BOOTSTRAP_ADMIN_PASSWORD", keycloakAdminPassword)
        .WithEnvironment("KC_HEALTH_ENABLED", "true")
        .WithEnvironment("KC_HOSTNAME", AuthenticationServiceExtensions.KeycloakPublicUrl)
        .WithEnvironment("KC_HOSTNAME_BACKCHANNEL_DYNAMIC", "true")
        .WithHttpHealthCheck("/health/ready", endpointName: "management");

    foreach (var (client, secret) in clientSecrets)
    {
        keycloak.WithEnvironment($"KEYCLOAK_CLIENT_{client.ToUpperInvariant()}_SECRET", secret);
    }

    keycloak.PublishToCompose(
        ComposeHealthchecks.Keycloak,
        ["18080:8080", "19000:9000"],
        service => service.Build = new Build { Context = "../../infra/keycloak" });
}

IResourceBuilder<ContainerResource>? openBao = null;

if (profile.Includes(AppHostResource.OpenBao))
{
    var openBaoRootToken = builder.AddParameter("openbao-root-token", secret: true);

    openBao = builder.AddDockerfile("openbao", "../../../infra/openbao")
        .WithHttpEndpoint(port: 8200, targetPort: 8200, name: "http")
        .WithEnvironment("BAO_DEV_ROOT_TOKEN_ID", openBaoRootToken)
        .WithHttpHealthCheck("/v1/sys/health");

    foreach (var (client, secret) in clientSecrets)
    {
        openBao.WithEnvironment($"KEYCLOAK_CLIENT_{client.ToUpperInvariant()}_SECRET", secret);
    }

    foreach (var (client, secretId) in approleSecretIds)
    {
        openBao.WithEnvironment($"OPENBAO_APPROLE_{client.ToUpperInvariant()}_SECRET_ID", secretId);
    }

    openBao.PublishToCompose(
        ComposeHealthchecks.OpenBao,
        ["8200:8200"],
        service => service.Build = new Build { Context = "../../infra/openbao" });
}

// Rotamo.Setup runs once per start and exits: it creates one database and one SQL login per service, applies the
// migrations of the services in the active profile and declares the broker topology. Services must wait for it with
// WaitForCompletion(setup). The login passwords are generated once and kept in the AppHost user secrets, because the
// persistent SQL Server container keeps the logins between runs.
var setup = builder.AddDotnetProject("setup", "../Rotamo.Setup/Rotamo.Setup.csproj")
    .WithReference(sql)
    .WithReference(rabbitMq)
    .WaitFor(sql)
    .WaitFor(rabbitMq);

var loginPasswords = new Dictionary<string, IResourceBuilder<ParameterResource>>();
var serviceDatabases = new Dictionary<string, IResourceBuilder<IResourceWithConnectionString>>();

foreach (var service in new[] { "accounts", "files", "fleet", "rides", "billing", "payments", "notifications" })
{
    var loginPassword = builder.AddParameter(
        $"sql-login-{service}-password",
        new GenerateParameterDefault { MinLength = 24, Special = false },
        secret: true,
        persist: true);

    setup.WithEnvironment($"Setup__Logins__{service}__Password", loginPassword);
    loginPasswords.Add(service, loginPassword);
}

for (var index = 0; index < profile.Services.Count; index++)
{
    setup.WithEnvironment($"Setup__ActiveServices__{index}", profile.Services[index]);
}

// Services. Each one connects with its own SQL login and starts after Setup has finished. A profile that runs a
// service also runs the services and resources it depends on, so the references below are never null.
//
// Files keeps the files of every service in the Blob service, one container per folder. It shows the public address of
// the emulator in the signed URLs it returns, because inside Compose the services reach it by another name than the
// host does. It is internal: the gateway has no route to it.
var files = profile.Runs("files")
    ? builder.AddDotnetProject("files", "../../Services/Files/Rotamo.Files.API/Rotamo.Files.API.csproj")
        .WithReference(ServiceDatabase("files"))
        .WithReference(blobs!)
        .WithEnvironment("Files__PublicBlobEndpoint", "http://localhost:10000")
        .WithVault(openBao!, "files", approleSecretIds["files"])
        .WithAuthentication(keycloak!)
        .WaitForCompletion(setup)
        .WaitFor(openBao!)
        .WaitFor(storageResource!)
        .WithHttpHealthCheck("/health")
        .PublishToCompose(ComposeHealthchecks.Http("${FILES_PORT}", "/health"), ["5106:${FILES_PORT}"])
    : null;

// Accounts keeps no file: the profile photo and the scans of the documents go to Files, and a request that needs them
// degrades when Files does not answer.
var accounts = profile.Runs("accounts")
    ? builder.AddDotnetProject("accounts", "../../Services/Accounts/Rotamo.Accounts.API/Rotamo.Accounts.API.csproj")
        .WithEnvironment("OpenApi__Enabled", "true")
        .WithReference(ServiceDatabase("accounts"))
        .WithReference(files!)
        .WithVault(openBao!, "accounts", approleSecretIds["accounts"])
        .WithAuthentication(keycloak!)
        .WaitForCompletion(setup)
        .WaitFor(openBao!)
        .WaitFor(files!)
        .WithHttpHealthCheck("/health")
        .PublishToCompose(ComposeHealthchecks.Http("${ACCOUNTS_PORT}", "/health"), ["5101:${ACCOUNTS_PORT}"])
    : null;

// Fleet keeps the photos of its vehicles in Files, and a read degrades without them when Files does not answer.
var fleet = profile.Runs("fleet")
    ? builder.AddDotnetProject("fleet", "../../Services/Fleet/Rotamo.Fleet.API/Rotamo.Fleet.API.csproj")
        .WithEnvironment("OpenApi__Enabled", "true")
        .WithReference(ServiceDatabase("fleet"))
        .WithReference(files!)
        .WithVault(openBao!, "fleet", approleSecretIds["fleet"])
        .WithAuthentication(keycloak!)
        .WaitForCompletion(setup)
        .WaitFor(openBao!)
        .WaitFor(files!)
        .WithHttpHealthCheck("/health")
        .PublishToCompose(ComposeHealthchecks.Http("${FLEET_PORT}", "/health"), ["5102:${FLEET_PORT}"])
    : null;

// Fleet.Worker consumes the events of Rides: it unlocks the vehicle of a requested ride and releases the vehicle of a ride
// that ended (ADR 0032). It shares the database of the Fleet API and needs no other service.
if (profile.Runs("fleet"))
{
    builder.AddDotnetProject("fleet-worker", "../../Services/Fleet/Rotamo.Fleet.Worker/Rotamo.Fleet.Worker.csproj")
        .WithReference(ServiceDatabase("fleet"))
        .WithReference(rabbitMq)
        .WaitForCompletion(setup)
        .WaitFor(rabbitMq)
        .WithHttpHealthCheck("/health")
        .PublishToCompose(ComposeHealthchecks.Http("${FLEET_WORKER_PORT}", "/health"), ["5111:${FLEET_WORKER_PORT}"]);
}

var rides = profile.Runs("rides")
    ? builder.AddDotnetProject("rides", "../../Services/Rides/Rotamo.Rides.API/Rotamo.Rides.API.csproj")
        .WithEnvironment("OpenApi__Enabled", "true")
        .WithReference(ServiceDatabase("rides"))
        .WithReference(redis!)
        .WithReference(rabbitMq)
        .WithReference(fleet!)
        .WithReference(accounts!)
        .WithVault(openBao!, "rides", approleSecretIds["rides"])
        .WithAuthentication(keycloak!)
        .WaitForCompletion(setup)
        .WaitFor(openBao!)
        .WaitFor(redis!)
        .WaitFor(rabbitMq)
        .WaitFor(fleet!)
        .WaitFor(accounts!)
        .WithHttpHealthCheck("/health")
        .PublishToCompose(ComposeHealthchecks.Http("${RIDES_PORT}", "/health"), ["5103:${RIDES_PORT}"])
    : null;

// Rides.Worker consumes the events of Fleet, so a ride starts or fails when the vehicle is unlocked, and fails the rides
// that stay pending too long. It shares the database of the Rides API.
if (profile.Runs("rides"))
{
    builder.AddDotnetProject("rides-worker", "../../Services/Rides/Rotamo.Rides.Worker/Rotamo.Rides.Worker.csproj")
        .WithReference(ServiceDatabase("rides"))
        .WithReference(rabbitMq)
        .WaitForCompletion(setup)
        .WaitFor(rabbitMq)
        .WithHttpHealthCheck("/health")
        .PublishToCompose(ComposeHealthchecks.Http("${RIDES_WORKER_PORT}", "/health"), ["5112:${RIDES_WORKER_PORT}"]);
}

// The gateway is the only entry point for clients outside the system. It publishes the public routes of Accounts, Fleet
// and Rides, and the API reference at /scalar. The reference is a tool for development, and both modes are local, so it is
// on in Compose too, where the host runs as Production. The services publish their OpenAPI documents for the same reason.
if (profile.Runs("gateway"))
{
    builder.AddDotnetProject("gateway", "../../Gateway/Rotamo.Gateway.API/Rotamo.Gateway.API.csproj")
        .WithEnvironment("Scalar__Enabled", "true")
        .WithReference(accounts!)
        .WithReference(fleet!)
        .WithReference(rides!)
        .WithAuthentication(keycloak!)
        .WaitFor(accounts!)
        .WaitFor(fleet!)
        .WaitFor(rides!)
        .WithHttpHealthCheck("/health")
        .PublishToCompose(ComposeHealthchecks.Http("${GATEWAY_PORT}", "/health"), ["5000:${GATEWAY_PORT}"]);
}

// The back office is the door of the operators. It signs them in with Keycloak and calls Accounts and Fleet directly with
// their own token, never through the gateway, which is for clients outside the system. Its sign-in secret comes from OpenBao.
if (profile.Runs("backoffice"))
{
    builder.AddDotnetProject("backoffice", "../../Web/Rotamo.Backoffice/Rotamo.Backoffice.csproj")
        .WithReference(accounts!)
        .WithReference(fleet!)
        .WithVault(openBao!, "backoffice", approleSecretIds["backoffice"])
        .WithAuthentication(keycloak!)
        .WaitFor(openBao!)
        .WaitFor(accounts!)
        .WaitFor(fleet!)
        .WithHttpHealthCheck("/health")
        .PublishToCompose(ComposeHealthchecks.Http("${BACKOFFICE_PORT}", "/health"), ["5100:${BACKOFFICE_PORT}"]);
}

await builder.Build().RunAsync();
return;

// The "<service>-db" connection string of one service: its own database, reached with its own login.
// A service and its worker share the resource, so it is created once.
IResourceBuilder<IResourceWithConnectionString> ServiceDatabase(string service)
{
    if (serviceDatabases.TryGetValue(service, out var existing))
        return existing;

    var endpoint = sql.Resource.PrimaryEndpoint;
    var password = loginPasswords[service].Resource;

    var database = builder.AddConnectionString($"{service}-db", ReferenceExpression.Create(
        $"Server={endpoint.Property(EndpointProperty.IPV4Host)},{endpoint.Property(EndpointProperty.Port)};Database={service}-db;User ID={service};Password={password};TrustServerCertificate=true"));
    serviceDatabases.Add(service, database);

    return database;
}
