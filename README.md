# Napp

My self-hosted assistant for finding LIA placements and junior developer jobs.

Work in progress.

## Stack

- ASP.NET Core 10
- React and TypeScript
- Docker Compose

## Run

```bash
docker compose up --build
```

Open http://localhost:3000.

## Develop

```bash
dotnet run --project backend/Napp.Api
```

```bash
cd frontend
npm ci
npm run dev
```
