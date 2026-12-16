# CLAUDE.md

A grocery list app for learning SSR, a BFF, and deploying to AWS. See README.md for setup.

- `apps/web`: React Router 8 (SSR + BFF), TypeScript, pnpm
- `apps/api`: .NET 10 minimal API, EF Core, Postgres (Docker, port 5433)

## Commands

Run from the repo root.

| Purpose | Command |
| --- | --- |
| Install | `pnpm install && dotnet tool restore` |
| Database | `pnpm db:up`, then `pnpm db:migrate` |
| Build everything | `pnpm build` |
| Type-check the web app | `pnpm typecheck` |
| Regenerate the API client | `pnpm gen:api` |
| Lint the web app | `pnpm lint` |
| Run the web tests | `pnpm test` |
| Run the API tests (needs Docker) | `dotnet test` |
| Web coverage report (`apps/web/coverage/`) | `pnpm test:coverage` |
| API coverage report (`TestResults/*.cobertura.xml`) | `pnpm test:api:coverage` |

Before a PR, `pnpm build`, `pnpm typecheck`, `pnpm lint`, `pnpm test` and `dotnet test` must pass. The web tests (Vitest, Testing Library, MSW) sit next to the code as `*.test.ts(x)`, with shared setup in `apps/web/test/`.

## Rules

- Never apply migrations at app startup. Never edit a migration that has been applied anywhere.
- `apps/api/openapi.json` and `apps/web/app/lib/api.generated.ts` are generated and committed. After an API change, run `pnpm gen:api` and commit both.
- `apps/web/app/lib/api.server.ts` is hand-written.
- The browser only talks to the BFF. Secrets and `API_URL` stay server-side.
- Follow `.editorconfig`: 2 spaces, 4 for C#.

### Tests

- API integration tests run as Development, the `WebApplicationFactory` default. Override only what must differ, in `ApiFactory` (`UseSetting`, `ConfigureTestServices`). Don't change the environment.
- Tests must not depend on the order of rows created in the same millisecond. v7 GUIDs aren't monotonic within one.
- Web tests mock the API with MSW at `API_URL` (`apps/web/test/msw.ts`). A request with no handler fails the test. Declare each response a test relies on with `server.use`.

### Configuration

- Never put secrets in `appsettings*.json` or in a task definition's plain `environment`. Reference them through the task definition's `secrets`.
- A config provider added in `Program.cs` (e.g. Secrets Manager) overrides everything, including tests: load it only outside Development.

## Standards for Claude's work

- Separate what was verified, and how, from what was assumed: in PR descriptions, review findings and summaries.
- Before applying a fix, including a review finding, say what else it changes. Look hardest at config, environment, DI, auth and migrations, where passing tests prove little.
- Don't apply a review finding marked plausible without checking it first.
- Prefer evidence to recall: run it, probe it, or read the library's source at the version in use.
- When raising an issue or a decision, link the exact lines and quote the few that matter.

## How we work: parallel, through pull requests

Jay and Claude work at the same time, so each works in a separate checkout.

- **Jay** works in the main checkout.
- **Claude** works only in its own git worktree, one per task, on a branch named `claude/<short-task-name>`. Claude never edits, stashes, commits or switches branches in Jay's checkout.
- **`main` is protected.** Every change, Jay's included, lands through a pull request. Nobody pushes to `main` directly.
- **Only Jay merges.** Claude never merges a PR, enables auto-merge or force-pushes to `main`.
- **`PLAN.md`, `ISSUES.md` and `NOTES.md` live outside the repo,** in the parent folder, so they never go through a PR. Parallel sessions can overwrite each other there: only one session edits them at a time, and only the entries for its own task.
- **Run only as many parallel tasks as Jay can review.**

### When Claude does a task

1. Start from the latest `origin/main` in a new worktree, unless the session names another base branch. Open the PR against the same branch you started from.
2. Keep the change to one purpose. If it grows past that, split it into separate PRs.
3. For new tests: run them several times to catch flakiness. For important ones, break the code on purpose and confirm they fail.
4. Before opening the PR: `git fetch origin && git rebase origin/main` (or the session's base branch), then `pnpm build`, `pnpm typecheck`, `pnpm lint`, `pnpm test` and `dotnet test`.
5. Open the PR with the template in `.github/pull_request_template.md`, filled in. Say what wasn't tested.
6. Fix CI failures and answer review comments on the same branch. After applying review findings, re-check the fix diff for side effects before pushing.
7. Once the PR is merged or closed, delete the worktree and branch.

### When Claude reviews a PR

- Review against the PR's base branch, in a separate worktree, never in Jay's checkout.
- Review in a fresh session, not the one that wrote the code.
- Focus on bugs, security, missed rules from this file, and duplicated helpers. Keep style nits few and label them.
- Mark each finding verified or plausible. Verify before suggesting a fix, and say what the fix would change besides the bug.
- These rules override a review skill's or tool's defaults. If its mode says not to verify, verify anyway. A finding that stays plausible gets no suggested fix. Check claims about timing, ordering or library behaviour in the library's source at the installed version, or with a probe.
- Post comments on the PR. Change Jay's branch only when asked.

### Shared decisions

If a task changes something other work depends on (the API contract, the database schema, shared types or config), say so in the PR description. Two tasks that touch the same files go one at a time.
