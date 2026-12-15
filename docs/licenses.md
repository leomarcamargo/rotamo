# Third-party licenses

Rotamo is [MIT licensed](../LICENSE). It accepts only libraries under MIT, Apache-2.0, BSD-2-Clause, BSD-3-Clause,
PostgreSQL or MPL-2.0 ([ADR 0004](adr/0004-permissive-open-source-libraries-only.md)), and CI checks every package on
each pull request.

## Accepted exceptions

These are not permissive open source. Each one is accepted knowingly, for local development.

| Component | License | Use |
|---|---|---|
| SQL Server 2025, Developer edition (container) | Proprietary, free for development and testing, not for production | Database of every service |
| Redis 8 (container) | RSALv2, SSPLv1 or AGPLv3 | Distributed lock, run unmodified |
| `Microsoft.Data.SqlClient.SNI.runtime` | Proprietary (Microsoft) | Native library of the SQL client |
| `Microsoft.Identity.Client.NativeInterop` | Proprietary (Microsoft) | Native library that comes with the SQL client |

The client libraries of SQL Server and Redis that Rotamo references are MIT.

## Container images

The tags are pinned in the AppHost and in the Dockerfiles of `infra/`.

| Image | License |
|---|---|
| SQL Server | Proprietary (see above) |
| Redis | RSALv2, SSPLv1 or AGPLv3 (see above) |
| RabbitMQ | MPL-2.0 |
| Azurite | MIT |
| Mailpit | MIT |
| Keycloak | Apache-2.0 |
| OpenBao | MPL-2.0 |
| Aspire dashboard (Compose only) | MIT |

## NuGet packages

Every package of `Rotamo.slnx`, transitive and test packages included, as reported by `nuget-license`. Licenses of the
packages that do not declare one as an expression come from
[`package-overrides.json`](../.github/licenses/package-overrides.json). The .NET tools of `.config/dotnet-tools.json`
are not part of the solution and are not listed.

The tables below are generated, without versions, so that they change only when a package or a license does. CI fails
when they are out of date. To update them, after a restore and `dotnet tool restore`, with PowerShell 7:

```shell
pwsh -File .github/licenses/update-report.ps1
```

<!-- inventory:start -->

| License | Packages |
|---|---|
| Apache-2.0 | 38 |
| Apache-2.0 OR MPL-2.0 | 1 |
| BSD-2-Clause | 1 |
| BSD-3-Clause | 5 |
| LicenseRef-Microsoft-Identity-Native | 1 |
| LicenseRef-Microsoft-SqlClient-SNI | 1 |
| MIT | 178 |

