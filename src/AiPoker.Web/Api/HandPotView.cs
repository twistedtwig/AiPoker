namespace AiPoker.Web.Api;

public sealed record HandPotView(long Amount, IReadOnlyList<int>? EligibleSeatNumbers);
