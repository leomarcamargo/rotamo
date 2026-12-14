# Architecture diagrams

The diagrams are draw.io files in this folder, so they can be edited and exported again.

## Architecture

The applications and what each one talks to: the client, the gateway, the four services, the platform services they use
(identity and secrets) and the data each service owns. It shows only what is implemented; a story that adds
something (the back office, messaging, a new service) adds it to the diagram.

![Architecture](./architecture.png)

Source: [`architecture.drawio`](./architecture.drawio).

To change it, open the `.drawio` file in draw.io, edit it, and export it again as PNG (scale 150%, border 20) over
`architecture.png`. A story that adds a service, a container or a connection updates both files.

### Components

#### Client

- **Client**: any application that consumes the public API over HTTPS with a Keycloak access token.

#### Edge

- **Gateway** (YARP, port 5000): the only entry point. It publishes only the public routes, rejects calls without a valid
  token, limits the rate per user and per IP and the size of a request, sets CORS and a correlation id. It has no business
  rule.

#### Applications

- **Fleet** (port 5102): vehicles, their state, idempotent reservations and telemetry.
- **Rides** (port 5103): the ride lifecycle. A start asks Accounts for the account status, takes a Redis lock, reserves the
  vehicle in Fleet and stores the ride. Finishing a ride reads the telemetry in Fleet.
- **Accounts** (port 5101): profiles, documents, payment methods and the blocking of an account. It sends the profile photo
  and the scans of the documents to Files.
- **Files** (port 5106): every user file. It is internal: the gateway has no route to it.

A service never references another service: they talk only through their APIs.

#### Platform

- **Keycloak**: identity. The gateway and every API validate the token with their own audience, and a service calls another
  with its own client.
- **OpenBao**: secrets. Each service reads its client secret with its own AppRole.

#### Data

- **fleet-db**, **rides-db**, **accounts-db**, **files-db**: SQL Server databases, one per service, each with its own login.
  No service reads the database of another.
- **Redis**: the distributed locks of Rides. If Redis fails, the database still guarantees one active ride.
- **Blob storage** (Azurite locally): the files of Files, in one private container per folder.
