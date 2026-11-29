using System.Globalization;
using System.Text.Json;
using Microsoft.UI.Xaml.Markup;

namespace ClipDeck;

/// <summary>
/// UI strings. Each language is one JSON file in <c>Strings/</c> (embedded into the exe),
/// e.g. <c>Strings/en.json</c>, <c>Strings/vi.json</c>, <c>Strings/pt-BR.json</c>.
/// English is the fallback for any missing key. See CONTRIBUTING.md to add a language.
/// </summary>
public static class Loc
{
    private const string Fallback = "en";
    private const string Prefix = "Strings.";

    private static Dictionary<string, string> _strings = new();
    private static Dictionary<string, string> _fallback = new();

    /// <summary>Code of the language in use, e.g. "en", "vi".</summary>
    public static string Language { get; private set; } = Fallback;

    /// <summary>Culture used for numbers and dates.</summary>
    public static CultureInfo Culture { get; private set; } = CultureInfo.GetCultureInfo("en-US");

    /// <summary>Languages shipped in the exe: (code, native name), sorted by name.</summary>
    public static IReadOnlyList<(string Code, string Name)> Available { get; } = FindLanguages();

    /// <summary>
    /// Pick a language. <paramref name="preferred"/> is the "Language" setting:
    /// empty = follow Windows' display language.
    /// </summary>
    public static void Init(string? preferred)
    {
        _fallback = LoadFile(Fallback) ?? new();
        var code = Resolve(string.IsNullOrWhiteSpace(preferred) ? CultureInfo.CurrentUICulture.Name : preferred);
        Language = code;
        _strings = code == Fallback ? _fallback : LoadFile(code) ?? _fallback;
        try { Culture = CultureInfo.GetCultureInfo(code); } catch (CultureNotFoundException) { }
        if (Culture.IsNeutralCulture)
            try { Culture = CultureInfo.CreateSpecificCulture(code); } catch { /* keep neutral */ }
    }

    /// <summary>Translated string for <paramref name="key"/> (falls back to English, then to the key).</summary>
    public static string T(string key) =>
        _strings.TryGetValue(key, out var s) || _fallback.TryGetValue(key, out s) ? s : key;

    /// <summary>Translated format string filled with <paramref name="args"/>.</summary>
    public static string F(string key, params object?[] args) => Format(T(key), args);

    /// <summary>
    /// Plural form: looks up <c>key.one</c> when <paramref name="n"/> is 1, otherwise <c>key.other</c>.
    /// <c>{0}</c> is the count; extra args follow as <c>{1}</c>, <c>{2}</c>…
    /// Languages without plural forms only need <c>key.other</c>.
    /// </summary>
    public static string P(string key, long n, params object?[] args)
    {
        var form = n == 1 ? ".one" : ".other";
        var s = Lookup(_strings, key + form) ?? Lookup(_strings, key + ".other")
             ?? Lookup(_fallback, key + form) ?? Lookup(_fallback, key + ".other") ?? key;
        return Format(s, [n, .. args]);
    }

    private static string? Lookup(Dictionary<string, string> d, string key) => d.TryGetValue(key, out var s) ? s : null;

    private static string Format(string s, object?[] args)
    {
        try { return string.Format(Culture, s, args); }
        catch (FormatException) { return s; } // broken translation: show it raw rather than crash
    }

    private static string Resolve(string want)
    {
        var codes = Available.Select(l => l.Code).ToList();
        // exact ("pt-BR"), then language only ("vi-VN" → "vi")
        var exact = codes.FirstOrDefault(c => c.Equals(want, StringComparison.OrdinalIgnoreCase));
        if (exact is not null) return exact;
        var lang = want.Split('-')[0];
        return codes.FirstOrDefault(c => c.Equals(lang, StringComparison.OrdinalIgnoreCase)) ?? Fallback;
    }

    private static List<(string, string)> FindLanguages() =>
        typeof(Loc).Assembly.GetManifestResourceNames()
            .Where(n => n.StartsWith(Prefix) && n.EndsWith(".json"))
            .Select(n => n[Prefix.Length..^".json".Length])
            .Select(code => (code, LoadFile(code)?.GetValueOrDefault("_language.name") ?? code))
            .OrderBy(l => l.Item2, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

    private static Dictionary<string, string>? LoadFile(string code)
    {
        try
        {
            using var stream = typeof(Loc).Assembly.GetManifestResourceStream($"{Prefix}{code}.json");
            if (stream is null) return null;
            return JsonSerializer.Deserialize<Dictionary<string, string>>(stream);
        }
        catch (JsonException ex)
        {
            System.Diagnostics.Debug.WriteLine($"Bad language file {code}.json: {ex.Message}");
            return null;
        }
    }
}

/// <summary>XAML: <c>Text="{local:L Key=Settings.Title}"</c>.</summary>
[MarkupExtensionReturnType(ReturnType = typeof(string))]
public sealed partial class L : MarkupExtension
{
    public string Key { get; set; } = "";
    protected override object ProvideValue() => Loc.T(Key);
}
