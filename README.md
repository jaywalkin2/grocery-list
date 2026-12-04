# Grocery list

A small grocery list app used to learn SSR, a BFF, and deploying to AWS.

- `apps/web`: React Router (SSR + BFF)
- `apps/api`: .NET minimal API with Postgres

## Prerequisites

Versions are pinned in the repo:

- Node 26 (`.nvmrc`)
- pnpm 12.23 (`packageManager` in `package.json`)
- .NET SDK 10.0 (`global.json`)

Docker is needed for Postgres.

## Getting started

```bash
pnpm install
dotnet tool restore
pnpm db:up        # Postgres on localhost:5433
pnpm db:migrate   # apply EF Core migrations
```

Then, in two terminals:

```bash
pnpm dev:api      # http://localhost:5080
pnpm dev:web      # http://localhost:5173
```

The web app calls the API at `API_URL` (default `http://localhost:5080` outside production). See `apps/web/.env.example`.

## The API contract

Building the API writes `apps/api/openapi.json`. `pnpm gen:api` rebuilds it and regenerates `apps/web/app/lib/api.generated.ts`. Both files are committed. `apps/web/app/lib/api.server.ts` is hand-written and never generated.

## Migrations

```bash
dotnet ef migrations add <Name> --project apps/api --output-dir Data/Migrations
pnpm db:migrate
```

Migrations are never applied by the app at startup.
