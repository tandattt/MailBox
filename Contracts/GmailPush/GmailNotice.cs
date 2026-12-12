using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mailbox.Contracts.GmailPush;

public sealed class GmailNotice
{
    public string? EmailAddress { get; set; }

    [JsonConverter(typeof(NumberOrStringConverter))]
    public string? HistoryId { get; set; }
}

public sealed class NumberOrStringConverter : JsonConverter<string>
{
    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
        {
            using var doc = JsonDocument.ParseValue(ref reader);
            return doc.RootElement.GetRawText();
        }
        if (reader.TokenType == JsonTokenType.String)
        {
            return reader.GetString();
        }
        if (reader.TokenType == JsonTokenType.Null)
        {
            return null;
        }
        throw new JsonException($"Unexpected token {reader.TokenType} when parsing string or number.");
    }

    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value);
    }
}
