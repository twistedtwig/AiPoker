namespace AiPoker.Games.Cards;

public static class Deck
{
    public static IReadOnlyList<Card> CreateStandard()
    {
        var cards = new List<Card>(52);
        foreach (var suit in Enum.GetValues<Suit>())
        {
            foreach (var rank in Enum.GetValues<Rank>())
            {
                cards.Add(new Card(rank, suit));
            }
        }

        return cards;
    }

    public static IReadOnlyList<Card> CreateShuffled(IShuffler shuffler)
    {
        return shuffler.Shuffle(CreateStandard());
    }
}
