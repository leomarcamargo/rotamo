# 25. Expose the system through a YARP gateway that publishes only public routes

## Status

Accepted (December 2026)

## Context

Until now a client reaches each service directly on its own port. That was fine while the services had no identity, but
now that every route needs a token (ADR 0017) three problems remain:

- Some routes exist only for other services: the reservations and the telemetry of Fleet, the payment method, contact and
  status of an account, and the whole Files API. Nothing stops a client from calling them except the scope check.
- The edge policies (rate limit, size limit, CORS, correlation id) would be repeated in every service, each a little
  different, and a service that forgets one is open.
- A client needs one address, and the system needs one place to see and close the way in.

The options were a gateway of our own on YARP, an API gateway product (Ocelot, Kong, a cloud gateway) and no gateway,
leaving each service exposed. YARP is Microsoft's library, MIT licensed (ADR 0004), integrates with the service discovery
that Aspire already provides and is configured with the same routes and clusters file that the team already reads.

## Decision

We will expose the system through a gateway built on YARP, with no business rule, that publishes only public routes.

- **The gateway is the only entry point.** It listens on port 5000 in both modes. The services keep their own ports for
  debugging; nothing outside the system should use them.
- **Public routes are an allow-list.** Each route is written in `appsettings.json` with its path, and an unmatched path
  answers 404. A prefix such as `/api/v1/accounts/**` is not used for Accounts and Fleet, because it would publish the
  routes that only services may call under the same prefix; those get the exact paths and actions instead. A new public
  route is a new line in the gateway. Nothing is published for Files, for the reservations and telemetry of Fleet, for the
  status, contact and payment method of an account, for `/ops/*` or for the `/health` of a service.
- **Destinations are service names** (`http://accounts`) resolved by service discovery, so the same file works under
  Aspire and Compose.
- **The edge is validated at both ends.** The gateway rejects a call with no valid token before it reaches the service:
  signature, issuer, lifetime and an audience of one of the APIs it publishes. It does not check roles, scopes or the
  owner. Each API validates the token again, with its own audience, because a service must not trust that a gateway sits
  in front of it.
- **Edge policies live in the gateway:** a rate limit per signed-in user (the `sub` claim) and per IP address, a body size
  limit per route (2 MB plus framing for the profile photo and 5 MB for the licence scan, the same as Accounts, and 1 MB
  for the rest), CORS from configuration (no origin by default) and a correlation id that the gateway accepts when it is
  well formed, creates otherwise, returns to the caller and sends to the service.
- **The security library accepts several audiences** (`Authentication:Audiences`), for a host that fronts several APIs.

## Consequences

- A route meant for services cannot be reached from outside by a mistake in a prefix, and the list of what is public is
  one file that a reviewer can read.
- Every public route is a line to maintain: adding an endpoint to an API that clients use also means adding it to the
  gateway, or it answers 404. The tests list the public and the internal routes, so forgetting one fails there.
- The gateway adds a hop and is a single point of failure. It keeps no state, so it can run in several copies.
- The limits are counted in memory by each copy of the gateway. With several copies a user gets the limit of each, which
  is acceptable for now; a shared counter is a later decision.
- The size limit at the gateway and the one of the API must agree. A test of the gateway fixes its values; the API still
  enforces its own.
