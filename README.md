<p align="center">
  <img src="docs/logo.png" alt="Napp logo: a fishing hook and a briefcase" width="200" />
</p>

<h1 align="center">Napp</h1>

<p align="center">
  Finds developer jobs in Sweden, scores them against your profile with a local AI and sends them to Telegram.
</p>

## How it works

```mermaid
flowchart LR
    Ads["Job ads"] --> Napp["Napp finds jobs"]
    Napp --> AI["Local AI scores them"]
    Profile["Your profile"] --> AI
    AI --> Web["Web app"]
    AI --> Telegram["Telegram"]
```

Every night, Napp searches for new jobs, skips the senior ones and compares the rest with your profile. You see how well each job fits and why.

## Built with

ASP.NET Core, React, PostgreSQL, Ollama and Docker.

## The AI model

Napp uses **Gemma 4 12B** through Ollama, for three reasons:

- **It's private.** It runs on a home GPU, so profiles and CVs aren't sent to an AI service.
- **It fits.** It takes up about 7 GB on a 12 GB RTX 3060.
- **It did best.** It was more accurate than Qwen 3.5 9B on ten real job ads.

Read more in [How Napp works](docs/how-it-works.md).

## Run it

```bash
cp .env.example .env
docker compose up --build
```

Open http://localhost:3000. Add your Telegram bot and Ollama address in `.env` to turn on messages and matching.

Napp has no login yet, so keep it on a private network.

## Roadmap

- [x] Job search with filters
- [x] AI matching
- [x] Telegram checklist with the best matches
- [x] Cover letter drafts and tailored CVs
- [x] Application tracking
- [ ] Login and backups
- [ ] Chat with the AI in Telegram
