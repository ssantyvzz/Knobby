# Knobby

[English](README.md) · **Español**

Un mezclador de volumen ligero que vive en la bandeja del sistema de Windows.
Controla el volumen maestro y el de cada aplicación desde una sola ventana pequeña.

Hecho con C# sobre .NET 10 (WPF, MVVM) y NAudio.

## Características

- Slider de volumen maestro con silencio, botones de ±10 % y medidor de nivel en vivo
- Mezclador por aplicación con iconos reales, silencio, medidores de nivel y favoritas
- Cambia el dispositivo de salida predeterminado sin abrir la configuración de Windows
- Presets: guarda los volúmenes actuales y aplícalos con un clic (también desde el menú de la bandeja)
- Atajos globales con indicador en pantalla (funcionan con la ventana oculta)
- Sigue el tema claro/oscuro y el color de acento de Windows
- Interfaz en inglés y español: sigue el idioma de Windows por defecto, o elige uno en Configuración
- Instancia única e inicio opcional con Windows (arranca oculto en la bandeja)

## Atajos de teclado

| Teclas | Acción |
|---|---|
| `Ctrl+Alt+V` | Mostrar / ocultar la ventana |
| `Ctrl+Alt+PageUp` | Subir el volumen (mantén pulsado para repetir) |
| `Ctrl+Alt+PageDown` | Bajar el volumen (mantén pulsado para repetir) |
| `Ctrl+Alt+M` | Silenciar / activar el sonido |

Otros atajos: doble clic en un slider para volver a 100 %, rueda del mouse sobre un slider para ±2 (con `Shift`, ±1).

Las combinaciones, el paso de los atajos y el de los botones − / + se pueden cambiar en Configuración.

## Instalación

1. Descarga el zip más reciente desde [Releases](https://github.com/ssantyvzz/Knobby/releases).
   - `Knobby-<versión>-win-x64.zip` es pequeño, pero requiere el [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download).
   - `Knobby-<versión>-win-x64-self-contained.zip` no necesita nada más.
2. Extrae `Knobby.exe` donde quieras y ejecútalo. Aparecerá en la bandeja del sistema.

El ejecutable no está firmado digitalmente, por lo que Windows SmartScreen puede mostrar una advertencia en el primer inicio.
Puedes verificar la descarga con `SHA256SUMS.txt` del release.

**Requisitos:** Windows 10 (1809) o Windows 11.

## Compilar desde el código fuente

```powershell
git clone https://github.com/ssantyvzz/Knobby.git
cd Knobby
dotnet run
dotnet run -- --hidden   # arranca directamente en la bandeja
```

Requiere el SDK de .NET 10. Para publicar un ejecutable de un solo archivo:

```powershell
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
```

Consulta [CONTRIBUTING.md](CONTRIBUTING.md) para la guía de desarrollo completa.

## Datos y solución de problemas

La configuración (presets, favoritas, tamaño de la ventana) se guarda en `%APPDATA%\Knobby\settings.json`.
Los errores y eventos del ciclo de vida se registran en `%APPDATA%\Knobby\error.log`.

## Releases

Al subir una etiqueta como `v1.0.0`, GitHub Actions compila la aplicación y publica un release
con las dos variantes y sus sumas de verificación. Las etiquetas con sufijo (`v1.0.0-beta.1`) se marcan como pre-releases.
El historial de cambios está en [CHANGELOG.md](CHANGELOG.md).

## Traducciones

Los textos de la interfaz están en `Resources/Strings/<idioma>.json` y se incrustan en el ejecutable.
`en` es la referencia: cualquier clave que falte usa su valor en inglés. Para añadir un idioma:

1. Copia `Resources/Strings/en.json` a `Resources/Strings/<código>.json` y traduce los valores
   (mantén las claves y los marcadores `{0}`).
2. Añade el código a `Loc.Supported` en `Services/Loc.cs` y una entrada al selector de idioma en `Views/SettingsWindow.xaml`.

La integración continua comprueba que cada archivo de idioma tenga las mismas claves y marcadores que el de inglés.

## Licencia

[MIT](LICENSE)
