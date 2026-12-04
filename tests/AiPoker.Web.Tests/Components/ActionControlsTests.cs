using AiPoker.Games.Abstractions;
using AiPoker.Web.Components.Poker;
using AiPoker.Web.Tables;
using AiPoker.Web.Tests.Support;

namespace AiPoker.Web.Tests.Components;

public class ActionControlsTests : ComponentTestBase
{
    [Test]
    public void Render_GivenFixedLimitOptions_ShowsOnlyAllowedActionsWithAmounts()
    {
        var options = TestTables.Options(1,
            new AvailableAction(PlayerActionType.Fold, 0, 0),
            new AvailableAction(PlayerActionType.Call, 1, 1),
            new AvailableAction(PlayerActionType.Raise, 4, 4));

        var component = Render<ActionControls>(parameters => parameters.Add(controls => controls.Options, options));

        component.FindAll(".action-button").Select(button => button.TextContent.Trim()).ShouldBe(["Fold", "Call 1", "Raise to 4"]);
        component.FindAll(".amount-input").ShouldBeEmpty();
    }

    [Test]
    public void Render_GivenCheckOrBet_DoesNotOfferFoldOrCall()
    {
        var options = TestTables.Options(1, new AvailableAction(PlayerActionType.Check, 0, 0), new AvailableAction(PlayerActionType.Bet, 2, 2));

        var component = Render<ActionControls>(parameters => parameters.Add(controls => controls.Options, options));

        component.FindAll(".action-button").Select(button => button.GetAttribute("data-action")).ShouldBe(["Check", "Bet"]);
    }

    [Test]
    public void Click_GivenCallButton_RaisesCallWithCallAmount()
    {
        PlayerActionChoice? choice = null;
        var options = TestTables.Options(1, new AvailableAction(PlayerActionType.Fold, 0, 0), new AvailableAction(PlayerActionType.Call, 3, 3));

        var component = Render<ActionControls>(parameters => parameters
            .Add(controls => controls.Options, options)
            .Add(controls => controls.OnAction, (PlayerActionChoice chosen) => choice = chosen));
        component.Find("[data-action='Call']").Click();

        choice.ShouldBe(new PlayerActionChoice(PlayerActionType.Call, 3));
    }

    [Test]
    public void Click_GivenNoLimitRaiseWithChosenAmount_RaisesRaiseToClampedAmount()
    {
        PlayerActionChoice? choice = null;
        var options = TestTables.Options(1, new AvailableAction(PlayerActionType.Fold, 0, 0), new AvailableAction(PlayerActionType.Raise, 4, 100));

        var component = Render<ActionControls>(parameters => parameters
            .Add(controls => controls.Options, options)
            .Add(controls => controls.OnAction, (PlayerActionChoice chosen) => choice = chosen));
        component.Find("input.amount-input").Change("40");
        component.Find("button[data-action='Raise']").TextContent.Trim().ShouldBe("Raise to 40");
        component.Find("button[data-action='Raise']").Click();

        choice.ShouldBe(new PlayerActionChoice(PlayerActionType.Raise, 40));
    }

    [Test]
    public void Click_GivenAmountAboveMaximum_ClampsToMaximum()
    {
        PlayerActionChoice? choice = null;
        var options = TestTables.Options(1, new AvailableAction(PlayerActionType.Bet, 2, 50));

        var component = Render<ActionControls>(parameters => parameters
            .Add(controls => controls.Options, options)
            .Add(controls => controls.OnAction, (PlayerActionChoice chosen) => choice = chosen));
        component.Find("input.amount-input").Change("500");
        component.Find("button[data-action='Bet']").Click();

        choice.ShouldBe(new PlayerActionChoice(PlayerActionType.Bet, 50));
    }
}
