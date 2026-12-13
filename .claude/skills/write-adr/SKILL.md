---
name: write-adr
description: Write an Architecture Decision Record in docs/adr with the repository format and update the index. Use when a decision about architecture, technology or a cross-service convention has to be recorded.
---

# Write an ADR

ADRs are written in English, in `docs/adr/NNNN-kebab-case-title.md`. The number is the next one in writing order.

```markdown
# N. Title

## Status

Accepted (Month Year)

## Context

The problem and the forces, including the alternatives considered.

## Decision

We will ...

## Consequences

What gets easier, what gets harder and what has to be watched.
```

## Rules

- State the decision with "We will".
- An ADR is never edited to change its meaning and never cites later decisions; it builds only on earlier ones.
- A reversal is a new ADR, and the old one is marked `Superseded`.
- Write plain prose, as an engineer would. Keep each record short.

## Index

Add the record to the table in `docs/adr/README.md`, with the columns
`ADR | Decision | Status | Builds on | Refined by`. The index is the only place that shows which later ADRs refine an
earlier one, so update "Refined by" of the records the new one builds on.

If `docs/adr/` has no `README.md` or `template.md` yet, create them with this format.
