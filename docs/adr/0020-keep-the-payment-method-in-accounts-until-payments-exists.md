# 20. Keep the payment method in Accounts until the Payments service exists

## Status

Accepted (December 2026)

## Context

A person pays with a tokenized card. The token is issued by a payment gateway, and only the token and the data to show it
(brand and last four digits) are kept; the card number never reaches Rotamo. Two services could own it:

- Accounts, which owns everything else a person edits about themselves. It exists today.
- Payments, which charges the token and talks to the gateways. It arrives in release v0.6, and until then there is nothing
  that charges.

Putting the payment method in Payments now would create a service with no other reason to exist, only to hold a table.
Leaving it in Accounts has a cost too: Payments will have to ask Accounts for the token of every charge.

The first version kept one payment method inside the account row. A person has several cards, and one of them is charged,
so the payment method needs its own table, and the account row should keep only identity, status and the photo reference.

## Decision

We will keep the payment method in Accounts until the Payments service exists.

- `PaymentMethod` is its own entity with its own repository. An account has several, and exactly one is the default. The
  first one added is the default, and removing the default makes the oldest one that remains the default. A filtered unique
  index guarantees at most one default per account in the database, so two concurrent requests cannot create two.
- The person manages them under `/api/v1/me/payment-methods`. The token is never returned to the person or to an operator.
- Payments reads the default one with `GET /api/v1/accounts/{id}/payment-method`, with the scope
  `accounts.payment-methods.read` that only `rotamo-payments` has (ADR 0017). This route is the contract between the two
  services, so the table can move later without changing it.
- The status history of the account is also its own entity, so `Account` does not carry the data of past blocks.

## Consequences

Until v0.6 there is no extra service to run or secure, and the route Payments will call already exists and is tested.
After v0.6, every charge costs a call from Payments to Accounts, and Accounts holds the one piece of billing data that
does not belong to a profile.

Whether the payment method moves to Payments is decided when that service is built. Moving it means copying the table and
pointing the route at the new owner, and the route and its scope stay the same.
