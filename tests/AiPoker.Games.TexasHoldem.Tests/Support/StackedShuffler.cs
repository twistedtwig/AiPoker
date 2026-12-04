using AiPoker.Games.Cards;

namespace AiPoker.Games.TexasHoldem.Tests.Support;

/// <summary>
/// Returns a deck whose first cards are exactly the ones given (in draw order); the rest follow in standard order.
/// </summary>
public sealed class StackedShuffler : IShuffler
{
    private readonly IReadOnlyList<Card> _topCards;

    public StackedShuffler(IReadOnlyList<Card> topCards)
    {
        _topCards = topCards;
    }

    public IReadOnlyList<Card> Shuffle(IReadOnlyList<Card> cards)
    {
        return [.. _topCards, .. cards.Where(card => !_topCards.Contains(card))];
    }

    /// <summary>
    /// Builds the draw order for a Hold'em hand: hole cards dealt one at a time clockwise from the first seat in
    /// <paramref name="dealingOrder"/>, then burn + flop, burn + turn, burn + river. Burn cards are unused low cards.
    /// </summary>
    public static StackedShuffler ForHand(IReadOnlyList<int> dealingOrder, IReadOnlyDictionary<int, string> holeCardsBySeat, string board = "")
    {
        var holeCards = holeCardsBySeat.ToDictionary(pair => pair.Key, pair => Card.ParseMany(pair.Value));
        var boardCards = board.Length == 0 ? [] : Card.ParseMany(board);
        var used = holeCards.Values.SelectMany(cards => cards).Concat(boardCards).ToHashSet();
        var spare = new Queue<Card>(Deck.CreateStandard().Where(card => !used.Contains(card)));

        var draws = new List<Card>();
        for (var round = 0; round < 2; round++)
        {
            foreach (var seatNumber in dealingOrder)
            {
                draws.Add(holeCards.TryGetValue(seatNumber, out var cards) ? cards[round] : spare.Dequeue());
            }
        }

        var boardQueue = new Queue<Card>(boardCards);
        foreach (var streetCardCount in new[] { 3, 1, 1 })
        {
            draws.Add(spare.Dequeue());
            for (var index = 0; index < streetCardCount; index++)
            {
                draws.Add(boardQueue.Count > 0 ? boardQueue.Dequeue() : spare.Dequeue());
            }
        }

        return new StackedShuffler(draws);
    }
}
