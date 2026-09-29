const fields = [
  { name: "title", kind: "Text", required: true },
  { name: "slug", kind: "Text", required: true },
  { name: "body", kind: "Markdown", required: true },
  { name: "featured", kind: "Boolean", required: false }
];

export default function App() {
  return (
    <main>
      <header>
        <h1>Headless CMS</h1>
        <p>Dynamic content schemas, versioned public API, API keys, rate limits, and webhooks.</p>
      </header>

      <section className="layout">
        <article>
          <h2>Content type: article</h2>
          {fields.map((field) => (
            <div key={field.name}>
              <strong>{field.name}</strong>
              <span>{field.kind}{field.required ? " required" : ""}</span>
            </div>
          ))}
        </article>

        <article>
          <h2>Published entry</h2>
          <p>API-first content</p>
          <code>GET /api/v1/content/article</code>
          <button>Publish update</button>
        </article>

        <article>
          <h2>Developer access</h2>
          <p>API key stored hashed. Public API rate limit: 60 req/min.</p>
          <p>Webhook delivery retries with exponential backoff.</p>
        </article>
      </section>
    </main>
  );
}
