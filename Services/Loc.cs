using System;
using System.ComponentModel;
using System.Globalization;

namespace Knobby.Services;

/// <summary>Localización: idioma actual, detección del sistema y búsqueda de textos (en / es).</summary>
public sealed class Loc : INotifyPropertyChanged
{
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
            return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("es", StringComparison.OrdinalIgnoreCase)
                ? "es" : "en";
        }
        catch { return "en"; }
    }

    /// <summary>"en" / "es" se respetan; cualquier otro valor ("system") se detecta del sistema.</summary>
    public static string Resolve(string? preference) =>
        preference is "en" or "es" ? preference : DetectSystemLanguage();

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
        var table = Current == "es" ? Strings.Es : Strings.En;
        if (table.TryGetValue(key, out var text) || Strings.En.TryGetValue(key, out text)) return text;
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
}
