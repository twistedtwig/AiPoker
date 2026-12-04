using System.Text.Json;
using System.Text.Json.Serialization;

namespace AiPoker.Games.Cards;

[JsonConverter(typeof(CardJsonConverter))]
public readonly record struct Card(Rank Rank, Suit Suit)
{
    private const string RankSymbols = "23456789TJQKA";
    private const string SuitSymbols = "cdhs";

    public override string ToString()
    {
        return $"{RankSymbols[(int)Rank - 2]}{SuitSymbols[(int)Suit]}";
    }

    public static Card Parse(string text)
    {
        if (!TryParse(text, out var card))
        {
            throw new FormatException($"'{text}' is not a valid card, expected e.g. 'As', 'Td', '7c'.");
        }

        return card;
    }

    public static bool TryParse(string? text, out Card card)
    {
        card = default;
        if (text is null || text.Length != 2)
        {
            return false;
        }

        var rankIndex = RankSymbols.IndexOf(char.ToUpperInvariant(text[0]));
        var suitIndex = SuitSymbols.IndexOf(char.ToLowerInvariant(text[1]));
        if (rankIndex < 0 || suitIndex < 0)
        {
            return false;
        }

        card = new Card((Rank)(rankIndex + 2), (Suit)suitIndex);
        return true;
    }

    /// <summary>Parses space-separated or concatenated cards, e.g. "As Kd" or "AsKd".</summary>
    public static IReadOnlyList<Card> ParseMany(string text)
    {
        var compact = text.Replace(" ", string.Empty, StringComparison.Ordinal).Replace(",", string.Empty, StringComparison.Ordinal);
        if (compact.Length % 2 != 0)
        {
            throw new FormatException($"'{text}' does not contain whole cards.");
        }

        var cards = new List<Card>(compact.Length / 2);
        for (var index = 0; index < compact.Length; index += 2)
        {
            cards.Add(Parse(compact.Substring(index, 2)));
        }

        return cards;
    }

    public static string FormatMany(IEnumerable<Card> cards)
    {
        return string.Join(' ', cards.Select(card => card.ToString()));
    }
}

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
