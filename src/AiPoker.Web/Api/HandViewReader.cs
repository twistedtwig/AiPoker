using System.Text.Json;

namespace AiPoker.Web.Api;

public static class HandViewReader
{
    /// <summary>Reads the untyped <c>TableDetailDto.Hand</c>, which arrives as a JSON element, or null between hands.</summary>
    public static HandView? Read(object? hand)
    {
        return hand switch
        {
            HandView handView => handView,
            JsonElement { ValueKind: JsonValueKind.Object } element => element.Deserialize<HandView>(ApiJson.Options),
            _ => null,
        };
    }
}
