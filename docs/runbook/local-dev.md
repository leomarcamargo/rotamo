# Local development

Everything runs on your machine, and every external provider is simulated. The platform starts in one of two ways:
with Aspire, to develop and debug, or with Docker Compose, to run it all in containers. Both use the same addresses.

## Prerequisites

| Tool | Version | Needed for |
|---|---|---|
| Git | any recent | cloning the repository |
| .NET SDK | 11.0.100 or later 11.0 (`global.json`) | everything |
| Docker Desktop or another Docker engine | running | the infrastructure and the tests |
| Aspire CLI | 17 | `aspire run`; optional, see below |
| PowerShell | 7 | only `smoke.ps1`, the license report script and the Claude Code hooks |

The repository pins the Aspire CLI as a local tool, so after `dotnet tool restore` you can type `dotnet aspire` wherever
this page says `aspire`.

The commands on this page work in any shell, on Windows, Linux or macOS. In Windows PowerShell 5.1, type `curl.exe`
instead of `curl`.

## Run

From the repository root:

```shell
aspire run
```

Or without the Aspire CLI:

```shell
dotnet run --project src/Platform/Rotamo.AppHost
```

The first start downloads the images and builds Keycloak and OpenBao, so it takes a few minutes. No value has to be
typed: the development passwords are in the repository. The console prints the link to the Aspire dashboard, where
`setup` ends as finished and everything else becomes healthy.

## Addresses

| Resource | Address | Sign in |
|---|---|---|
| Gateway | <http://localhost:5000> (API reference at `/scalar`) | the entry point for clients: a Keycloak token, or the sign-in of the reference (see the [README](../../src/Gateway/README.md)) |
| Accounts API | <http://localhost:5101> | a Keycloak token (see the [`.http` file](../../src/Services/Accounts/Rotamo.Accounts.API/Rotamo.Accounts.API.http)) |
| Files API | <http://localhost:5106> (internal) | a Keycloak token of a service client (see the [`.http` file](../../src/Services/Files/Rotamo.Files.API/Rotamo.Files.API.http)) |
| Fleet API | <http://localhost:5102> | a Keycloak token |
| Back office | <http://localhost:5100> | `operator@demo` (see [Keycloak](#keycloak-realm-rotamo)); an `account@demo` login is refused |
| Rides API | <http://localhost:5103> | a Keycloak token |
| Keycloak | <http://localhost:18080> (health on 19000) | [admin](#keycloak-realm-rotamo) |
| OpenBao | <http://localhost:8200> | [root token](#openbao) |
| RabbitMQ management | <http://localhost:15672> (AMQP on 5672) | `rotamo` / `rotamo-rabbitmq-dev` |
| Mailpit | <http://localhost:8025> (SMTP on 1025) | none |
| SQL Server | `localhost,14333` | `sa` / `Rotamo-Sql-Dev1` |
| Redis | `localhost:6380` | Aspire: generated password, shown in the dashboard. Compose: `rotamo-redis-dev` |
| Azurite (Blob) | <http://localhost:10000> | emulator account |

The APIs expose `/health` and `/alive`. Accounts, Fleet and Rides serve their OpenAPI document at `/openapi/v1.json` (in Compose too, with `OpenApi:Enabled`), and the gateway shows them at `/scalar` and `/openapi/{service}.json`. Each
one has an `.http` file with example requests next to its project.

## Run profiles

A profile starts one service with the services it calls and the infrastructure they need. Without `--profile`,
everything starts.

| Profile | Services | Infrastructure besides SQL Server, RabbitMQ and `Rotamo.Setup` |
|---|---|---|
| `all` (default) | Accounts, Files, Fleet, Rides, Gateway, Back office | Redis, Azurite, Mailpit, Keycloak, OpenBao |
| `accounts` | Files, Accounts | Azurite, Keycloak, OpenBao |
| `files` | Files | Azurite, Keycloak, OpenBao |
| `fleet` | Files, Fleet, Fleet.Worker | Redis, Azurite, Keycloak, OpenBao, RabbitMQ |
| `rides` | Files, Fleet, Fleet.Worker, Accounts, Rides, Rides.Worker | Redis, Azurite, Keycloak, OpenBao, RabbitMQ |
| `gateway` | Files, Accounts, Fleet, Rides, Gateway | Redis, Azurite, Keycloak, OpenBao |
| `backoffice` | Files, Accounts, Fleet, Back office | Redis, Azurite, Keycloak, OpenBao |

