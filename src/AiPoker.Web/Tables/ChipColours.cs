namespace AiPoker.Web.Tables;

public static class ChipColours
{
    /// <summary>CSS class for the chip drawn next to an amount, following common casino chip colours.</summary>
    public static string GetCssClass(long amount)
    {
        return amount switch
        {
            >= 500 => "chip-purple",
            >= 100 => "chip-black",
            >= 25 => "chip-green",
            >= 5 => "chip-red",
            _ => "chip-white",
        };
    }
}
