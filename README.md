# 30. Headless CMS with Public API (.NET + React)

ASP.NET Core minimal API and React TypeScript twin of the headless CMS capstone in [elirc/newcodex3-30-headless-cms](https://github.com/elirc/newcodex3-30-headless-cms): content types defined as data, entries validated against them, publish and unpublish, hashed API keys shown once, a versioned public read endpoint with per-key rate limiting, and a webhook delivery preview on publish.

## What is actually inside

- **One server file.** [server/Program.cs](server/Program.cs) (139 lines): seven endpoints, a required-field validator, an in-memory sliding-window rate limiter, a SHA-256 helper, and the model types. Seed: an `article` content type with four fields, one published entry, one API key whose plaintext is `cms_live_demo`, and one webhook endpoint.
- **No packages.** [HeadlessCms.Api.csproj](server/HeadlessCms.Api.csproj) targets `net8.0` with only the Web SDK: no database, no Redis, no HTTP client for webhooks, no admin authentication.
- **Public API** at `/api/v{version}/content/{apiName}?apiKey=...`: the key travels in the query string, must have the `content:read` scope, and is limited to 60 requests per minute per key (429 when exceeded).
- **Webhooks are a preview.** Publishing returns delivery objects for enabled endpoints; they are not stored, signed, or sent.
- **The React client is a static mock** of the admin surface; it never calls the API.

## Running it

Not run for this guide. With the .NET 8 SDK, `dotnet run --project server` should start the API. The client is a standalone Vite package whose `tsconfig.json` extends `../../../tsconfig.base.json` from the parent monorepo [elirc/newcodex3](https://github.com/elirc/newcodex3).

## Production direction (not implemented here)

- Content schemas stored as data and every entry write validated against the field kinds, not only required-ness.
- API keys hashed, shown once, sent in a header, scoped and revocable.
- Public API versions as stable contracts; webhooks dispatched from an outbox with signatures, retries, and backoff.

[docs/upskill.md](docs/upskill.md) walks every endpoint with line references, lists verified defects, compares this twin with the TypeScript one, and gives exercises with Checks that run without `dotnet`.
