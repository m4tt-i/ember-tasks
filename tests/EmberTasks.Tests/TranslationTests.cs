using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using EmberTasks.Configuration;
using EmberTasks.Kiln.Ui;
using Kiln;
using Kiln.TestKit;
using Xunit;

namespace EmberTasks.Tests;

public sealed class TranslationTests
{
    private static readonly string LocaleDirectory = Path.Combine(AppContext.BaseDirectory, "locales");

    public static TheoryData<string> Translations =>
        [.. Directory.GetFiles(LocaleDirectory, "*.json").Select(path => Path.GetFileName(path)).Where(name => name != "en.json")];

    [Theory]
    [MemberData(nameof(Translations))]
    public void A_translation_has_the_same_keys_and_placeholders_as_English(string fileName)
    {
        var english = Read("en.json");
        var translation = Read(fileName);

        Assert.Equal(english.Keys.Order(), translation.Keys.Order());

        foreach (var (key, text) in translation)
        {
            Assert.False(string.IsNullOrWhiteSpace(text), key);
            Assert.Equal(Placeholders(english[key]), Placeholders(text));
        }
    }

    [Theory]
    [MemberData(nameof(Translations))]
    public void The_parchment_fonts_contain_every_character_of_a_translation(string fileName) =>
        Assert.All(Read(fileName), entry => Assert.True(ParchmentStyle.IsCoveredByBundledFonts(entry.Value), entry.Key));

    [Fact]
    public void Every_setting_has_a_name_and_the_description_of_its_comment()
    {
        // Kiln 0.2.0-dev.33.42 and later read these keys for the settings page. A renamed setting would silently lose its translations.
        // The keys name no configuration file, so a setting that exists in both files must have the same meaning.
        var expected = new Dictionary<string, string>();

        var captions = new List<string>();
        var options = new List<string>();
        var settings = typeof(EmberTasksServerConfiguration).GetProperties().Select(property => (Section: string.Empty, Property: property))
            .Concat(typeof(EmberTasksClientConfiguration).GetProperties().SelectMany(section =>
            {
                var path = $"{JsonNamingPolicy.CamelCase.ConvertName(section.Name)}.";
                captions.Add($"config.{path}name");
                return section.PropertyType.GetProperties().Select(property => (Section: path, Property: property));
            }))
            .ToList();

        foreach (var (section, property) in settings)
        {
            var key = $"config.{section}{JsonNamingPolicy.CamelCase.ConvertName(property.Name)}";
            options.AddRange(property.PropertyType.IsEnum ? Enum.GetNames(property.PropertyType).Select(name => $"{key}.options.{name}") : []);
            var comment = property.GetCustomAttribute<CommentAttribute>()!.Text;
            Assert.True(expected.TryAdd(key, comment) || expected[key] == comment, key);
        }

        var english = Read("en.json").Where(entry => entry.Key.StartsWith("config.", StringComparison.Ordinal)).ToDictionary();
#if !KILN_1
        // Both packages contain the same translations, but only the one for Kiln 1.0 offers these settings.
        english = english.Where(entry => !entry.Key.StartsWith("config.hud.hudControl.", StringComparison.Ordinal)
            && !entry.Key.StartsWith("config.hud.useSharedHudKey.", StringComparison.Ordinal)).ToDictionary();
#endif
        Assert.Equal(expected.Keys.SelectMany(key => new[] { key + ".name", key + ".description" }).Concat(captions).Concat(options).Order(), english.Keys.Order());
        Assert.All(expected, setting => Assert.Equal(setting.Value, english[setting.Key + ".description"]));
    }

    [Theory]
    [InlineData("fr-fr", "Tâche créée.")]
    [InlineData("es-es", "Tarea creada.")]
    [InlineData("es-419", "Tarea creada.")]
    [InlineData("it-it", "Attività creata.")]
    [InlineData("pt-br", "Tarefa criada.")]
    [InlineData("pl-pl", "Task created.")]
    public void The_language_of_the_game_selects_the_translation(string language, string expected)
    {
        using var kiln = new KilnHarness();
        var mod = kiln.Load<EmberTasks.EmberTasksMod>();
        kiln.Step();

        // The harness loads its own copy of the mod, and a mod reads its texts through a protected method.
        var textIn = mod.Instance!.GetType().GetMethod("TextIn", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!;
        Assert.Equal(expected, kiln.Run(() => textIn.Invoke(mod.Instance, [language, "serverWindow.created", Array.Empty<object?>()])));
    }

    [Fact]
    public void Chat_replies_stay_English_when_the_game_is_German()
    {
        using var kiln = new KilnHarness();
        kiln.Language = "de-de";
        kiln.Load<EmberTasks.EmberTasksMod>();
        kiln.Step();
        var player = kiln.Players.Join("Ada", 76561198000000001UL);
        kiln.Step();

        var added = kiln.RunCommand(player, "todo add Gather resin");

        Assert.True(added.Ok, added.Text);
        Assert.Contains("Task updated.", added.Text, StringComparison.Ordinal);
    }

    private static Dictionary<string, string> Read(string fileName)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(LocaleDirectory, fileName)));
        var texts = new Dictionary<string, string>();
        Collect(document.RootElement, string.Empty);
        return texts;

        void Collect(JsonElement element, string prefix)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (property.Value.ValueKind == JsonValueKind.Object)
                {
                    Collect(property.Value, $"{prefix}{property.Name}.");
                }
                else
                {
                    texts[prefix + property.Name] = property.Value.GetString()!;
                }
            }
        }
    }

    private static string[] Placeholders(string text) =>
        [.. Regex.Matches(text, @"\{[^}]*\}").Select(match => match.Value).Order()];
}
