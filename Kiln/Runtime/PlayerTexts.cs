using Kiln;

namespace EmberTasks.Kiln.Runtime;

/// <summary>Reads Ember Tasks' own texts in the language of the player who will see them.</summary>
/// <remarks>
/// A dedicated server has no language of its own, so it uses the one each player's game reported. English is used when
/// that is unknown. Task titles are written by players and never pass through here.
/// </remarks>
internal sealed class PlayerTexts
{
    private const string FallbackLanguage = "en-us";
    private readonly Func<string, string, object?[], string> textIn;

    /// <summary>Initializes the reader.</summary>
    /// <param name="textIn">Returns a text for a language, a key, and the values of its placeholders.</param>
    public PlayerTexts(Func<string, string, object?[], string> textIn)
    {
        this.textIn = textIn ?? throw new ArgumentNullException(nameof(textIn));
    }

    /// <summary>Returns the texts for one connected player.</summary>
    public PlayerText For(EntityId player) =>
        In((Players.Available ? Players.LanguageOf(player) : null) ?? FallbackLanguage);

    /// <summary>Returns the texts in one language, such as <c>de-de</c>.</summary>
    public PlayerText In(string language) => (key, values) => textIn(language, key, values);
}

/// <summary>Returns the text of a key in one player's language.</summary>
internal delegate string PlayerText(string key, params object?[] values);
