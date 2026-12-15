# 28. Use RabbitMQ as the event bus with one exchange per context and one queue per consumer

## Status

Accepted (December 2026)

## Context

Rides and Fleet change each other's state through synchronous calls (ADR 0013), so a slow or failed call leaves a ride
half done. State changes must travel as events that survive a consumer being down (ADR 0009) and that each consumer reads
at its own pace.

Kafka was considered. It keeps a replayable log, but it asks for partitions, offsets and a heavier cluster, and the
system needs work queues with retries and per-message acknowledgement more than a log to replay. RabbitMQ is already in
the AppHost and in the Compose file, and it routes by key with little configuration.

## Decision

We will use RabbitMQ as the event bus.

- Each bounded context that publishes events owns one durable topic exchange: `rotamo.rides` and `rotamo.fleet`.
- Each consuming service owns one durable quorum queue per publisher, named `<consumer>.<publisher>-events`
  (`fleet.rides-events`). Two consumers never share a queue.
- A queue is bound to the exchange once per event type it consumes, by the versioned routing key (`ride.finished.v1`).
- A queue whose consumer must see the events of a ride in order is a single active consumer queue
  (`rides.fleet-events`).
- The catalog of exchanges, queues and bindings lives in `Rotamo.Contracts` and `Rotamo.Setup` declares it before any
  service starts, including the queues of consumers that do not exist yet (`billing.rides-events`,
  `notifications.rides-events`).

## Consequences

A publisher knows its exchange and never a consumer. A new consumer is a new queue and its bindings, with no change to
the publisher. Quorum queues keep messages when a broker node is lost, at the price of more disk and latency than
classic queues. Queues of consumers that are not running accumulate messages until they start. Redeclaring a queue with
different arguments fails, so a change to a queue needs a new queue and a migration of its messages.
