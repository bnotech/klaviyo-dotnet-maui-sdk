using System.Text.Json;
using System.Text.Json.Serialization;

namespace Klaviyo.Maui;

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    Converters = [typeof(AnalyticsValueConverter)])]
[JsonSerializable(typeof(KlaviyoProfile))]
[JsonSerializable(typeof(KlaviyoEvent))]
[JsonSerializable(typeof(KlaviyoSubscription))]
internal partial class AnalyticsJson : JsonSerializerContext;

internal sealed class AnalyticsValueConverter : JsonConverter<object>
{
    public override object Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        throw new NotSupportedException();

    public override void Write(Utf8JsonWriter writer, object value, JsonSerializerOptions options) =>
        WriteValue(writer, value, 0);

    private static void WriteValue(Utf8JsonWriter writer, object? value, int depth)
    {
        if (depth > 32)
            throw new ArgumentException("Klaviyo property values cannot be more than 32 levels deep.");

        switch (value)
        {
            case null: writer.WriteNullValue(); break;
            case string text: writer.WriteStringValue(text); break;
            case bool flag: writer.WriteBooleanValue(flag); break;
            case byte number: writer.WriteNumberValue(number); break;
            case sbyte number: writer.WriteNumberValue(number); break;
            case short number: writer.WriteNumberValue(number); break;
            case ushort number: writer.WriteNumberValue(number); break;
            case int number: writer.WriteNumberValue(number); break;
            case uint number: writer.WriteNumberValue(number); break;
            case long number: writer.WriteNumberValue(number); break;
            case ulong number when number <= long.MaxValue: writer.WriteNumberValue((long)number); break;
            case float number when float.IsFinite(number): writer.WriteNumberValue(number); break;
            case double number when double.IsFinite(number): writer.WriteNumberValue(number); break;
            case IReadOnlyDictionary<string, object?> map:
                writer.WriteStartObject();
                foreach (var (key, item) in map)
                {
                    writer.WritePropertyName(key);
                    WriteValue(writer, item, depth + 1);
                }
                writer.WriteEndObject();
                break;
            case System.Collections.IList array:
                writer.WriteStartArray();
                foreach (var item in array)
                    WriteValue(writer, item, depth + 1);
                writer.WriteEndArray();
                break;
            default:
                throw new ArgumentException("Use strings, booleans, finite numbers, arrays/lists or string-keyed object dictionaries for Klaviyo properties.");
        }
    }
}
