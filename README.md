<p align="center">
  <img src="docs/logo.png" alt="Napp logo: a fishing hook and a briefcase" width="200" />
</p>

<h1 align="center">Napp</h1>

<p align="center">
  <strong>Finds developer jobs in Sweden, scores them against your profile with a local AI and sends them to Telegram.</strong>
</p>

<p align="center">
  <a href="https://github.com/Megjafari/napp/actions/workflows/ci.yml"><img src="https://github.com/Megjafari/napp/actions/workflows/ci.yml/badge.svg?branch=main" alt="CI status" /></a>
</p>

Napp is a self-hosted job finder for internships and junior roles in .NET, backend, DevOps and cloud.

The name is Swedish for a bite on the fishing line.

## What it does

- **Finds jobs** through the Swedish Public Employment Service's open [JobTech API](https://jobsearch.api.jobtechdev.se/).
- **Filters out noise** such as senior roles and ads that ask for three or more years of experience.
- **Scores each job** by comparing its requirements with your profile, and shows why.
- **Sends new jobs to Telegram** with a link to the ad.
- **Runs every night**, or whenever you press the button.
- **Searches where you want**, in selected counties or all of Sweden, with or without remote jobs.

## How it works

```mermaid
flowchart LR
    JobTech["JobTech API"] -->|job ads| Filter["Rule-based<br/>filter"]
    Filter -->|relevant jobs| Match["AI matching"]
    Profile["Your profile"] --> Match
    Match -->|scored jobs| Web["Web app"]
    Filter -->|new jobs| Telegram["Telegram"]
    Web --> You["You decide<br/>what to apply for"]
    Telegram --> You
```

### Matching

The AI doesn't set the score. It finds the requirements in the ad, and ordinary code checks the answer and calculates the score.

```mermaid
sequenceDiagram
    participant API as Napp API
    participant AI as Ollama
    participant DB as PostgreSQL

    API->>DB: Get the profile and the next unmatched job
    API->>AI: Job ad and profile with numbered lines
    AI-->>API: Requirements, quotes and profile line numbers
    API->>API: Drop requirements whose quote is not in the ad
    API->>API: Calculate the score
    API->>DB: Save the score and requirements
```

- Every requirement needs a word-for-word quote from the ad, or it is dropped.
- The AI can only mark a requirement as met by pointing to a line in the profile.
- Required skills count double, and senior roles get at most 30%.
- Job ads are untrusted input. The AI can only return data in a fixed format and can't take any actions.

The AI can still make mistakes, such as pointing to the wrong profile line or misreading an ad as senior. That's why the app shows the quotes behind every score.

## Architecture

```mermaid
flowchart LR
    Browser["Browser"] -->|home network or Tailscale| Web

    subgraph Coolify["Coolify · Docker Compose"]
        Web["web<br/>React + nginx"] -->|/api| Api["api<br/>ASP.NET Core"]
        Api --> Db[("db<br/>PostgreSQL")]
    end

    subgraph Cluster["Kubernetes · GPU node"]
        Ollama["Ollama<br/>Gemma 4 12B on an RTX 3060"]
    end

    Api --> Ollama
    Api --> JobTech["JobTech API"]
    Api --> Telegram["Telegram Bot API"]
```

Napp runs in a [homelab](https://github.com/Megjafari/homelab). The model runs on a local GPU, so the profile isn't sent to an outside AI service.

| Part | Technology |
| --- | --- |
| Backend | ASP.NET Core 10, Entity Framework Core |
| Frontend | React 19, TypeScript, Vite |
| Database | PostgreSQL 18 |
| AI | Ollama with Gemma 4 12B |
| Tests | xUnit, Testcontainers |
| CI | GitHub Actions with [platform-pipelines](https://github.com/Megjafari/platform-pipelines) |
| Hosting | Docker Compose on Coolify, Ollama on Kubernetes |

## Getting started

You need [Docker](https://docs.docker.com/get-docker/).

```bash
git clone https://github.com/Megjafari/napp.git
cd napp
cp .env.example .env
docker compose up --build
```

Open http://localhost:3000, go to **Min profil** and press **Sök och matcha**. The interface is in Swedish.

> [!WARNING]
> Napp has no login. Keep it on a private network.

### Settings

Set these in `.env`. Only the database password is required.

| Variable | Purpose |
| --- | --- |
| `POSTGRES_PASSWORD` | Database password. Change it before you deploy. |
| `TELEGRAM_BOT_TOKEN` | Token from [@BotFather](https://t.me/BotFather). Leave empty to turn Telegram off. |
| `TELEGRAM_CHAT_ID` | The chat that gets the messages. |
| `AI_BASE_URL` | Address of your Ollama server, without `/v1`. Leave empty to turn matching off. |

For matching, download the model on your Ollama server:

```bash
ollama pull gemma4:12b-it-qat
```

## Development

You need the .NET 10 SDK and Node.js 24. Start the database and the API:

```bash
docker compose up -d db
dotnet run --project backend/Napp.Api
```

Start the frontend in another terminal:

```bash
cd frontend
npm ci
npm run dev
```

Run the tests. Docker must be running, because they use a real PostgreSQL database:

```bash
dotnet test backend/Napp.slnx
```

## Roadmap

**Done**

- [x] Job search and filtering
- [x] Web app
- [x] Telegram notifications
- [x] AI matching on a local GPU
- [x] Search filters and nightly runs

**Next**

- [ ] Only send good matches to Telegram, and say when a search is done
- [ ] Back up the database
- [ ] Add a login

**Later**

- [ ] Chat with the AI in Telegram
- [ ] Draft cover letters based only on real experience
- [ ] Track applications
- [ ] Measure how accurate the matching is

Two rules apply to every feature: **Napp never applies for a job without your approval, and the AI must never invent experience.**