```shell
aspire run -- --profile rides
```

```shell
dotnet run --project src/Platform/Rotamo.AppHost --launch-profile rides
```

The same names are launch profiles of the AppHost, so an IDE can start one of them. The Accounts, Files, Fleet, Rides and Gateway
solutions include the AppHost, and their `.slnLaunch` file lets Visual Studio start it with the profile of the service.

Persistent containers started by another profile keep running in Docker. The dashboard shows what the current profile
uses.

The dependency map is in `src/Platform/Rotamo.AppHost/Profiles/RunProfiles.cs`. A story that makes a service use a new
resource or call another service updates it there.

## Debugging from a service solution

F5 in Visual Studio 2026 on `Rotamo.Rides.slnx`, with the AppHost running the `rides` profile, attaches the debugger to
Rides.API: breakpoints are hit without attaching by hand.

Visual Studio only starts projects that are loaded in the open solution. A service solution therefore also holds
`Rotamo.Setup` and, in its `dependencies` folder, the projects of other services that the AppHost or `Rotamo.Setup`
needs. Without them, the resource fails to start with `Don't know how to launch project`. A story that makes a service
call another one adds that service's projects to the caller's solution. `aspire run` has no such requirement.

## Tests

The tests start their own containers, so they need Docker but not a running platform:

```shell
dotnet test --solution Rotamo.slnx
```

## Docker Compose

`deploy/compose/docker-compose.yaml` runs the `all` profile entirely in containers. It is generated from the AppHost:
never edit it by hand. After a change in the AppHost, regenerate it and commit the result:

```shell
dotnet tool restore
```

```shell
dotnet aspire publish -o deploy/compose
```

The tool manifest (`.config/dotnet-tools.json`) pins the Aspire CLI version that CI uses to check this file.

The addresses are the same as with `aspire run`, so stop one before starting the other, including the persistent
containers that `aspire run` leaves running. The Aspire dashboard is at <http://localhost:18888>, and its login link
is in `docker compose logs compose-dashboard`.

To run it, build the service images with the .NET SDK, then copy the development values over `.env` (`aspire publish`
writes that file with empty values). Copy it again after a change that adds names to
`.env.example`: a missing client secret stops the OpenBao seed and the stack never becomes healthy:

```shell
dotnet publish src/Platform/Rotamo.Setup -c Release -t:PublishContainer -p:LocalRegistry=Docker
```

```shell
dotnet publish src/Services/Fleet/Rotamo.Fleet.API -c Release -t:PublishContainer -p:LocalRegistry=Docker
```

```shell
dotnet publish src/Services/Rides/Rotamo.Rides.API -c Release -t:PublishContainer -p:LocalRegistry=Docker
```

```shell
cp deploy/compose/.env.example deploy/compose/.env
```

```shell
docker compose -f deploy/compose/docker-compose.yaml up -d --build --wait
```

`LocalRegistry=Docker` matters on a machine with more than one container runtime: the SDK may otherwise store the image
where Compose cannot see it. The images are not published to a registry yet, so running the Compose file still needs
the .NET SDK.

The smoke test does all of the above in a separate Compose project, checks a Keycloak token, the `/health` of each
service and the OpenBao seed, and removes what it started. On Linux or macOS:

```shell
./deploy/compose/smoke.sh
```

On Windows, with PowerShell 7:

```shell
pwsh -File deploy/compose/smoke.ps1
```

