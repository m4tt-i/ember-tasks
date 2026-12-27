namespace EmberTasks.Core.Crafting;

/// <summary>Compares what an ingredient needs for all crafts with what the player carries.</summary>
/// <param name="Available">The units the player carries, or null when that is unknown.</param>
/// <param name="Needed">The units needed for all crafts.</param>
internal readonly record struct MaterialNeed(int? Available, int Needed)
{
    /// <summary>Gets whether the player carries enough.</summary>
    public bool IsEnough => Available >= Needed;

    /// <summary>Gets the comparison as shown to the player, for example "13 / 8".</summary>
    public string Text => $"{Available?.ToString() ?? "?"} / {Needed}";

    /// <summary>Compares one ingredient with the player's stock, which may be unknown.</summary>
    public static MaterialNeed Create(RecipeMaterial material, int crafts, IReadOnlyDictionary<uint, int>? stock) => new(
        stock is null || !material.IsCountable
            ? null
            : material.CountAvailable(itemId => stock.TryGetValue(itemId, out var count) ? count : 0),
        material.AmountPerCraft * crafts);
}
