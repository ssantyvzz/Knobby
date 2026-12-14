using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.Json;

namespace Knobby.Services;

/// <summary>
/// Localización: idioma actual, detección del sistema y búsqueda de textos.
/// Los textos viven en Resources/Strings/{idioma}.json, embebidos en el ensamblado.
/// </summary>
public sealed class Loc : INotifyPropertyChanged
{
    /// <summary>Idioma de respaldo: si falta una clave en otro idioma, se usa este.</summary>
    private const string Fallback = "en";

    /// <summary>Idiomas con archivo de textos. Para añadir uno: Resources/Strings/xx.json y esta lista.</summary>
    public static readonly string[] Supported = { "en", "es" };

    private static readonly Dictionary<string, Dictionary<string, string>> Tables = LoadAll();

    public static Loc Instance { get; } = new();

    /// <summary>Idioma efectivo ("en" o "es").</summary>
    public static string Current { get; private set; } = DetectSystemLanguage();

    /// <summary>Se dispara (hilo de UI) cuando cambia el idioma efectivo.</summary>
    public static event Action? LanguageChanged;

    public event PropertyChangedEventHandler? PropertyChanged;

    public static string DetectSystemLanguage()
    {
        try
        {
            string code = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
            return Array.IndexOf(Supported, code) >= 0 ? code : Fallback;
        }
        catch { return Fallback; }
    }

    /// <summary>Un idioma con archivo se respeta; cualquier otro valor ("system") se detecta del sistema.</summary>
    public static string Resolve(string? preference) =>
        preference is not null && Array.IndexOf(Supported, preference) >= 0 ? preference : DetectSystemLanguage();

    public static void SetLanguage(string? preference)
    {
        string language = Resolve(preference);
        if (language == Current) return;
        Current = language;
        Instance.PropertyChanged?.Invoke(Instance, new PropertyChangedEventArgs("Item[]")); // refresca los bindings
        LanguageChanged?.Invoke();
    }

    public static string Get(string key)
    {
        if (Tables.TryGetValue(Current, out var table) && table.TryGetValue(key, out var text)) return text;
        if (Tables.TryGetValue(Fallback, out var fallback) && fallback.TryGetValue(key, out text)) return text;
        return key; // clave desconocida: se nota a simple vista
    }

    public static string Format(string key, params object[] args)
    {
        string template = Get(key);
        try { return string.Format(template, args); }
        catch (FormatException) { return template; }
    }

    /// <summary>Indexador para los bindings de XAML: {Binding [Clave], Source=...}.</summary>
    public string this[string key] => Get(key);

    // ---------- Carga de los recursos embebidos ----------
    private static Dictionary<string, Dictionary<string, string>> LoadAll()
    {
        var tables = new Dictionary<string, Dictionary<string, string>>();
        foreach (var language in Supported) tables[language] = Load(language);
        return tables;
    }

    private static Dictionary<string, string> Load(string language)
    {
        string resource = $"Knobby.Resources.Strings.{language}.json"; // LogicalName definido en el .csproj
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
