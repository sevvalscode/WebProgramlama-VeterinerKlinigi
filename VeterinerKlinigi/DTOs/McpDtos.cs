using System.Text.Json;
using System.Text.Json.Serialization;

namespace VeterinerKlinigi.DTOs
{
    // 1. İstemciden (LLM) gelen standart JSON-RPC 2.0 istek zarfı
    public class McpJsonRpcRequest
    {
        [JsonPropertyName("jsonrpc")]
        public string Jsonrpc { get; set; } = "2.0";

        // JSON-RPC'de id sayı, metin veya null (bildirim) olabilir; JsonElement türünü korur
        [JsonPropertyName("id")]
        public JsonElement? Id { get; set; }

        // Çağrılan protokol metodu: "initialize", "tools/list", "tools/call"
        [JsonPropertyName("method")]
        public string Method { get; set; } = string.Empty;

        [JsonPropertyName("params")]
        public JsonElement? Params { get; set; }
    }

    // 2. Sunucudan dönen standart JSON-RPC 2.0 yanıt zarfı
    public class McpJsonRpcResponse
    {
        [JsonPropertyName("jsonrpc")]
        public string Jsonrpc { get; set; } = "2.0";

        [JsonPropertyName("id")]
        public JsonElement? Id { get; set; }

        [JsonPropertyName("result")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public object? Result { get; set; }

        [JsonPropertyName("error")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public McpJsonRpcError? Error { get; set; }
    }

    public class McpJsonRpcError
    {
        [JsonPropertyName("code")]
        public int Code { get; set; }

        [JsonPropertyName("message")]
        public string Message { get; set; } = string.Empty;
    }

    // 3. tools/list yanıtında LLM'e tanıtılan her bir aracın şeması
    public class McpToolDefinition
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        [JsonPropertyName("inputSchema")]
        public object InputSchema { get; set; } = new();
    }

    // 4. tools/call yanıtı için MCP içerik formatı
    public class McpToolCallResult
    {
        [JsonPropertyName("content")]
        public List<McpContentItem> Content { get; set; } = new();

        [JsonPropertyName("isError")]
        public bool IsError { get; set; }
    }

    public class McpContentItem
    {
        [JsonPropertyName("type")]
        public string Type { get; set; } = "text";

        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;
    }
}
