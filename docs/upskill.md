# Headless CMS (.NET) Upskill Notes

This is the ASP.NET Core minimal API + React twin of the TypeScript `30-headless-cms` ([elirc/newcodex3-30-headless-cms](https://github.com/elirc/newcodex3-30-headless-cms)). The whole server is [Program.cs](../server/Program.cs) (139 lines). Read it top to bottom, then use this guide. Nothing was run with `dotnet`; framework-default behaviour is marked **(verify)**.

## What Is Actually Here

- Content type `ct-article` / `article` ([L10-L19](../server/Program.cs#L10-L19)) with `title` (Text, required), `slug` (Text, required), `body` (Markdown, required), `featured` (Boolean, optional). `FieldKind` also has `Number` and `Date` ([L138](../server/Program.cs#L138)).
- Entry `ent-1` ([L20-L23](../server/Program.cs#L20-L23)), already `Published`, version 1, with its field values in a `Dictionary<string, object?>`.
- API key `key-1` ([L24-L27](../server/Program.cs#L24-L27)) stored as `Hash("cms_live_demo")` with scope `content:read`. Anyone who reads this file knows a working key.
- Webhook `wh-1` ([L28](../server/Program.cs#L28)) pointing at `https://example.test/webhooks/cms`, enabled.
- `rateLimit` ([L29](../server/Program.cs#L29)) maps a key id to a queue of request times; `Allow` ([L106-L117](../server/Program.cs#L106-L117)) locks the queue, drops entries older than the window, and admits up to `max`.

## Endpoint Map

| Method + path | Lines | Behavior |
| --- | --- | --- |
| `GET /api/content-types` | [L31](../server/Program.cs#L31) | All content types |
| `POST /api/content-types` | [L33-L39](../server/Program.cs#L33-L39) | 409 if `ApiName` exists, else create |
| `POST /api/entries` | [L41-L51](../server/Program.cs#L41-L51) | 404 for unknown type, 400 with missing required fields, else create `Draft` |
| `POST /api/entries/{entryId}/publish` | [L53-L61](../server/Program.cs#L53-L61) | `Published`, `Version + 1`, returns webhook delivery previews |
| `POST /api/entries/{entryId}/unpublish` | [L63-L69](../server/Program.cs#L63-L69) | Back to `Draft` |
| `POST /api/api-keys` | [L71-L77](../server/Program.cs#L71-L77) | New key; returns id, name, and plaintext once |
| `GET /api/v{version:int}/content/{apiName}?apiKey=` | [L79-L89](../server/Program.cs#L79-L89) | Key + scope check, rate limit, published entries of that type |

## Trace: A Developer Reads Articles

`GET /api/v1/content/article?apiKey=cms_live_demo`:

1. Route matching binds `version = 1` through the `int` route constraint and `apiName = "article"`; `apiKey` binds from the query string ([L79](../server/Program.cs#L79)).
2. [L81](../server/Program.cs#L81) finds a key whose stored hash equals `Hash(apiKey)` **and** whose scopes contain `content:read`; otherwise `401` ([L82](../server/Program.cs#L82)).
3. `Allow(key.Id, 60, 1 minute)` or `429` ([L83](../server/Program.cs#L83)).
4. Look up the content type by `ApiName` (404 if missing) and return published entries of that type with the requested `version` echoed back ([L85-L88](../server/Program.cs#L85-L88)). The `ContentEntry` objects are returned whole, including `ContentTypeId` and `UpdatedAt`.

## Compared With The TypeScript Twin

| Concern | TypeScript twin | This .NET twin |
| --- | --- | --- |
| Tenancy | Spaces and members; admin routes check membership (except keys and webhooks) | None; one global catalogue, no admin authentication |
| Field kinds | text, number, boolean, assetUrl | Text, Number, Boolean, Markdown, Date |
| Entry validation | Required, type checks, text length, https prefix | Required only |
| Edit entry | `PUT`, which also unpublishes | No edit endpoint |
| Version counter | Incremented on edit | Incremented on every publish |
| Key format | `cms_` + 32 random bytes base64url; 12-character prefix column | `cms_live_` + 16 random bytes hex |
| Key transport | `Authorization: Bearer` | `apiKey` query parameter |
| Scopes | Stored, never checked | `content:read` required |
| Unknown API version | 404 `API_VERSION_NOT_FOUND` | Any integer accepted |
| Bad key | 404 | 401 |
| Rate limit | Redis fixed window, 120/min, 409, shared across instances | In-process sliding log, 60/min, 429, per instance |
| Webhooks | Stored deliveries, HMAC header, backoff, manual delivery route | Preview objects in the publish response only |
| Public projection | `id`, `slug`, `data`, `version`, `publishedAt` | The whole entry object |

## Findings Worth Discussing

1. **API keys in the query string.** [L79](../server/Program.cs#L79) reads `apiKey` from the URL. URLs end up in server access logs, proxy logs, browser history, and `Referer` headers. Use `Authorization: Bearer` (as the TS twin does) and reject keys in query strings.
2. **A known key is seeded.** `Hash("cms_live_demo")` ([L26](../server/Program.cs#L26)) means the plaintext is in source control. Seed keys should be generated at startup and printed once, as the TS twin's seed does.
3. **Field kinds are not enforced.** `Validate` ([L93-L104](../server/Program.cs#L93-L104)) only checks required fields; `title: 42`, `slug: true`, and a `body` object all pass. Verified with a JavaScript port. Fields not in the content type are also accepted and returned by the public API.
4. **Every integer is a valid API version.** The `{version:int}` constraint ([L79](../server/Program.cs#L79)) makes `/api/v2/...` and `/api/v999/...` return the same data as `v1`, so clients can depend on versions that do not exist. Match `v1` literally or validate the value and return 404.
5. **No admin authentication.** Anyone can create content types, entries, and API keys (with any scopes, [L71-L77](../server/Program.cs#L71-L77)) and publish or unpublish anything.
6. **Webhook deliveries are fiction.** [L59](../server/Program.cs#L59) builds delivery records inside a LINQ `Select` that only runs when the response is serialized; nothing is stored, signed, retried, or sent. Because the query is lazy, enumerating it twice would mint different GUIDs.
7. **Publishing bumps the version every time.** [L58](../server/Program.cs#L58) increments on publish even when nothing changed, and there is no edit endpoint, so the counter tracks publish clicks rather than content revisions.
8. **Public responses expose internal objects.** [L88](../server/Program.cs#L88) returns `ContentEntry` instances; any property added later becomes part of the public contract by accident. Map to a DTO per API version.
9. **Missing scopes become an exception.** If `POST /api/api-keys` omits `scopes`, the record gets `null` **(verify)**, and the first public request with that key evaluates `item.Scopes.Contains(...)` on `null` at [L81](../server/Program.cs#L81) after the hash matches, a `NullReferenceException` and a 500.
10. **Unsafe lists.** `contentTypes`, `entries`, and `apiKeys` are `List<T>` written by concurrent requests; the `ApiName` uniqueness check ([L35](../server/Program.cs#L35)) is check-then-add, and ids come from `Count + 1`.

## Exercises

Each **Check** runs with `grep` or plain Node; no `dotnet` needed.

1. **Count endpoints.** **Check:** `grep -c "app.Map" server/Program.cs` prints `7`.

2. **Find the key transport.** **Check:** `grep -n "string apiKey" server/Program.cs` prints line 79. Rewrite the handler signature to take `HttpRequest request` and read `request.Headers.Authorization`, stripping a case-insensitive `Bearer ` prefix.

3. **Reproduce Finding 3.**
   ```js
   import test from "node:test";
   import assert from "node:assert/strict";
   function validate(type, fields) {                                        // Program.cs L93-L104
     const errors = [];
     for (const f of type.fields.filter((x) => x.required)) {
       const v = fields[f.name];
       if (v === undefined || v === null || String(v) === "") errors.push(`${f.name} is required.`);
     }
     return errors;
   }
   const article = { fields: [{ name: "title", kind: "Text", required: true }, { name: "slug", kind: "Text", required: true },
     { name: "body", kind: "Markdown", required: true }, { name: "featured", kind: "Boolean", required: false }] };
   test("kinds ignored", () => {
     assert.deepEqual(validate(article, { title: 42, slug: true, body: { html: "<script>" }, featured: "yes" }), []);
   });
   ```
   **Check:** `node --test` reports `# pass 1`. Then add kind checks (`Text` and `Markdown` must be strings, `Boolean` a boolean, `Number` a number, `Date` an ISO date string) and assert the same input yields four errors.

4. **Literal versions.** **Check:** the regular expression `^/api/v(-?\d+)/content/([^/]+)$` (an approximation of the `int` route constraint) matches `v1`, `v2`, `v999`, and `v0`; your replacement `^/api/v1/content/([^/]+)$` matches only `v1`.

5. **Key generation.** **Check:** with `node:crypto`, `` `cms_live_${crypto.randomBytes(16).toString("hex")}` `` has length 41 (128 bits of randomness, half the TS twin's 256). Explain whether 128 bits is enough for an API key and why a prefix column helps support teams.

6. **Persist and sign deliveries.** Goal: replace [L59](../server/Program.cs#L59).
   **Check:** your design stores one delivery per enabled endpoint in a list (an outbox), adds a per-endpoint secret, signs `timestamp + "." + body` with `HMACSHA256`, and has a background service (`BackgroundService`) that sends with retries and records attempts.

7. **A versioned DTO.** **Check:** your `V1Entry` record has `Id`, `Slug` (lifted from the fields), `Fields`, `Version`, and `PublishedAt`, and the public endpoint maps to it instead of returning `ContentEntry`.

## Interview Prompts Grounded In This Code

- Header vs query-string API keys: what leaks where? Use Finding 1.
- What does `{version:int}` promise to clients that the code does not keep (Finding 4)?
- Why is "required only" validation dangerous for a CMS whose consumers are other developers' apps?
- The TS twin stores scopes and ignores them; this twin enforces one scope. Design a scope model for read, write, and webhook management.

## Verification Notes

Refined on 2026-10-06. Line references were read from source. Findings 3 and 4 and Exercises 3 to 5 were checked by porting `Validate`, approximating the route constraint with a regular expression, and generating keys with `node:crypto` (`node --test`, 3 tests passing). The Exercise 1 and 2 greps were run. `dotnet` was not run; **(verify)** items describe expected framework behaviour.
