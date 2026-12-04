using System.Security.Cryptography;

namespace AiPoker.Games.Cards;

/// <summary>Fisher-Yates shuffle driven by a cryptographically secure random number generator.</summary>
public sealed class CryptographicShuffler : IShuffler
{
    public IReadOnlyList<Card> Shuffle(IReadOnlyList<Card> cards)
    {
        var shuffled = cards.ToArray();
        for (var index = shuffled.Length - 1; index > 0; index--)
        {
            var swapIndex = RandomNumberGenerator.GetInt32(index + 1);
            (shuffled[index], shuffled[swapIndex]) = (shuffled[swapIndex], shuffled[index]);
        }

        return shuffled;
    }
}