| Package | License |
|---|---|
| Apache.Arrow | Apache-2.0 |
| Aspire.Azure.Storage.Blobs | MIT |
| Aspire.Hosting | MIT |
| Aspire.Hosting.AppHost | MIT |
| Aspire.Hosting.Azure | MIT |
| Aspire.Hosting.Azure.Storage | MIT |
| Aspire.Hosting.Docker | MIT |
| Aspire.Hosting.Dotnet | MIT |
| Aspire.Hosting.RabbitMQ | MIT |
| Aspire.Hosting.Redis | MIT |
| Aspire.Hosting.SqlServer | MIT |
| Aspire.Hosting.Testing | MIT |
| Aspire.Microsoft.EntityFrameworkCore.SqlServer | MIT |
| Aspire.RabbitMQ.Client | MIT |
| Aspire.StackExchange.Redis | MIT |
| AspNetCore.HealthChecks.Azure.Storage.Blobs | Apache-2.0 |
| AspNetCore.HealthChecks.Azure.Storage.Queues | Apache-2.0 |
| AspNetCore.HealthChecks.Rabbitmq | Apache-2.0 |
| AspNetCore.HealthChecks.Redis | Apache-2.0 |
| AspNetCore.HealthChecks.SqlServer | Apache-2.0 |
| AspNetCore.HealthChecks.Uris | Apache-2.0 |
| Azure.Core | MIT |
| Azure.Identity | MIT |
| Azure.Provisioning | MIT |
| Azure.Provisioning.KeyVault | MIT |
| Azure.Provisioning.Storage | MIT |
| Azure.ResourceManager | MIT |
| Azure.ResourceManager.Authorization | MIT |
| Azure.ResourceManager.KeyVault | MIT |
| Azure.ResourceManager.Resources.Deployments | MIT |
| Azure.Security.KeyVault.Secrets | MIT |
| Azure.Storage.Blobs | MIT |
| Azure.Storage.Common | MIT |
| Azure.Storage.Files.DataLake | MIT |
| Azure.Storage.Queues | MIT |
| BouncyCastle.Cryptography | MIT |
| CommunityToolkit.Aspire.Hosting.MailPit | MIT |
| DiffEngine | MIT |
| DistributedLock.Core | MIT |
| DistributedLock.Redis | MIT |
| Docker.DotNet.Enhanced | MIT |
| Docker.DotNet.Enhanced.Handler.Abstractions | MIT |
| Docker.DotNet.Enhanced.LegacyHttp | MIT |
| Docker.DotNet.Enhanced.NativeHttp | MIT |
| Docker.DotNet.Enhanced.NPipe | MIT |
| Docker.DotNet.Enhanced.Unix | MIT |
| Docker.DotNet.Enhanced.X509 | MIT |
| EmptyFiles | MIT |
| FluentValidation | Apache-2.0 |
| FluentValidation.DependencyInjectionExtensions | Apache-2.0 |
| Fractions | BSD-2-Clause |
| Google.Protobuf | BSD-3-Clause |
| Grpc.AspNetCore | Apache-2.0 |
| Grpc.AspNetCore.Server | Apache-2.0 |
| Grpc.AspNetCore.Server.ClientFactory | Apache-2.0 |
| Grpc.Core.Api | Apache-2.0 |
| Grpc.Net.Client | Apache-2.0 |
| Grpc.Net.ClientFactory | Apache-2.0 |
| Grpc.Net.Common | Apache-2.0 |
| Grpc.Tools | Apache-2.0 |
| Hex1b | MIT |
| Humanizer.Core | MIT |
| KubernetesClient | Apache-2.0 |
| Mediator.Abstractions | MIT |
| Mediator.SourceGenerator | MIT |
| MessagePack | MIT |
| MessagePack.Annotations | MIT |
| Microsoft.ApplicationInsights | MIT |
| Microsoft.AspNetCore.App.Internal.Assets | MIT |
| Microsoft.AspNetCore.Authentication.JwtBearer | MIT |
| Microsoft.AspNetCore.Authentication.OpenIdConnect | MIT |
| Microsoft.AspNetCore.Mvc.Testing | MIT |
| Microsoft.AspNetCore.OpenApi | MIT |
| Microsoft.AspNetCore.TestHost | MIT |
| Microsoft.AspNetCore.WebUtilities | MIT |
| Microsoft.Bcl.AsyncInterfaces | MIT |
| Microsoft.Bcl.Cryptography | MIT |
| Microsoft.Build.Framework | MIT |
| Microsoft.CodeAnalysis.Analyzers | MIT |
| Microsoft.CodeAnalysis.Common | MIT |
| Microsoft.CodeAnalysis.CSharp | MIT |
| Microsoft.CodeAnalysis.CSharp.Workspaces | MIT |
| Microsoft.CodeAnalysis.Workspaces.Common | MIT |
| Microsoft.CodeAnalysis.Workspaces.MSBuild | MIT |
| Microsoft.Data.SqlClient | MIT |
| Microsoft.Data.SqlClient.Extensions.Abstractions | MIT |
| Microsoft.Data.SqlClient.Extensions.Azure | MIT |
| Microsoft.Data.SqlClient.Internal.Logging | MIT |
| Microsoft.Data.SqlClient.SNI.runtime | LicenseRef-Microsoft-SqlClient-SNI |
| Microsoft.EntityFrameworkCore | MIT |
| Microsoft.EntityFrameworkCore.Abstractions | MIT |
| Microsoft.EntityFrameworkCore.Analyzers | MIT |
| Microsoft.EntityFrameworkCore.Design | MIT |
| Microsoft.EntityFrameworkCore.InMemory | MIT |
| Microsoft.EntityFrameworkCore.Relational | MIT |
| Microsoft.EntityFrameworkCore.SqlServer | MIT |
| Microsoft.Extensions.AI.Abstractions | MIT |
| Microsoft.Extensions.AmbientMetadata.Application | MIT |
| Microsoft.Extensions.Azure | MIT |
| Microsoft.Extensions.Caching.Memory | MIT |
| Microsoft.Extensions.Compliance.Abstractions | MIT |
| Microsoft.Extensions.Compliance.Redaction | MIT |
| Microsoft.Extensions.Configuration | MIT |
| Microsoft.Extensions.Configuration.Binder | MIT |
| Microsoft.Extensions.Configuration.CommandLine | MIT |
| Microsoft.Extensions.Configuration.EnvironmentVariables | MIT |
| Microsoft.Extensions.Configuration.FileExtensions | MIT |
| Microsoft.Extensions.Configuration.Json | MIT |
| Microsoft.Extensions.Configuration.UserSecrets | MIT |
| Microsoft.Extensions.DependencyInjection | MIT |
| Microsoft.Extensions.DependencyInjection.AutoActivation | MIT |
| Microsoft.Extensions.DependencyModel | MIT |
| Microsoft.Extensions.Diagnostics | MIT |
| Microsoft.Extensions.Diagnostics.ExceptionSummarization | MIT |
| Microsoft.Extensions.Diagnostics.HealthChecks | MIT |
| Microsoft.Extensions.Diagnostics.HealthChecks.Abstractions | MIT |
| Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore | MIT |
| Microsoft.Extensions.Features | MIT |
| Microsoft.Extensions.FileProviders.Physical | MIT |
| Microsoft.Extensions.FileSystemGlobbing | MIT |
| Microsoft.Extensions.Hosting | MIT |
| Microsoft.Extensions.Http | MIT |
| Microsoft.Extensions.Http.Diagnostics | MIT |
| Microsoft.Extensions.Http.Resilience | MIT |
| Microsoft.Extensions.Logging | MIT |
| Microsoft.Extensions.Logging.Configuration | MIT |
| Microsoft.Extensions.Logging.Console | MIT |
| Microsoft.Extensions.Logging.Debug | MIT |
| Microsoft.Extensions.Logging.EventLog | MIT |
| Microsoft.Extensions.Logging.EventSource | MIT |
| Microsoft.Extensions.ObjectPool | MIT |
| Microsoft.Extensions.Options.ConfigurationExtensions | MIT |
| Microsoft.Extensions.Resilience | MIT |
| Microsoft.Extensions.ServiceDiscovery | MIT |
| Microsoft.Extensions.ServiceDiscovery.Abstractions | MIT |
| Microsoft.Extensions.ServiceDiscovery.Yarp | MIT |
| Microsoft.Extensions.Telemetry | MIT |
| Microsoft.Extensions.Telemetry.Abstractions | MIT |
| Microsoft.Extensions.TimeProvider.Testing | MIT |
| Microsoft.Identity.Client | MIT |
| Microsoft.Identity.Client.Broker | MIT |
| Microsoft.Identity.Client.Extensions.Msal | MIT |
| Microsoft.Identity.Client.NativeInterop | LicenseRef-Microsoft-Identity-Native |
| Microsoft.IdentityModel.Abstractions | MIT |
| Microsoft.IdentityModel.JsonWebTokens | MIT |
| Microsoft.IdentityModel.Logging | MIT |
| Microsoft.IdentityModel.Protocols | MIT |
| Microsoft.IdentityModel.Protocols.OpenIdConnect | MIT |
| Microsoft.IdentityModel.Tokens | MIT |
| Microsoft.Net.Http.Headers | MIT |
| Microsoft.NET.StringTools | MIT |
| Microsoft.OpenApi | MIT |
| Microsoft.SqlServer.Server | MIT |
| Microsoft.Testing.Extensions.Telemetry | MIT |
| Microsoft.Testing.Extensions.TrxReport.Abstractions | MIT |
| Microsoft.Testing.Platform | MIT |
| Microsoft.Testing.Platform.MSBuild | MIT |
| Microsoft.VisualStudio.SolutionPersistence | MIT |
| Microsoft.VisualStudio.Threading.Only | MIT |
| Microsoft.VisualStudio.Validation | MIT |
| Microsoft.Win32.Registry | MIT |
| Microsoft.Win32.SystemEvents | MIT |
| ModelContextProtocol | Apache-2.0 |
| ModelContextProtocol.Core | Apache-2.0 |
| Mono.TextTemplating | MIT |
| Nerdbank.MessagePack | MIT |
| Nerdbank.Streams | MIT |
| Newtonsoft.Json | MIT |
| OpenTelemetry | Apache-2.0 |
| OpenTelemetry.Api | Apache-2.0 |
| OpenTelemetry.Api.ProviderBuilderExtensions | Apache-2.0 |
| OpenTelemetry.Exporter.OpenTelemetryProtocol | Apache-2.0 |
| OpenTelemetry.Extensions.Hosting | Apache-2.0 |
| OpenTelemetry.Instrumentation.AspNetCore | Apache-2.0 |
| OpenTelemetry.Instrumentation.Http | Apache-2.0 |
| OpenTelemetry.Instrumentation.Runtime | Apache-2.0 |
| OpenTelemetry.Instrumentation.SqlClient | Apache-2.0 |
| Polly.Core | BSD-3-Clause |
| Polly.Extensions | BSD-3-Clause |
| Polly.RateLimiting | BSD-3-Clause |
| PolyType | MIT |
| QRCoder | MIT |
| RabbitMQ.Client | Apache-2.0 OR MPL-2.0 |
| RESPite | MIT |
| Scalar.AspNetCore | MIT |
| Semver | MIT |
| SharpZipLib | MIT |
| Shouldly | BSD-3-Clause |
| SSH.NET | MIT |
| StackExchange.Redis | MIT |
| StreamJsonRpc | MIT |
| System.ClientModel | MIT |
| System.CodeDom | MIT |
| System.Composition | MIT |
| System.Composition.AttributedModel | MIT |
| System.Composition.Convention | MIT |
| System.Composition.Hosting | MIT |
| System.Composition.Runtime | MIT |
| System.Composition.TypedParts | MIT |
| System.Configuration.ConfigurationManager | MIT |
| System.Diagnostics.EventLog | MIT |
| System.Drawing.Common | MIT |
| System.IdentityModel.Tokens.Jwt | MIT |
| System.IO.Hashing | MIT |
| System.Management | MIT |
| System.Memory.Data | MIT |
| System.Security.AccessControl | MIT |
| System.Security.Cryptography.Pkcs | MIT |
| System.Security.Cryptography.ProtectedData | MIT |
| System.Threading.RateLimiting | MIT |
| Testcontainers | MIT |
| Testcontainers.MsSql | MIT |
| Testcontainers.RabbitMq | MIT |
| Testcontainers.Redis | MIT |
| VaultSharp | Apache-2.0 |
| xunit.analyzers | Apache-2.0 |
| xunit.v3.assert | Apache-2.0 |
| xunit.v3.common | Apache-2.0 |
| xunit.v3.core.mtp-v2 | Apache-2.0 |
| xunit.v3.extensibility.core | Apache-2.0 |
| xunit.v3.mtp-v2 | Apache-2.0 |
| xunit.v3.runner.common | Apache-2.0 |
| xunit.v3.runner.inproc.console | Apache-2.0 |
| YamlDotNet | MIT |
| Yarp.ReverseProxy | MIT |

<!-- inventory:end -->
