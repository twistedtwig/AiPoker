namespace AiPoker.Games.TexasHoldem;

public sealed record PotContribution(int SeatNumber, long Amount, bool HasFolded);
