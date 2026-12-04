namespace AiPoker.Games.TexasHoldem.Tests;

public class TexasHoldemSettingsTests
{
    [Test]
    public void Validate_GivenDefaults_ReturnsNoErrors()
    {
        TexasHoldemSettings.DefaultFixedLimit.Validate().ShouldBeEmpty();
        TexasHoldemSettings.DefaultNoLimit.Validate().ShouldBeEmpty();
    }

    [TestCase(0, 2, 2, 4, 8, 200, 30, "greater than zero")]
    [TestCase(3, 2, 2, 4, 8, 200, 30, "small blind cannot be bigger")]
    [TestCase(1, 2, 1, 4, 8, 200, 30, "small bet must be at least")]
    [TestCase(1, 2, 4, 2, 8, 200, 30, "big bet must be at least")]
    [TestCase(1, 2, 2, 4, 1, 200, 30, "minimum buy-in")]
    [TestCase(1, 2, 2, 4, 50, 20, 30, "maximum buy-in")]
    [TestCase(1, 2, 2, 4, 8, 200, 2, "at least 5 seconds")]
    public void Validate_GivenInvalidFixedLimitSettings_ReturnsError(
        long smallBlind,
        long bigBlind,
        long smallBet,
        long bigBet,
        long minimumBuyIn,
        long maximumBuyIn,
        int actionTimeoutSeconds,
        string expectedError)
    {
        var settings = TexasHoldemSettings.DefaultFixedLimit with
        {
            SmallBlind = smallBlind,
            BigBlind = bigBlind,
            SmallBet = smallBet,
            BigBet = bigBet,
            MinimumBuyIn = minimumBuyIn,
            MaximumBuyIn = maximumBuyIn,
            ActionTimeoutSeconds = actionTimeoutSeconds,
        };

        settings.Validate().ShouldContain(error => error.Contains(expectedError));
    }
}
