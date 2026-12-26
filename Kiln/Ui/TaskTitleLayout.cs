namespace EmberTasks.Kiln.Ui;

/// <summary>Breaks task titles into lines that fit the space measured in the window.</summary>
internal static class TaskTitleLayout
{
    /// <summary>
    /// Splits a title at spaces, and inside a word only when that word alone is too wide.
    /// </summary>
    /// <param name="title">The title to split.</param>
    /// <param name="fits">Reports whether one line of text fits the available width.</param>
    public static IReadOnlyList<string> Wrap(string title, Func<string, bool> fits)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(fits);

        var words = title.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var normalizedTitle = string.Join(' ', words);

        // Most titles fit on one line. This keeps measuring cheap for long lists.
        if (fits(normalizedTitle))
        {
            return [normalizedTitle];
        }

        var lines = new List<string>();
        var currentLine = string.Empty;

        foreach (var word in words)
        {
            var extendedLine = currentLine.Length == 0 ? word : $"{currentLine} {word}";

            if (fits(extendedLine))
            {
                currentLine = extendedLine;
                continue;
            }

            if (currentLine.Length > 0)
            {
                lines.Add(currentLine);
            }

            currentLine = word;

            while (!fits(currentLine))
            {
                var length = FindFittingLength(currentLine, fits);

                if (length >= currentLine.Length)
                {
                    break;
                }

                lines.Add(currentLine[..length]);
                currentLine = currentLine[length..];
            }
        }

        if (currentLine.Length > 0)
        {
            lines.Add(currentLine);
        }

        return lines;
    }

    /// <summary>Finds how much of a word fits. At least one character is used, so wrapping always makes progress.</summary>
    private static int FindFittingLength(string word, Func<string, bool> fits)
    {
        var length = 0;

        while (length < word.Length)
        {
            // Both halves of a surrogate pair, for example an emoji, belong to one character.
            var isPair = length + 1 < word.Length && char.IsSurrogatePair(word[length], word[length + 1]);
            var nextLength = length + (isPair ? 2 : 1);

            if (length > 0 && !fits(word[..nextLength]))
            {
                break;
            }

            length = nextLength;
        }

        return length;
    }
}
