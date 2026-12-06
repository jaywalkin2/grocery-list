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
| Run the API tests (needs Docker) | `dotnet test` |

Before a PR, `pnpm build`, `pnpm typecheck` and `dotnet test` must pass. The web app has no automated tests yet.

## Rules

- Never apply migrations at app startup. Never edit a migration that has been applied anywhere.
- `apps/api/openapi.json` and `apps/web/app/lib/api.generated.ts` are generated and committed. After an API change, run `pnpm gen:api` and commit both.
- `apps/web/app/lib/api.server.ts` is hand-written.
- The browser only talks to the BFF. Secrets and `API_URL` stay server-side.
- Follow `.editorconfig`: 2 spaces, 4 for C#.

## How we work: parallel, through pull requests

Jay and Claude work at the same time, so each works in a separate checkout.

- **Jay** works in the main checkout.
- **Claude** works only in its own git worktree, one per task, on a branch named `claude/<short-task-name>`. Claude never edits, stashes, commits or switches branches in Jay's checkout.
- **`main` is protected.** Every change, Jay's included, lands through a pull request. Nobody pushes to `main` directly.
- **Only Jay merges.** Claude never merges a PR, enables auto-merge or force-pushes to `main`.

### When Claude does a task

1. Start from the latest `origin/main` in a new worktree.
2. Keep the change to one purpose. If it grows past that, split it into separate PRs.
3. Before opening the PR: `git fetch origin && git rebase origin/main`, then `pnpm build`, `pnpm typecheck` and `dotnet test`.
4. Open the PR with the template in `.github/pull_request_template.md`, filled in. Say what wasn't tested.
5. Fix CI failures and answer review comments on the same branch.
6. Once the PR is merged or closed, delete the worktree and branch.

### When Claude reviews Jay's PR

- Review against `origin/main` in a separate worktree, never in Jay's checkout.
- Focus on bugs, security, missed rules from this file, and duplicated helpers. Keep style nits few and label them.
- Post comments on the PR. Change Jay's branch only when asked.

### Shared decisions

If a task changes something other work depends on (the API contract, the database schema, shared types or config), say so in the PR description. Two tasks that touch the same files go one at a time.
