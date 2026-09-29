# Headless CMS Upskill Notes

## Core patterns

- Content schemas define entry validation rules, so the schema model must be carefully versioned.
- Public API versions should be stable contracts for developers.
- API keys should be hashed at rest and plaintext should only be shown once.
- Rate limits should be tracked per key and endpoint family.
- Webhooks should be delivered from an outbox with retry and backoff.

## Production checklist

- Validate dynamic fields on every entry write.
- Support draft and published views separately.
- Document public API error formats and pagination.
- Sign webhook payloads.
- Keep webhook attempts observable for developers.

## Interview prompts

- What makes a schema-that-defines-schemas difficult?
- How would you version public APIs without duplicating every controller?
- Why hash API keys instead of encrypting them?
- How do webhook retries avoid duplicate side effects for receivers?
