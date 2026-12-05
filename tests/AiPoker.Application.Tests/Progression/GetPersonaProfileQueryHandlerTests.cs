using AiPoker.Application.Progression.GetPersonaProfile;
using AiPoker.Games.Abstractions.Statistics;
using AiPoker.Games.TexasHoldem.Statistics;

namespace AiPoker.Application.Tests.Progression;

public class GetPersonaProfileQueryHandlerTests
{
    [Test]
    public void ToTexasHoldemDto_GivenTurnCallsAndChases_ReportsChasingAsShareOfTurnCalls()
    {
        var counters = new TexasHoldemCounterSet { SawTurn = 100, CalledOnTurn = 10, ChasedRiver = 5 };

        var dto = GetPersonaProfileQueryHandler.ToTexasHoldemDto(StatisticsPeriodType.AllTime, StatisticsPeriods.AllTimeStart, counters);

        dto.PercentChasingRiver.ShouldBe(50m);
    }
}
