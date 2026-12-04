using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using Avalonia.Data;
using Avalonia.Data.Converters;

namespace ReClassNET;

internal sealed record LanguagePack(string Culture, string DisplayName, Dictionary<string, string> Strings)
{
    public string Translate(string english) =>
        Strings.TryGetValue(english, out var text) && !string.IsNullOrWhiteSpace(text) ? text : english;

    public string Format(string english, object[] values)
    {
        if (values.Length == 0) return Translate(english);
        try { return string.Format(CultureInfo.CurrentCulture, Translate(english), values); }
        catch (FormatException) { return string.Format(CultureInfo.CurrentCulture, english, values); }
    }
}

internal sealed class UiText : INotifyPropertyChanged
{
    internal static readonly string PackDirectory = Path.Combine(AppContext.BaseDirectory, "Languages");
    internal static UiText Instance { get; } = new();
    private readonly CultureInfo systemCulture = CultureInfo.CurrentUICulture;
    private Dictionary<string, LanguagePack> packs;
    public LanguagePack Active { get; private set; }
    public event PropertyChangedEventHandler PropertyChanged;
    internal IEnumerable<LanguagePack> Languages => packs.Values.OrderBy(p => p.DisplayName);
    private static readonly JsonSerializerOptions json = new(JsonSerializerDefaults.Web);

    private UiText()
    {
        Active = new("en", "English", new());
        packs = new(StringComparer.OrdinalIgnoreCase) { ["en"] = Active };
    }

    private static LanguagePack Read(Stream stream)
    {
        var pack = JsonSerializer.Deserialize<LanguagePack>(stream, json);
        if (string.IsNullOrWhiteSpace(pack?.Culture) || string.IsNullOrWhiteSpace(pack.DisplayName) ||
            pack.Strings == null)
            throw new InvalidDataException("Invalid language pack.");
        return pack with { Culture = CultureInfo.GetCultureInfo(pack.Culture).Name };
    }

    internal void Reload(string preference)
    {
        using var stream = typeof(UiText).Assembly.GetManifestResourceStream("ReClassNET.Languages.zh-Hans.json");
        var chinese = Read(stream);
        var available = new Dictionary<string, LanguagePack>(StringComparer.OrdinalIgnoreCase)
        {
            ["en"] = new("en", "English", new()), [chinese.Culture] = chinese
        };
        try
        {
            if (Directory.Exists(PackDirectory))
            {
                foreach (var file in Directory.GetFiles(PackDirectory, "*.json").Order(StringComparer.Ordinal))
                {
                    try
                    {
                        using var input = File.OpenRead(file);
                        var pack = Read(input);
                        available[pack.Culture] = pack;
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or CultureNotFoundException or InvalidDataException)
                    {
                        Console.Error.WriteLine($"{file}: {ex.Message}");
                    }
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Console.Error.WriteLine(ex.Message); }
        packs = available;
        ApplyLanguage(preference);
    }

    internal void ApplyLanguage(string preference)
    {
        if (!packs.TryGetValue(preference ?? "", out var chosen))
        {
            for (var culture = systemCulture; culture.Name.Length > 0; culture = culture.Parent)
                if (packs.TryGetValue(culture.Name, out chosen)) break;
            chosen ??= packs[systemCulture.TwoLetterISOLanguageName == "zh" ? "zh-Hans" : "en"];
        }
        Active = chosen;
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo(chosen.Culture);
        CultureInfo.CurrentUICulture = CultureInfo.DefaultThreadCurrentUICulture;
        PropertyChanged?.Invoke(this, new(nameof(Active)));
        if (Program.MainForm is { } mainForm)
        {
            Avalonia.Threading.Dispatcher.UIThread.Post(mainForm.InvalidateMemoryView);
        }
    }

    internal static string Get(string english) => Instance.Active.Translate(english);
    internal static string Format(string english, params object[] args) => Instance.Active.Format(english, args);

    internal static Binding Bind(string english, params object[] args) => new(nameof(Active))
    {
        Source = Instance, Mode = BindingMode.OneWay,
        Converter = new FuncValueConverter<LanguagePack, string>(pack => pack.Format(english, args))
    };
}
