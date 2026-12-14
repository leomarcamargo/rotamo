@AGENTS.md

## Claude Code

Rules in `.claude/rules/` load when a matching file is read or edited:

- `code-organization.md`: any `.cs` file.
- `dependencies.md`: `.csproj` files and `Directory.Packages.props`.
- `persistence.md`: persistence projects.
- `domain.md`: Domain projects.
- `api.md`: API projects.
- `concurrency.md`: the Rides service and the Redis building block.
- `backoffice.md`: the Blazor back office in `src/Web/`.
- `gateway.md`: the YARP gateway in `src/Gateway/` (routing and edge policies, no business rule).
- `testing.md`: everything under `tests/`.

Skills in `.claude/skills/`:

- `verify`: run before presenting a change as done.
- `add-migration`: any change to an EF Core model.
- `new-service`: add a microservice.
- `new-endpoint`: add or change a route with its use case, validator, `.http` entry and tests.
- `new-backoffice-page`: add or change a page of the back office with its typed client method, navigation and tests.
- `write-adr`: record an architecture decision.

Agents in `.claude/agents/`:

- `code-conventions-reviewer`: after writing C# and before asking to commit, give it the list of changed files.

Hooks in `.claude/hooks/` (PowerShell 7) format edited `.cs` files and block edits to migrations, the generated
Compose file and secrets. When a hook blocks a change, use the generator; do not work around it.

If you create a project or delegate work to a subagent, pass on the code rules above.
