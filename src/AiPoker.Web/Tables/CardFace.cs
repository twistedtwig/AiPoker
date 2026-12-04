namespace AiPoker.Web.Tables;

/// <summary>How a card string such as "As" or "Td" is drawn: rank text, suit symbol and colour.</summary>
public sealed record CardFace(string Code, string Rank, string SuitSymbol, string SuitName, bool IsRed)
{
    public string Description => $"{RankName(Rank)} of {SuitName}";

    public static bool TryParse(string? code, out CardFace face)
    {
        face = null!;
        if (code is null || code.Trim().Length != 2)
        {
            return false;
        }

        var trimmed = code.Trim();
        var rank = char.ToUpperInvariant(trimmed[0]) switch
        {
            'T' => "10",
            var rankSymbol when "23456789JQKA".Contains(rankSymbol) => rankSymbol.ToString(),
            _ => null,
        };
        (string Symbol, string Name, bool IsRed)? suit = char.ToLowerInvariant(trimmed[1]) switch
        {
            'c' => ("♣", "clubs", false),
            'd' => ("♦", "diamonds", true),
            'h' => ("♥", "hearts", true),
            's' => ("♠", "spades", false),
            _ => null,
        };
        if (rank is null || suit is null)
        {
            return false;
        }

        face = new CardFace(trimmed, rank, suit.Value.Symbol, suit.Value.Name, suit.Value.IsRed);
        return true;
    }

    private static string RankName(string rank)
    {
        return rank switch
        {
            "A" => "Ace",
            "K" => "King",
            "Q" => "Queen",
            "J" => "Jack",
            _ => rank,
        };
    }
}
