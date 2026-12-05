namespace AiPoker.Games.Abstractions;

/// <param name="StillInAtEnd">True when the player had not folded when the hand finished.</param>
public sealed record GameHandSeatSummary(int SeatNumber, Guid PersonaId, long StartingStack, long FinalStack, long AmountWon, bool StillInAtEnd)
{
    public long NetCredits => FinalStack - StartingStack;

    public bool IsWinner => AmountWon > 0;
}
