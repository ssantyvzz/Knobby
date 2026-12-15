using System;
using System.Windows.Data;
using System.Windows.Markup;
using Knobby.Services;

namespace Knobby;

/// <summary>
/// EN: XAML usage: Text="{local:Loc Key}". Updates itself when the language changes.
/// ES: Uso en XAML: Text="{local:Loc Clave}". Se actualiza solo al cambiar el idioma.
/// </summary>
[MarkupExtensionReturnType(typeof(object))]
public sealed class LocExtension : MarkupExtension
{
    public LocExtension() { }
    public LocExtension(string key) => Key = key;

    [ConstructorArgument("key")]
    public string Key { get; set; } = "";

    /// <summary>EN: A one-way binding to the Loc indexer, so Loc can refresh it. ES: Un binding de un solo sentido al indexador de Loc, para que Loc pueda refrescarlo.</summary>
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        var binding = new Binding($"[{Key}]") { Source = Loc.Instance, Mode = BindingMode.OneWay };
        return binding.ProvideValue(serviceProvider);
    }
}
