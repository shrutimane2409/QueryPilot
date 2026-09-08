# QueryPilot Frontend

A polished React + TypeScript frontend for the QueryPilot .NET 8 API.

## Features

- Natural-language → SQL → safe execution workspace
- Editable generated SQL with a manual Execute action
- Live tabular results and execution metadata
- SQL explanation
- PostgreSQL error resolution
- AI memory management
- Responsive dark dashboard UI
- Swagger shortcut
- Local Ollama-friendly API integration

## Run locally

From `QueryPilot/frontend`:

```bash
npm install
npm run dev
```

Open `http://localhost:5173`.

The frontend expects the API at `http://localhost:8080` by default. To change it:

```bash
cp .env.example .env
```

Then set:

```text
VITE_API_URL=http://localhost:8080
```

The API must have CORS enabled for `http://localhost:5173`.

## Build

```bash
npm run build
```
