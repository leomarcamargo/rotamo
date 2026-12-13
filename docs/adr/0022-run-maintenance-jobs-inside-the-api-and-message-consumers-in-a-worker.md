# 22. Run maintenance jobs inside the API and message consumers in a Worker

## Status

Accepted (December 2026)

## Context

Three services already run a periodic job inside their API: Fleet releases the expired reservations (ADR 0013), Accounts
removes the orphan profile photos and Files removes the uploads nobody confirmed and the blobs that have no record
(ADR 0021). The ADRs mention the jobs but never say why they run in the API, and the plan still draws Fleet, Rides,
Billing and Payments as "API + Worker" and Notifications as a Worker only.

The two are different kinds of work:

- A **sweep** is triggered by time and works on the data of its own service. It deletes or releases what has expired. If
  it runs late, or twice, nobody notices.
- A **consumer** reacts to a message or reads an outbox: unlock a vehicle, time out a ride, issue an invoice, charge a
  card, send an e-mail. Losing or repeating its work has an effect for the business, so it needs a manual
  acknowledgement, retries, an error queue and a scale of its own.

Without a rule, each story decides alone: a consumer could end up inside an API, or a small sweep could get its own
process, image and pipeline for no reason.

## Decision

We will run a job inside the API when all of these hold, and in a Worker otherwise.

- It is triggered by time, not by a message.
- It works only on the data of its own service.
- It is idempotent and safe when every instance of the API runs it at once.
- A delay of minutes has no effect for the business.
- It needs nothing that the API does not already have.

A job that consumes a queue, reads an outbox, calls an external provider in a loop or must scale on its own is a Worker:
a separate project `Rotamo.<Service>.Worker` that references the same Domain, Application and Infrastructure.Data
projects as the API, with its own image, AppHost resource, Compose entry and CI job. A job that stops meeting the
conditions moves to the Worker without changing its Application code, because the work lives in a service of the
Application and the host only calls it.

The jobs in an API follow one pattern, which Fleet, Accounts and Files already use:

- A `BackgroundService` in the `Jobs/` folder of the API project, registered with `AddHostedService` in `Program.cs`.
- A first run one minute after the service starts, so a service that restarts often still cleans, and then a
  `PeriodicTimer` driven by the `TimeProvider`.
- The interval and the grace periods are options validated when the service starts.
- One scope for each run, and the work itself in a service of the Application (`IFileCleaner`, `IOrphanPhotoCleaner`),
  so it is tested without a host.
- A failed run is logged and never stops the service; the next run tries again.

## Consequences

- A sweep costs no new project, image or pipeline, and its logic is tested as an ordinary service.
- Every instance of the API runs the job, so it must be idempotent. If a job ever needs a single runner (a lease or a
  lock), it moves to a Worker.
- A slow job shares CPU and database connections with the requests of the API, and the health check of the API says
  nothing about the job. A failed run shows only in the logs.
- A Worker costs a project, an image, an AppHost resource, a Compose entry and a CI job, and buys isolation and an
  independent scale. The consumer pattern (acknowledgement, retries, idempotent handling by key) belongs to the ADR of
  the first Worker, not to this one.
- The three jobs that exist today meet the conditions and stay where they are.
