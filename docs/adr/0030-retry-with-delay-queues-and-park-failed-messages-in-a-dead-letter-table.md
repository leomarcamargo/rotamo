# 30. Retry with delay queues and park failed messages in a dead-letter table

## Status

Accepted (December 2026)

## Context

A consumer fails for reasons that often pass: a database that is restarting or a provider that is slow. Requeueing the
message at once makes the consumer fail again in a tight loop, and blocks a queue whose messages must stay in order.
RabbitMQ has no delayed delivery of its own, and the delayed message plugin is not part of the standard image.

Some messages never succeed: a body that cannot be read, or a rule that refuses it. Leaving them in a broker dead-letter
queue hides them from operators, who cannot search them, see why they failed or replay them after a fix.

## Decision

We will retry through delay queues and park the messages that fail for good in a table of the consuming service.

- Each consumer queue has three delay queues, `<queue>.retry.10s`, `<queue>.retry.1m` and `<queue>.retry.5m`.
- A delay queue has no consumer. It has a message TTL, and its dead-letter exchange is the default exchange with the
  original queue name as routing key, so an expired message returns to the original queue.
- A consumer that fails a message for a transient reason publishes it to the next delay queue, with an attempt counter in
  a header, and acknowledges the original. Setup declares the delay queues with the rest of the catalog (ADR 0009).
- A message that exhausts the delays, or fails for a permanent reason (a malformed body, an unknown type), is written to
  a `DeadLetters` table in the database of the consuming service, with the envelope, the body, the queue and the error,
  and then acknowledged. If the database is down, the message is not acknowledged and returns to its queue.
- An operator lists the dead letters and replays one through the outbox of the service, after the cause is fixed.

## Consequences

Retries are spaced without a plugin and each delay is visible as a queue. A retried message returns behind the ones
that arrived meanwhile, so retrying changes the order, which the aggregate version of the envelope (ADR 0029) detects.
The TTL is fixed per queue, so a new delay is a new queue. Dead letters are searchable and survive a broker reset, at the
price of a table in every consuming service and of a replay path that must be protected, because it republishes events.