A story that adds a service, a resource or a parameter adds its healthcheck and ports in the AppHost
(`PublishToCompose`), its image to both smoke scripts and its values to `.env.example`. A new parameter without a
generated default also gets a value in the AppHost's `appsettings.Development.json` and a row in
[AppHost parameters](#apphost-parameters).

## Development credentials

Everything below is for local development only. None of it is a real secret, and none of it works outside a
developer machine.

### AppHost parameters

| Parameter | Development value |
|---|---|
| `sql-password` | `Rotamo-Sql-Dev1` |
| `rabbitmq-user` | `rotamo` |
| `rabbitmq-password` | `rotamo-rabbitmq-dev` |
| `keycloak-admin-user` | `admin` |
| `keycloak-admin-password` | `Admin#Dev1` |
| `openbao-root-token` | `rotamo-dev-root-token` |
| `keycloak-client-accounts-secret` | `rotamo-accounts-dev-secret` |
| `keycloak-client-files-secret` | `rotamo-files-dev-secret` |
| `keycloak-client-fleet-secret` | `rotamo-fleet-dev-secret` |
| `keycloak-client-rides-secret` | `rotamo-rides-dev-secret` |
| `keycloak-client-billing-secret` | `rotamo-billing-dev-secret` |
| `keycloak-client-payments-secret` | `rotamo-payments-dev-secret` |
| `keycloak-client-notifications-secret` | `rotamo-notifications-dev-secret` |
| `keycloak-client-simulator-secret` | `rotamo-simulator-dev-secret` |
| `keycloak-client-backoffice-secret` | `rotamo-backoffice-dev-secret` |
| `openbao-approle-accounts-secret-id` | `rotamo-accounts-dev-secret-id` |
| `openbao-approle-files-secret-id` | `rotamo-files-dev-secret-id` |
| `openbao-approle-fleet-secret-id` | `rotamo-fleet-dev-secret-id` |
| `openbao-approle-rides-secret-id` | `rotamo-rides-dev-secret-id` |
| `openbao-approle-billing-secret-id` | `rotamo-billing-dev-secret-id` |
| `openbao-approle-payments-secret-id` | `rotamo-payments-dev-secret-id` |
| `openbao-approle-notifications-secret-id` | `rotamo-notifications-dev-secret-id` |
| `openbao-approle-simulator-secret-id` | `rotamo-simulator-dev-secret-id` |
| `openbao-approle-backoffice-secret-id` | `rotamo-backoffice-dev-secret-id` |

They come from `src/Platform/Rotamo.AppHost/appsettings.Development.json`. A value in the AppHost user secrets wins:

```shell
dotnet user-secrets set Parameters:sql-password '<password>' --project src/Platform/Rotamo.AppHost
```

SQL Server and RabbitMQ keep the password they were created with in their data volume. If you change one of these
values, or the volumes were created with other values, remove the containers and the volumes `rotamo-sql-data` and
`rotamo-rabbitmq-data` before starting again. This deletes the local data.

### SQL Server logins

`Rotamo.Setup` runs on every start, creates one database (`<service>-db`) and one login (`<service>`) per service, and
then exits. The login passwords are the `sql-login-<service>-password` parameters. The AppHost generates them on the
first run and keeps them in its user secrets.

### Recreate one database

Some migrations cannot convert existing rows. After `AddVehicleStateMachine`, a `fleet-db` that already holds vehicles
has to be recreated: the old numeric status is kept as text and read with another meaning, and the new columns are
empty. Stop the services, connect to `localhost,14333` as `sa`, with the value of the `sql-password`
[parameter](#apphost-parameters) as password, and run:

```sql
DROP DATABASE [fleet-db];
```

The same goes for a `rides-db` that already holds rides, after `RideStateMachineAndActiveIndexes`: the old numeric status
cannot be read as the new text values and the existing rides have no account. Drop it the same way with
`DROP DATABASE [rides-db];`.

An `accounts-db` that already holds accounts has to be recreated after `SplitStatusHistoryAndPaymentMethods`: the block
and the payment method that were columns of the account are now the `AccountStatusChanges` and `PaymentMethods` tables,
and the migration does not copy them. Drop it the same way with `DROP DATABASE [accounts-db];`.

An `accounts-db` that already holds accounts has to be recreated again after `AddDocumentsAndMovePhotoToFiles`: the photo
and the driver licence that were columns of the account are now a file in the Files service and the `Documents` and
`DocumentParameters` tables, and the migration does not copy them. Drop it the same way, and drop `files-db` and the
blob containers too if they hold photos of the old accounts.

The next start creates the database again, empty. Rides still in progress in `rides-db` point to the removed vehicles;
finish or cancel them, or drop `rides-db` too.

### Keycloak realm `rotamo`

Admin console: <http://localhost:18080> (user and password from the parameters above, realm `master`).

| User | Password | Role |
|---|---|---|
| `account@demo` | `Account#Dev1` | `account` |
| `operator@demo` | `Operator#Dev1` | `fleet-operator` |

Service clients use the client credentials flow. Their secret is the `keycloak-client-<name>-secret` parameter, which
also goes into OpenBao at `secret/rotamo/<name>/keycloak`. A token request names what the call needs: the scope named
after the audience of the API (`rotamo-fleet-api`) and the permission scopes. The token carries only those, and asking
for anything not in the table fails with `invalid_scope`. A request with no scope gets a token with no audience.

| Client | Audience scopes | Permission scopes |
|---|---|---|
| `rotamo-rides` | `rotamo-fleet-api`, `rotamo-accounts-api` | `fleet.reservations.write`, `fleet.telemetry.read`, `accounts.status.read` |
| `rotamo-payments` | `rotamo-accounts-api` | `accounts.payment-methods.read` |
| `rotamo-notifications` | `rotamo-accounts-api` | `accounts.contacts.read` |
| `rotamo-simulator` | `rotamo-fleet-api`, `rotamo-payments-api` | `fleet.telemetry.ingest`, `payments.webhooks.write` |
| `rotamo-accounts`, `rotamo-fleet` | `rotamo-files-api` | `files.write`, `files.read`, `files.delete` |
| `rotamo-files`, `rotamo-billing` | none | none |

User clients use the authorization code flow with PKCE and receive the audience of every API they use:

| Client | Type | Redirect URI |
|---|---|---|
| `rotamo-backoffice` | confidential (secret `keycloak-client-backoffice-secret`) | `http://localhost:5100/signin-oidc` |
| `rotamo-scalar` | public | `http://localhost:5000/scalar/*` |

Get a token as Rides:

```shell
curl --data grant_type=client_credentials --data client_id=rotamo-rides --data client_secret=rotamo-rides-dev-secret --data-urlencode "scope=rotamo-fleet-api fleet.reservations.write fleet.telemetry.read" http://localhost:18080/realms/rotamo/protocol/openid-connect/token
```

The sign-in page uses the `rotamo` login theme (`infra/keycloak/themes/rotamo`, copied into the image and chosen by
`loginTheme` in the realm). It has the colors and the logo of the back office; change its look in `css/rotamo.css`, and
restart Keycloak to see it, because the image is rebuilt on start.

The realm is imported from `infra/keycloak/realm-rotamo.json` on every start and Keycloak keeps no volume, so changes
made in the console are lost on restart. Edit the JSON file instead. Client secrets are `${KEYCLOAK_CLIENT_<NAME>_SECRET}` placeholders that Keycloak fills from
its environment, so the file holds no secret.

### OpenBao

UI and API: <http://localhost:8200>, logging in with the `openbao-root-token` value. The server runs in dev mode
(in-memory, unsealed) and `infra/openbao/seed.sh` runs on every start. It enables KV v2 at `secret/`, writes the
policy and AppRole `rotamo-sample`, one policy and one AppRole `rotamo-<name>` per service, and the Keycloak client
secret of each client at `secret/rotamo/<name>/keycloak`. The fictitious sample secret is written last, and the
healthcheck reads it to know that the seed finished. An AppRole reads only `secret/rotamo/<name>/*`: its role id is
`rotamo-<name>` and its secret id is the `openbao-approle-<name>-secret-id` parameter, which the AppHost also gives to
the service (`Vault__RoleId`, `Vault__SecretId`). Fleet and Rides load `secret/rotamo/<name>/keycloak` this way, as `Keycloak:ClientId` and `Keycloak:ClientSecret`; the first load is
retried for up to 30 seconds while the seed runs. To read a secret as root:

```shell
curl --header "X-Vault-Token: rotamo-dev-root-token" http://localhost:8200/v1/secret/data/rotamo/sample/example
```
