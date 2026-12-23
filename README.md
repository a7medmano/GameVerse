# GameVerse

A free-to-play game browser: a category menu, a grid of games, and a details view for one game.

The pages used to call a game catalogue straight from the browser, with the API key written into the
JavaScript — so the key was in the public bundle, in the repository history, and in anyone's network
tab. The same screens now read from this project's own API, which holds the key on the server, stores
the catalogue in a table and refreshes it at most every six hours.

## What is here

| Path | What it is |
| --- | --- |
| `api/` | ASP.NET Core (.NET 11) API: the games list, the categories, one game, health. |
| `web/` | Angular 22 app: the same header, menu, cards and details panel, with the original styles. |
| `index.html`, `js/`, `css/`, `image/`, `webfonts/` | The original static pages, kept for reference. The app does not use them. |

## API

| Method | Route | What it does |
| --- | --- | --- |
| `GET` | `/api/games?category=&q=` | Games from our table, optionally filtered by category or title. |
| `GET` | `/api/games/categories` | The categories the menu offers. |
| `GET` | `/api/games/{id}` | One game, with its long description. |
| `GET` | `/api/health` | Liveness, games stored, last sync, whether the catalogue key is set. |

The catalogue is read with `RAPIDAPI_KEY`, which never leaves the server. A sync runs when the stored
catalogue is older than six hours, one at a time, and a failed sync leaves the games already stored in
place instead of emptying the page. A game's long description is fetched the first time someone opens
it and kept after that.

Every failure is an RFC 9457 problem document (`application/problem+json`) with a `traceId`; an
unknown route is a 404 problem and a known route with the wrong method is a 405 with `Allow`.

## Running it

```bash
cd api
RAPIDAPI_KEY=... dotnet run            # http://localhost:5080/api/health

cd web
npm install                            # sass is pinned to ^1.108.2: the Angular build's vite peer refuses 2.x
npm start                              # http://localhost:4300
```

`web/src/environments/environment.ts` holds the API host the app calls.

## Deploying

`render.yaml` creates the API (Docker) and the web build (static site) on Render's free plan. The
database is Neon's free tier, set as `DATABASE_URL` in the service's Environment tab, because a Render
workspace holds only one active free Postgres. Set `RAPIDAPI_KEY` and `CORS_ORIGINS` there too.
