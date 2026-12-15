# Integration events

The v1 events of Rotamo. The contracts are in `src/BuildingBlocks/Rotamo.Contracts/Events`, the topology in
`Topologies/RotamoTopology.cs`, and the decisions in ADRs [0028](../adr/0028-use-rabbitmq-as-the-event-bus-with-one-exchange-per-context-and-one-queue-per-consumer.md),
[0029](../adr/0029-version-events-and-carry-a-cloudevents-like-envelope-in-amqp-properties.md) and
[0030](../adr/0030-retry-with-delay-queues-and-park-failed-messages-in-a-dead-letter-table.md).

## Envelope

Carried in the AMQP application headers, with the `cloudEvents:` prefix. The body is the JSON payload.

| Header | Meaning |
|---|---|
| `id` | Unique message id, used by the inbox to drop repeated messages |
| `type` | Versioned event type, also the routing key |
| `source` | Service that published the event |
| `time` | When the event happened (ISO 8601) |
| `subject` | Id of the aggregate the event is about |
| `correlationid` | Ties together every message of one business operation |
| `traceparent` | W3C trace context of the publisher |
| `aggregateversion` | Version of the aggregate after the change |

## Events

| Type (routing key) | Exchange | Payload |
|---|---|---|
| `ride.requested.v1` | `rotamo.rides` | `rideId`, `accountId`, `vehicleId`, `requestedAt` |
| `ride.started.v1` | `rotamo.rides` | `rideId`, `accountId`, `vehicleId`, `startedAt` |
| `ride.finished.v1` | `rotamo.rides` | `rideId`, `accountId`, `vehicleId`, `startedAt`, `finishedAt`, `odometerKm`, `energyPercent` |
| `ride.cancelled.v1` | `rotamo.rides` | `rideId`, `accountId`, `vehicleId`, `cancelledAt` |
| `ride.failed.v1` | `rotamo.rides` | `rideId`, `accountId`, `vehicleId`, `reason`, `failedAt` |
| `vehicle.unlocked.v1` | `rotamo.fleet` | `vehicleId`, `rideId`, `unlockedAt` |
| `vehicle.unlock-failed.v1` | `rotamo.fleet` | `vehicleId`, `rideId`, `reason`, `failedAt` |
| `vehicle.status-changed.v1` | `rotamo.fleet` | `vehicleId`, `previousStatus`, `status`, `changedAt` |

## Queues

| Queue | Receives | Notes |
|---|---|---|
| `fleet.rides-events` | `ride.requested`, `ride.failed`, `ride.cancelled`, `ride.finished` | Consumed by `Rotamo.Fleet.Worker` |
| `rides.fleet-events` | every Fleet event | Single active consumer; consumed by `Rotamo.Rides.Worker` |
| `billing.rides-events` | every ride event | Holds events until Billing exists |
| `notifications.rides-events` | every ride event | Holds events until Notifications exists |

Each queue has `<queue>.retry.10s`, `.1m` and `.5m`: no consumer, a message TTL, and the default exchange as dead-letter
exchange with the original queue as routing key.
