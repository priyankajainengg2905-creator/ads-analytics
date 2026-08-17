namespace Ads.Analytics.Api.Domain;

public enum InteractionType
{
    Impression,
    Click,
    ClickToBasket
}

public static class InteractionTypes
{
    private static readonly Dictionary<string, InteractionType> Aliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["impression"] = InteractionType.Impression,
        ["impressions"] = InteractionType.Impression,
        ["view"] = InteractionType.Impression,
        ["click"] = InteractionType.Click,
        ["clicks"] = InteractionType.Click,
        ["click_to_basket"] = InteractionType.ClickToBasket,
        ["clicktobasket"] = InteractionType.ClickToBasket,
        ["add_to_cart"] = InteractionType.ClickToBasket
    };

    public static IEnumerable<string> SupportedValues => Aliases.Keys;

    public static bool TryParse(string? value, out InteractionType type)
    {
        type = default;
        return !string.IsNullOrWhiteSpace(value) && Aliases.TryGetValue(value.Trim(), out type);
    }

    public static string ToWireValue(InteractionType type) => type switch
    {
        InteractionType.Impression => "impression",
        InteractionType.Click => "click",
        InteractionType.ClickToBasket => "click_to_basket",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unsupported interaction type.")
    };
}
