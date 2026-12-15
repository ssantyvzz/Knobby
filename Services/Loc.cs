using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.Json;

namespace Knobby.Services;

/// <summary>
/// EN: Localization: current language, system detection and text lookup.
/// Texts live in Resources/Strings/{language}.json, embedded in the assembly.
/// ES: Localización: idioma actual, detección del sistema y búsqueda de textos.
/// Los textos viven en Resources/Strings/{idioma}.json, embebidos en el ensamblado.
/// </summary>
public sealed class Loc : INotifyPropertyChanged
{
    /// <summary>EN: Fallback language: used when a key is missing in another one. ES: Idioma de respaldo: se usa si falta una clave en otro idioma.</summary>
    private const string Fallback = "en";

    /// <summary>
    /// EN: Languages with a text file. To add one: Resources/Strings/xx.json and this list.
    /// ES: Idiomas con archivo de textos. Para añadir uno: Resources/Strings/xx.json y esta lista.
    /// </summary>
    public static readonly string[] Supported = { "en", "es" };

    // EN: Field order matters: Tables must be ready before Instance/Current are used.
    // ES: El orden de los campos importa: Tables debe estar lista antes de usar Instance/Current.
    private static readonly Dictionary<string, Dictionary<string, string>> Tables = LoadAll();

    public static Loc Instance { get; } = new();

    /// <summary>EN: Effective language ("en" or "es"). ES: Idioma efectivo ("en" o "es").</summary>
    public static string Current { get; private set; } = DetectSystemLanguage();

    /// <summary>EN: Raised on the UI thread when the effective language changes. ES: Se dispara (hilo de UI) cuando cambia el idioma efectivo.</summary>
    public static event Action? LanguageChanged;

    public event PropertyChangedEventHandler? PropertyChanged;

    public static string DetectSystemLanguage()
    {
        try
        {
            string code = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
            return IsSupported(code) ? code : Fallback;
        }
        catch { return Fallback; }
    }

    /// <summary>
    /// EN: A language with a file is honored; any other value ("system") is detected from the OS.
    /// ES: Un idioma con archivo se respeta; cualquier otro valor ("system") se detecta del sistema.
    /// </summary>
    public static string Resolve(string? preference) =>
        preference is not null && IsSupported(preference) ? preference : DetectSystemLanguage();

    /// <summary>
    /// EN: Applies a language preference at runtime and refreshes XAML bindings and view models.
    /// ES: Aplica una preferencia de idioma en caliente y refresca los bindings de XAML y los view models.
    /// </summary>
    public static void SetLanguage(string? preference)
    {
        string language = Resolve(preference);
        if (language == Current) return;
        Current = language;
        Instance.PropertyChanged?.Invoke(Instance, new PropertyChangedEventArgs("Item[]")); // EN: refreshes bindings. ES: refresca los bindings.
        LanguageChanged?.Invoke();
    }

    /// <summary>
    /// EN: Text for a key: current language, then fallback, then the key itself (so a missing text is easy to spot).
    /// ES: Texto de una clave: idioma actual, luego el de respaldo y por último la propia clave (se nota a simple vista).
    /// </summary>
    public static string Get(string key) =>
        Lookup(Current, key) ?? Lookup(Fallback, key) ?? key;

    /// <summary>EN: string.Format over a localized text; a malformed template is returned as is. ES: string.Format sobre un texto localizado; una plantilla mal formada se devuelve tal cual.</summary>
    public static string Format(string key, params object[] args)
    {
        string template = Get(key);
        try { return string.Format(template, args); }
        catch (FormatException) { return template; }
    }

    /// <summary>EN: Indexer for XAML bindings: {Binding [Key], Source=...}. ES: Indexador para los bindings de XAML: {Binding [Clave], Source=...}.</summary>
    public string this[string key] => Get(key);

    private static bool IsSupported(string language) => Array.IndexOf(Supported, language) >= 0;

    private static string? Lookup(string language, string key) =>
        Tables.TryGetValue(language, out var table) && table.TryGetValue(key, out var text) ? text : null;

    // ---------- Embedded resources / Recursos embebidos ----------
    private static Dictionary<string, Dictionary<string, string>> LoadAll()
    {
        var tables = new Dictionary<string, Dictionary<string, string>>();
        foreach (var language in Supported) tables[language] = Load(language);
        return tables;
    }

    private static Dictionary<string, string> Load(string language)
    {
        string resource = $"Knobby.Resources.Strings.{language}.json"; // EN: LogicalName set in the .csproj. ES: LogicalName definido en el .csproj.
        try
        {
            using Stream? stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource);
            if (stream is null)
            {
                Log.Error($"Falta el recurso de idioma {resource}");
                return new();
            }
            return JsonSerializer.Deserialize<Dictionary<string, string>>(stream) ?? new();
        }
        catch (Exception ex)
        {
            Log.Error($"No se pudo cargar el idioma {language}", ex);
            return new();
        }
    }
}
