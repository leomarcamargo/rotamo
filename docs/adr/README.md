# Architecture Decision Records

One decision per file, in the [Nygard format](https://cognitect.com/blog/2011/11/15/documenting-architecture-decisions).
Start from [template.md](template.md) and take the next number.

A record is never edited to change its meaning and never cites later decisions. A reversal is a new record, and the old
one is marked `Superseded`. This index is the only place that shows which later records refine an earlier one.

| ADR | Decision | Status | Builds on | Refined by |
|---|---|---|---|---|
| [0001](0001-independent-microservices-in-a-monorepo.md) | Organize the system as independent microservices in a monorepo | Accepted | | 0002, 0005, 0015, 0020, 0028 |
| [0002](0002-one-solution-per-service-and-a-root-solution.md) | Use one solution per service plus a complete root solution | Accepted | 0001 | 0009 |
| [0003](0003-target-dotnet-11-and-aspire-17.md) | Target .NET 11 and Aspire 17 | Accepted | | 0006 |
| [0004](0004-permissive-open-source-libraries-only.md) | Accept only permissive open source libraries, with documented infrastructure exceptions | Accepted | | 0005, 0007, 0010, 0014, 0018, 0027 |
| [0005](0005-one-database-and-login-per-service.md) | Keep one SQL Server database and login per service | Accepted | 0001, 0004 | 0008, 0013 |
| [0006](0006-aspire-as-the-source-of-truth-for-compose.md) | Use Aspire as the single source of truth and generate the Compose file | Accepted | 0003 | 0007, 0009 |
| [0007](0007-keycloak-project-image-and-public-issuer.md) | Run Keycloak from a project image with a versioned realm and a public issuer | Accepted | 0004, 0006 | 0017 |
| [0008](0008-one-shot-setup-project.md) | Run setup tasks in a one-shot Setup project | Accepted | 0005 | 0009 |
| [0009](0009-run-profiles-and-topology-declared-up-front.md) | Run a subset of services with AppHost profiles and declare the broker topology up front | Accepted | 0002, 0006, 0008 | 0028, 0030 |
| [0010](0010-xunit-v3-testing-platform-and-testcontainers.md) | Adopt xUnit v3, Microsoft Testing Platform and Testcontainers | Accepted | 0004 | 0015 |
| [0011](0011-ai-assisted-development-with-agents-md.md) | Structure AI-assisted development with AGENTS.md and the `.claude` folder | Accepted | | |
| [0012](0012-single-active-ride-with-database-constraints-and-redis-lock.md) | Guarantee a single active ride with database constraints and serialize starts with a Redis lock | Accepted | 0004, 0005 | 0013, 0016, 0019 |
| [0013](0013-reserve-the-vehicle-synchronously.md) | Reserve the vehicle synchronously and keep the rest of the flow asynchronous | Accepted | 0005, 0012 | 0022 |
| [0014](0014-cqrs-with-mediator-fluentvalidation-and-manual-mapping.md) | Use CQRS with Mediator, validate commands with FluentValidation and map by hand | Accepted | 0004 | |
| [0015](0015-clients-of-external-apis-live-in-the-application.md) | Keep the client of each external API in a Clients folder of the Application, behind an interface | Accepted | 0001, 0014 | 0022, 0023 |
| [0016](0016-start-rides-without-locks-when-redis-fails.md) | Start rides without locks when Redis fails | Accepted | 0012 | |
| [0017](0017-one-client-per-service-one-audience-per-api-scopes-per-call.md) | Give each microservice its own client id, each API its own audience, and grant scopes per call | Accepted | 0004, 0007 | 0018, 0019, 0020, 0021, 0025, 0026, 0027 |
| [0018](0018-store-secrets-in-openbao-with-one-approle-per-service.md) | Store secrets in OpenBao instead of HashiCorp Vault or an emulated Key Vault, with one AppRole per service | Accepted | 0004, 0017 | |
| [0019](0019-check-the-account-status-synchronously-before-a-ride-starts.md) | Check the account status synchronously before a ride starts | Accepted | 0012, 0016, 0017 | 0032 |
| [0020](0020-keep-the-payment-method-in-accounts-until-payments-exists.md) | Keep the payment method in Accounts until the Payments service exists | Accepted | 0001, 0017 | 0024 |
| [0021](0021-keep-every-user-file-in-a-dedicated-files-service.md) | Keep every user file in a dedicated Files service | Accepted | 0001, 0017 | 0022, 0023, 0025, 0027 |
| [0022](0022-run-maintenance-jobs-inside-the-api-and-message-consumers-in-a-worker.md) | Run maintenance jobs inside the API and message consumers in a Worker | Accepted | 0013, 0015, 0021 | 0028, 0032 |
| [0023](0023-model-account-documents-as-a-generic-document-with-parameters.md) | Model account documents as a generic document with parameters | Accepted | 0015, 0021 | |
| [0024](0024-keep-the-status-history-when-an-account-is-deleted.md) | Keep the status history when an account is deleted | Accepted | 0020 | |
| [0025](0025-expose-the-system-through-a-yarp-gateway-that-publishes-only-public-routes.md) | Expose the system through a YARP gateway that publishes only public routes | Accepted | 0004, 0017, 0021 | 0026, 0027 |
| [0026](0026-generate-openapi-natively-and-aggregate-scalar-in-the-gateway.md) | Generate OpenAPI natively and aggregate Scalar in the gateway | Accepted | 0004, 0017, 0025 | |
| [0027](0027-build-the-back-office-with-blazor-interactive-server-rendering-and-no-ui-framework.md) | Build the back office with Blazor interactive server rendering and no UI framework | Accepted | 0004, 0017, 0021, 0025 | |
| [0028](0028-use-rabbitmq-as-the-event-bus-with-one-exchange-per-context-and-one-queue-per-consumer.md) | Use RabbitMQ as the event bus with one exchange per context and one queue per consumer | Accepted | 0001, 0009, 0022 | 0029, 0030, 0031 |
| [0029](0029-version-events-and-carry-a-cloudevents-like-envelope-in-amqp-properties.md) | Version events and carry a CloudEvents-like envelope in AMQP properties | Accepted | 0028 | 0030, 0031 |
| [0030](0030-retry-with-delay-queues-and-park-failed-messages-in-a-dead-letter-table.md) | Retry with delay queues and park failed messages in a dead-letter table | Accepted | 0009, 0028, 0029 | 0031 |
| [0031](0031-publish-through-a-transactional-outbox-and-consume-through-an-inbox-without-a-messaging-framework.md) | Publish through a transactional outbox and consume through an inbox, without a messaging framework | Accepted | 0028, 0029, 0030 | 0032 |
| [0032](0032-start-a-ride-with-events-and-handle-them-in-a-worker-through-application-services.md) | Start a ride with events and handle them in a worker through Application services | Accepted | 0019, 0022, 0028, 0029, 0030, 0031 | |
