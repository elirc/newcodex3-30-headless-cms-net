# 30. Headless CMS with Public API (.NET + React)

ASP.NET Core and React TypeScript capstone clone for dynamic content types, entries, publishing, versioned public APIs, API keys, rate limits, and publish webhooks.

## What is inside

- Minimal API for schema-defined content types, entry validation, publish/unpublish, hashed API keys, versioned public reads, rate limiting, and webhook enqueueing.
- React admin surface for content types, entries, API keys, and webhook delivery state.
- Docs focused on developer-user design, meta-modeling, API versioning, key auth, and retry/backoff.

## Production architecture

- Store content schemas as data, then validate entry JSON against those schemas.
- Hash API keys and only show plaintext once.
- Version public API contracts independently from admin internals.
- Dispatch webhooks from an outbox with retry and exponential backoff.
