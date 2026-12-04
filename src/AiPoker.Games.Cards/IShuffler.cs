namespace AiPoker.Games.Cards;

public interface IShuffler
{
    IReadOnlyList<Card> Shuffle(IReadOnlyList<Card> cards);
}
