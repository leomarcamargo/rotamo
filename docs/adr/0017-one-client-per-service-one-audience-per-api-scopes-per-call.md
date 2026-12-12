# 17. Give each microservice its own client id, each API its own audience, and grant scopes per call

## Status

Accepted (December 2026)

## Context

Services call each other with tokens. One shared client for all of them would be simple, but a leak or a bug in one
service would then grant the permissions of every service, and a token meant for one API would be accepted by all the
others. The logs would also not say which service made a call.

The alternatives were one client with broad roles, or one client per service with every scope always present in its
token. Both give a service more permissions than a call needs. Keycloak (ADR 0007) supports the narrower design with
plain configuration: client scopes, audience mappers and optional scopes.

## Decision

We will register one confidential client per microservice (`rotamo-<service>`) that uses the client credentials flow,
so the `azp` claim names the caller. Each API has its own audience (`rotamo-<api>-api`), added by a client scope with an
audience mapper, and an API accepts only tokens issued for it. Permissions between services are client scopes named
`<api>.<resource>.<action>`. A client is allowed only the audiences and scopes it needs, all of them optional, and has
to ask for the ones a call needs in each token request. A request with no scope gets a
token with no audience. Users sign in through two separate clients, the back office and Scalar, with the authorization
code flow and PKCE.

The secret of each client is an Aspire parameter. The realm import and the OpenBao seed read the same value, so a
service finds in OpenBao what Keycloak expects. The realm file holds only placeholders, and the development values live
in the development settings of the AppHost.

## Consequences

A compromised service can call only the APIs and scopes of its own client, and each call can be traced to a service. A
new call between services means a new scope in the realm and a change to one client, and the realm file grows with the
number of services. Asking for a scope that a client does not have fails with `invalid_scope` instead of being ignored.
Each API must check its audience and the scope of each route; the shared security library does that.
