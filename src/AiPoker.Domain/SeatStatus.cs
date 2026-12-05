namespace AiPoker.Domain;

public enum SeatStatus
{
    Empty = 0,

    /// <summary>Someone is sitting here but has not yet chosen to be dealt in.</summary>
    Seated = 1,

    /// <summary>Dealt into hands as they start.</summary>
    Playing = 2,

    /// <summary>Chose to skip the following hands but keeps the seat.</summary>
    SittingOut = 3,
}
