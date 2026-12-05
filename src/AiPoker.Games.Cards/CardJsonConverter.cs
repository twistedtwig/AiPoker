using System.Text.Json;
using System.Text.Json.Serialization;

namespace AiPoker.Games.Cards;

public sealed class CardJsonConverter : JsonConverter<Card>
{
    public override Card Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var text = reader.GetString();
        if (!Card.TryParse(text, out var card))
        {
            throw new JsonException($"'{text}' is not a valid card.");
        }

        return card;
    }

    public override void Write(Utf8JsonWriter writer, Card value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}
