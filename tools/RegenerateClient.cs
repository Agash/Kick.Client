// Downloads the published Kick API contract and regenerates Kick.Client.Generated from it.
// Needs Node.js (npx), which converts the contract to OpenAPI 3.
//
//   dotnet run tools/RegenerateClient.cs
//   dotnet run tools/RegenerateClient.cs -- --offline   generates from the contract already in openapi/

using System.Diagnostics;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

const string Published = "https://api.kick.com/swagger/doc.yaml";
const string Swagger = "openapi/kick-swagger.yaml";
const string OpenApi = "openapi/kick-openapi3.json";
const string Drops = "openapi/kick-drops.json";
const string Output = "src/Kick.Client.Generated/Generated";

if (!File.Exists(Drops))
{
    Console.Error.WriteLine("Run it from the repository's root.");
    return 1;
}

if (!args.Contains("--offline", StringComparer.Ordinal))
{
    using HttpClient http = new();
    await File.WriteAllBytesAsync(Swagger, await http.GetByteArrayAsync(new Uri(Published)));
}

// Kiota reads Swagger 2.0 too, but then asks for application/octet-stream on operations without a response body.
string[] convert = ["npx", "--yes", "swagger2openapi@7.0.8", Swagger, "--outfile", OpenApi];

// On Windows npx is a batch file, which finds its own folder only when the command prompt starts it.
await (
    OperatingSystem.IsWindows()
        ? RunAsync("cmd", ["/c", .. convert])
        : RunAsync(convert[0], convert[1..])
);

JsonObject contract = await ReadAsync(OpenApi);
Contract.Complete(contract, await ReadAsync(Drops));
JsonSerializerOptions indented = new()
{
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    NewLine = "\n",
    WriteIndented = true,
};
await File.WriteAllTextAsync(OpenApi, $"{contract.ToJsonString(indented)}\n");

await RunAsync("dotnet", ["tool", "restore"]);
await RunAsync(
    "dotnet",
    [
        "kiota",
        "generate",
        "--language",
        "csharp",
        "--openapi",
        OpenApi,
        "--class-name",
        "KickApiClient",
        "--namespace-name",
        "Kick.Client.Generated",
        "--output",
        Output,
        "--exclude-backward-compatible",
        "--additional-data",
        "false",
        "--clean-output",
    ]
);
File.Delete($"{Output}/.kiota.log");
return 0;

static async Task<JsonObject> ReadAsync(string path) =>
    JsonNode.Parse(await File.ReadAllTextAsync(path))?.AsObject()
    ?? throw new JsonException($"{path} is null.");

static async Task RunAsync(string program, string[] arguments)
{
    using Process process = Process.Start(new ProcessStartInfo(program, arguments))
        ?? throw new InvalidOperationException($"{program} did not start.");
    await process.WaitForExitAsync();
    if (process.ExitCode != 0)
    {
        throw new InvalidOperationException($"{program} ended with {process.ExitCode}.");
    }
}

/// <summary>Completes Kick's contract so that Kiota generates typed answers for all of the API.</summary>
internal static class Contract
{
    private const string Envelope = "#/components/schemas/httpx.Response";

    public static void Complete(JsonObject contract, JsonObject drops)
    {
        JsonObject paths = ObjectAt(contract, "paths");
        JsonObject schemas = ObjectAt(ObjectAt(contract, "components"), "schemas");

        // KickOAuthClient has the OAuth endpoints, which are on another server.
        foreach (string path in paths.Select(static path => path.Key).ToArray())
        {
            if (path.StartsWith("/oauth/", StringComparison.Ordinal))
            {
                _ = paths.Remove(path);
            }
        }

        AddDrops(paths, schemas, drops);
        if (MergeEnvelopes(paths, schemas) == 0)
        {
            throw new InvalidOperationException(
                "No response envelope found: the contract changed, check whether this step is still needed."
            );
        }

        RemoveUntypedAnswers(schemas);
        WidenIds(contract);
    }

    // The Drops API is documented at https://docs.kick.com but missing from the contract.
    private static void AddDrops(JsonObject paths, JsonObject schemas, JsonObject drops)
    {
        foreach ((string path, JsonNode? operations) in ObjectAt(drops, "paths"))
        {
            if (!paths.TryAdd(path, operations?.DeepClone()))
            {
                throw new InvalidOperationException(
                    $"The contract declares {path} now: remove it from openapi/kick-drops.json."
                );
            }
        }

        foreach ((string name, JsonNode? schema) in ObjectAt(drops, "schemas"))
        {
            schemas[name] = schema?.DeepClone();
        }
    }

    // Kick describes a response as allOf [the general envelope, the typed "data"]. The envelope declares an untyped
    // "data" itself, and Kiota keeps that one. Merged into one object, the typed "data" wins.
    private static int MergeEnvelopes(JsonNode? node, JsonObject schemas)
    {
        int merged = 0;
        if (
            node is JsonObject schema
            && schema["allOf"] is JsonArray parts
            && parts.Any(static part => (string?)part?["$ref"] == Envelope)
        )
        {
            JsonObject properties = [];
            foreach (JsonNode? part in parts)
            {
                JsonNode? resolved = (string?)part?["$ref"] is { } reference
                    ? schemas[reference.Split('/')[^1]]
                    : part;
                foreach ((string name, JsonNode? property) in ObjectAt(resolved, "properties"))
                {
                    properties[name] = property?.DeepClone();
                }
            }

            _ = schema.Remove("allOf");
            schema["type"] = "object";
            schema["properties"] = properties;
            merged++;
        }

        return merged + Children(node).Sum(child => MergeEnvelopes(child, schemas));
    }

    // Error answers declare "data" and "pagination" without a type and never fill them.
    private static void RemoveUntypedAnswers(JsonObject schemas)
    {
        foreach ((_, JsonNode? schema) in schemas)
        {
            if (schema?["properties"] is not JsonObject properties)
            {
                continue;
            }

            foreach (string name in (string[])["data", "pagination"])
            {
                if (properties[name] is JsonObject { Count: 0 })
                {
                    _ = properties.Remove(name);
                }
            }
        }
    }

    // The query parameters declare ids as int64, the bodies give the same ids no format or uint64.
    private static void WidenIds(JsonNode? node)
    {
        if ((node as JsonObject)?["properties"] is JsonObject properties)
        {
            foreach ((string name, JsonNode? property) in properties)
            {
                if (
                    property is JsonObject schema
                    && (name == "id" || name.EndsWith("_id", StringComparison.Ordinal))
                    && schema["type"] is JsonValue type
                    && type.TryGetValue(out string? text)
                    && text == "integer"
                )
                {
                    schema["format"] = "int64";
                }
            }
        }

        foreach (JsonNode? child in Children(node))
        {
            WidenIds(child);
        }
    }

    private static IEnumerable<JsonNode?> Children(JsonNode? node) =>
        node switch
        {
            JsonObject parent => parent.Select(static child => child.Value),
            JsonArray items => items,
            _ => [],
        };

    private static JsonObject ObjectAt(JsonNode? node, string name) =>
        node?[name]?.AsObject()
        ?? throw new InvalidOperationException($"The contract has no '{name}' where it had one.");
}
