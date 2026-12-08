<p align="center">
  <img src="docs/logo.png" alt="Napp logo: a fishing hook and a briefcase" width="200" />
</p>

# Napp

My self-hosted assistant for finding LIA placements and junior developer jobs.

Work in progress.

## Stack

- ASP.NET Core 10
- React and TypeScript
- PostgreSQL
- Docker Compose

## Run

```bash
cp .env.example .env
docker compose up --build
```

Open http://localhost:3000.

## Develop

```bash
docker compose up -d db
dotnet run --project backend/Napp.Api
```

```bash
cd frontend
npm ci
npm run dev
```
