using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy.AllowAnyHeader().AllowAnyMethod().AllowAnyOrigin()));
var app = builder.Build();
app.UseCors();

var contentTypes = new List<ContentType>
{
    new("ct-article", "article", new[]
    {
        new FieldDefinition("title", FieldKind.Text, true),
        new FieldDefinition("slug", FieldKind.Text, true),
        new FieldDefinition("body", FieldKind.Markdown, true),
        new FieldDefinition("featured", FieldKind.Boolean, false)
    })
};
var entries = new List<ContentEntry>
{
    new("ent-1", "ct-article", 1, EntryStatus.Published, new Dictionary<string, object?> { ["title"] = "API-first content", ["slug"] = "api-first-content", ["body"] = "Build for developers.", ["featured"] = true }, DateTimeOffset.UtcNow.AddDays(-1))
};
var apiKeys = new List<ApiKey>
{
    new("key-1", "Docs site", Hash("cms_live_demo"), new[] { "content:read" })
};
var webhooks = new List<WebhookEndpoint> { new("wh-1", "https://example.test/webhooks/cms", true) };
var rateLimit = new ConcurrentDictionary<string, Queue<DateTimeOffset>>();

app.MapGet("/api/content-types", () => Results.Ok(contentTypes));

app.MapPost("/api/content-types", (CreateContentTypeRequest request) =>
{
    if (contentTypes.Any(item => item.ApiName == request.ApiName)) return Results.Conflict("API name already exists.");
    var type = new ContentType($"ct-{contentTypes.Count + 1}", request.ApiName, request.Fields);
    contentTypes.Add(type);
    return Results.Created($"/api/content-types/{type.Id}", type);
});

app.MapPost("/api/entries", (CreateEntryRequest request) =>
{
    var type = contentTypes.FirstOrDefault(item => item.Id == request.ContentTypeId);
    if (type is null) return Results.NotFound();
    var errors = Validate(type, request.Fields);
    if (errors.Count > 0) return Results.BadRequest(errors);

    var entry = new ContentEntry($"ent-{entries.Count + 1}", request.ContentTypeId, 1, EntryStatus.Draft, request.Fields, DateTimeOffset.UtcNow);
    entries.Add(entry);
    return Results.Created($"/api/entries/{entry.Id}", entry);
});

app.MapPost("/api/entries/{entryId}/publish", (string entryId) =>
{
    var entry = entries.FirstOrDefault(item => item.Id == entryId);
    if (entry is null) return Results.NotFound();
    entry.Status = EntryStatus.Published;
    entry.Version += 1;
    var deliveries = webhooks.Where(item => item.Enabled).Select(endpoint => new WebhookDelivery($"del-{Guid.NewGuid():N}", endpoint.Url, entry.Id, 0, DateTimeOffset.UtcNow));
    return Results.Ok(new { entry, deliveries });
});

app.MapPost("/api/entries/{entryId}/unpublish", (string entryId) =>
{
    var entry = entries.FirstOrDefault(item => item.Id == entryId);
    if (entry is null) return Results.NotFound();
    entry.Status = EntryStatus.Draft;
    return Results.Ok(entry);
});

app.MapPost("/api/api-keys", (CreateApiKeyRequest request) =>
{
    var plaintext = $"cms_live_{Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant()}";
    var key = new ApiKey($"key-{apiKeys.Count + 1}", request.Name, Hash(plaintext), request.Scopes);
    apiKeys.Add(key);
    return Results.Created($"/api/api-keys/{key.Id}", new { key.Id, key.Name, plaintext });
});

app.MapGet("/api/v{version:int}/content/{apiName}", (int version, string apiName, string apiKey) =>
{
    var key = apiKeys.FirstOrDefault(item => item.KeyHash == Hash(apiKey) && item.Scopes.Contains("content:read"));
    if (key is null) return Results.Unauthorized();
    if (!Allow(key.Id, 60, TimeSpan.FromMinutes(1))) return Results.StatusCode(429);

    var type = contentTypes.FirstOrDefault(item => item.ApiName == apiName);
    if (type is null) return Results.NotFound();
    var published = entries.Where(entry => entry.ContentTypeId == type.Id && entry.Status == EntryStatus.Published);
    return Results.Ok(new { version, apiName, items = published });
});

app.Run();

static List<string> Validate(ContentType type, Dictionary<string, object?> fields)
{
    var errors = new List<string>();
    foreach (var field in type.Fields.Where(field => field.Required))
    {
        if (!fields.TryGetValue(field.Name, out var value) || value is null || value.ToString() == "")
        {
            errors.Add($"{field.Name} is required.");
        }
    }
    return errors;
}

bool Allow(string key, int max, TimeSpan window)
{
    var queue = rateLimit.GetOrAdd(key, _ => new Queue<DateTimeOffset>());
    var now = DateTimeOffset.UtcNow;
    lock (queue)
    {
        while (queue.Count > 0 && now - queue.Peek() > window) queue.Dequeue();
        if (queue.Count >= max) return false;
        queue.Enqueue(now);
        return true;
    }
}

static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

record ContentType(string Id, string ApiName, FieldDefinition[] Fields);
record FieldDefinition(string Name, FieldKind Kind, bool Required);
class ContentEntry(string id, string contentTypeId, int version, EntryStatus status, Dictionary<string, object?> fields, DateTimeOffset updatedAt)
{
    public string Id { get; } = id;
    public string ContentTypeId { get; } = contentTypeId;
    public int Version { get; set; } = version;
    public EntryStatus Status { get; set; } = status;
    public Dictionary<string, object?> Fields { get; } = fields;
    public DateTimeOffset UpdatedAt { get; } = updatedAt;
}
record ApiKey(string Id, string Name, string KeyHash, string[] Scopes);
record WebhookEndpoint(string Id, string Url, bool Enabled);
record WebhookDelivery(string Id, string Url, string EntryId, int Attempt, DateTimeOffset NextAttemptAt);
record CreateContentTypeRequest(string ApiName, FieldDefinition[] Fields);
record CreateEntryRequest(string ContentTypeId, Dictionary<string, object?> Fields);
record CreateApiKeyRequest(string Name, string[] Scopes);
enum FieldKind { Text, Number, Boolean, Markdown, Date }
enum EntryStatus { Draft, Published }
