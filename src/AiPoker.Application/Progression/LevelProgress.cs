namespace AiPoker.Application.Progression;

public sealed record LevelProgress(int Level, decimal XpIntoLevel, int XpForNextLevel)
{
    public decimal PercentToNextLevel => XpForNextLevel == 0 ? 0 : Math.Round(XpIntoLevel * 100 / XpForNextLevel, 1);
}
