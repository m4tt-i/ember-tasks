namespace EmberTasks.Core.Crafting;

/// <summary>Describes how far the stock of an ingredient goes.</summary>
internal enum MaterialSupply
{
    /// <summary>It is not enough for the recipe, or the stock is unknown.</summary>
    Missing,

    /// <summary>It is enough for the recipe, but not for all noted recipes together.</summary>
    EnoughForOne,

    /// <summary>It is enough for every noted recipe.</summary>
    EnoughForAll
}

/// <summary>Compares what an ingredient needs for all crafts with what is available.</summary>
/// <param name="Available">The units the player can use, or null when that is unknown.</param>
/// <param name="Needed">The units needed for all crafts of the recipe.</param>
/// <param name="NeededByAll">The units that all noted recipes need together, or 0 when only this recipe counts.</param>
internal readonly record struct MaterialNeed(int? Available, int Needed, int NeededByAll = 0)
{
    /// <summary>Gets whether enough is available for the recipe.</summary>
    public bool IsEnough => Available >= Needed;

    /// <summary>Gets whether other noted recipes need the ingredient too.</summary>
    public bool IsNeededElsewhere => NeededByAll > Needed;

    /// <summary>Gets how far the available units go.</summary>
    public MaterialSupply Supply => !IsEnough ? MaterialSupply.Missing
        : Available < NeededByAll ? MaterialSupply.EnoughForOne
        : MaterialSupply.EnoughForAll;

    /// <summary>Gets how many units are missing for all noted recipes together.</summary>
    public int MissingForAll => Math.Max(0, Math.Max(Needed, NeededByAll) - (Available ?? 0));

    /// <summary>Gets the comparison as shown to the player, for example "13 / 8", or "13 / 8 (20)" if other recipes need it too.</summary>
    public string Text => $"{Available?.ToString() ?? "?"} / {Needed}{(IsNeededElsewhere ? $" ({NeededByAll})" : string.Empty)}";

    /// <summary>Compares one ingredient with the player's stock, which may be unknown.</summary>
    public static MaterialNeed Create(RecipeMaterial material, int crafts, IReadOnlyDictionary<uint, int>? stock) => new(
        stock is null || !material.IsCountable
            ? null
            : material.CountAvailable(itemId => stock.TryGetValue(itemId, out var count) ? count : 0),
        material.AmountPerCraft * crafts);
}
