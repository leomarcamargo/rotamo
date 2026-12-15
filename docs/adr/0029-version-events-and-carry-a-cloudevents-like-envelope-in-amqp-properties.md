# 29. Version events and carry a CloudEvents-like envelope in AMQP properties

## Status

Accepted (December 2026)

## Context

Consumers need to know what an event is, drop repeated messages, ignore a message that arrives after a newer one, and
follow a request across services. A publisher must be able to change a payload without breaking consumers that have not
been updated.

Putting the metadata in the JSON body mixes it with the business data, and a consumer must parse the body before it can
decide what to do with the message, for example to send a malformed one to the dead letters.

## Decision

We will version events in their type and carry the metadata outside the body.

- An event type ends with its version, `ride.finished.v1`, and the type is the routing key (ADR 0028). A breaking change
  is a new type, `ride.finished.v2`, published next to the old one until its consumers move.
- The envelope follows the CloudEvents attributes and is written in the AMQP application headers with the
  `cloudEvents:` prefix: `id`, `type`, `source`, `time`, `subject`, `correlationid`, `traceparent` and
  `aggregateversion`. The body holds only the payload, in JSON with camel case names and enums as text.
- `aggregateversion` is the version of the aggregate after the change. A consumer ignores a message whose version is
  not newer than the one it has applied.
- Event contracts, the envelope and the JSON options live in `Rotamo.Contracts`. A payload carries identifiers and
  values, never a type of a service domain.

## Consequences

A consumer reads the envelope without parsing the body, and a message it cannot read is easy to park. Adding an optional
field to a payload is not a new version, and removing or renaming one is. Two versions of one event can be in flight at
the same time. The headers are strings, so the envelope does not depend on the client library. Every event type needs a
round-trip contract test.
