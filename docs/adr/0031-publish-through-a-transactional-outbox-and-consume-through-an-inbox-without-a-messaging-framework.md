# 31. Publish through a transactional outbox and consume through an inbox, without a messaging framework

## Status

Accepted (December 2026)

## Context

A service that saves a ride and then publishes `RideRequested` does two things that cannot be one transaction. If the
process stops between them, or the broker is down, the ride exists and nobody hears about it. Publishing first is worse:
an event announces a change that never happened. RabbitMQ confirms a publication only after the fact, and a consumer
can receive the same message twice, because it can fail after its effect and before its acknowledgement.

So the wish is at-least-once delivery, with an effect that happens once for each consumer.

A messaging framework such as MassTransit offers an outbox and an inbox, but its recent versions are commercially
licensed, which the repository does not accept. The pieces are small and the repository already has the publisher and
the consumer (ADR 0028), so a framework would add a model of its own on top of them.

## Decision

We will write the event to an outbox table in the database of the service, and record the handled messages in an inbox
table, with our own code in `Rotamo.Infrastructure.CrossCutting.Messaging`.

- **Outbox.** `IOutbox.Enqueue` adds an `OutboxMessages` row to the context of the unit of work. The use case saves once,
  so the business data and the event are committed together. Nothing is sent in the request.
- **Publisher.** A hosted service reads a batch of pending rows inside a transaction with `UPDLOCK, READPAST, ROWLOCK`,
  so replicas of a service never take the same rows. It publishes each row with publisher confirms and the
  `mandatory` flag (ADR 0028), marks the row as published only after the confirmation, and commits. A row that fails
  stays pending with its attempts and last error, and the rest of the batch goes on. It deletes published rows after a
  retention period.
- **Inbox.** `IInbox.TryRegisterAsync(consumer, messageId)` adds an `InboxMessages` row, whose key is the consumer and
  the message id of the envelope (ADR 0029). The handler applies its effect only when the message is new and saves once,
  so the record and the effect are committed together. If two deliveries race, the second save fails on the key, the
  message is retried, and the retry finds the record and does nothing.
- **Dead letters.** `DeadLetterWriter` implements the seam of ADR 0030 over a `DeadLetters` table. If the database is
  down it throws, and the consumer does not acknowledge the message.
- The three tables are technical records, not domain entities. Their types are internal to the messaging project, and
  the tables live in a `messaging` schema of the database of the service, apart from the `domain` schema of the business
  tables. A service adds them to its model with `ApplyMessaging()` and its migrations, and registers the rest with
  `AddReliableMessaging<TContext>()`. The Application layer sees only `IOutbox` and `IInbox`.

## Consequences

No event is lost when the broker or the service stops, and a repeated message has a single effect. Delivery to the
broker is at least once: a crash after a confirmation and before the commit publishes the row again, which the inbox of
each consumer absorbs. Order is not global. Replicas publish in parallel and a failed row is retried later, so a
consumer must compare the aggregate version of the envelope (ADR 0029) instead of trusting arrival order.

Events leave the service after a short delay, the polling interval, and not inside the request. Every service that
publishes or consumes carries three tables and their migrations, and the outbox grows until the retention clean-up
runs. A row that never publishes, for example for an unroutable event, is retried for ever and has to be found by an
operator through its attempts and error. We own the code and its tests instead of using a framework.
