using System;
using System.Windows.Data;
using System.Windows.Markup;
using Knobby.Services;

namespace Knobby;

/// <summary>Uso en XAML: Text="{local:Loc Clave}". Se actualiza solo al cambiar el idioma.</summary>
[MarkupExtensionReturnType(typeof(object))]
public sealed class LocExtension : MarkupExtension
{
    public LocExtension() { }
    public LocExtension(string key) => Key = key;

    [ConstructorArgument("key")]
    public string Key { get; set; } = "";

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        var binding = new Binding($"[{Key}]") { Source = Loc.Instance, Mode = BindingMode.OneWay };
        return binding.ProvideValue(serviceProvider);
    }
}
