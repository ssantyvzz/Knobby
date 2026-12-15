using System;
using System.Linq;
using System.Windows;
using Knobby.Services;
using Knobby.ViewModels;

namespace Knobby;

/// <summary>
/// EN: Entry point and composition root: single-instance check, logging and wiring of services, view model and window.
/// ES: Punto de entrada y raíz de composición: instancia única, registro de errores y conexión de servicios, view model y ventana.
/// </summary>
public partial class App : System.Windows.Application
{
    /// <summary>EN: Lets Windows group the taskbar button and notifications under Knobby. ES: Permite que Windows agrupe el botón de la barra y las notificaciones bajo Knobby.</summary>
    private const string AppUserModelId = "Knobby.App";

    private SingleInstance? _instance;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        Native.SetCurrentProcessExplicitAppUserModelID(AppUserModelId);

        _instance = new SingleInstance();
        if (!_instance.Acquire())
        {
            Shutdown(); // EN: another instance is running and was told to show its window. ES: ya hay otra ejecución: se le avisó para que muestre su ventana.
            return;
        }

        ShutdownMode = ShutdownMode.OnExplicitShutdown; // EN: the X only hides; "Quit" closes for real. ES: la X solo oculta; "Salir" cierra de verdad.

        StartLogging(e.Args);
        RenewAutostart();
        ComposeAndShow(e.Args);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _instance?.Dispose();
        base.OnExit(e);
    }

    /// <summary>
    /// EN: Starts the log and routes unhandled exceptions to it, so a crash leaves a trace in error.log.
    /// ES: Inicia el registro y le envía las excepciones no controladas, para que un fallo deje rastro en error.log.
    /// </summary>
    private void StartLogging(string[] commandLine)
    {
        Log.Init();
        DispatcherUnhandledException += (_, args) =>
        {
            Log.Error("Excepción no controlada en la UI", args.Exception);
            args.Handled = true; // EN: keep the app alive after a UI error. ES: la app sigue viva tras un error de la UI.
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            Log.Error("Excepción no controlada", args.ExceptionObject as Exception);
        AppDomain.CurrentDomain.ProcessExit += (_, _) => Log.Warn("Proceso finalizando");

        Log.Info($"=== Inicio (.NET {Environment.Version}, argumentos: {string.Join(' ', commandLine)}) ===");
    }

    /// <summary>
    /// EN: If start with Windows is on, rewrites the Run entry in case the program was moved.
    /// ES: Si el inicio con Windows está activo, reescribe la entrada Run por si moviste el programa.
    /// </summary>
    private static void RenewAutostart()
    {
        if (Autostart.IsEnabled())
            Autostart.SetEnabled(true);
    }

    /// <summary>
    /// EN: Composition root: creates and connects the pieces. "--hidden" (used by autostart) starts in the tray.
    /// ES: Raíz de composición: aquí se crean y conectan las piezas. "--hidden" (lo usa el inicio automático) arranca en la bandeja.
    /// </summary>
    private void ComposeAndShow(string[] args)
    {
        try
        {
            var settings = new SettingsStore();
            Loc.SetLanguage(settings.Data.Preferences.Language); // EN: before creating any view. ES: antes de crear ninguna vista.
            var audio = new AudioController();
            var viewModel = new MainViewModel(audio, settings, new PresetService(settings), new IconProvider());
            var window = new MainWindow(viewModel, settings, _instance);
            viewModel.Start();
            if (!args.Contains("--hidden"))
                window.ShowWindow();
        }
        catch (Exception ex)
        {
            Log.Error("La aplicación no pudo iniciar", ex);
            MessageBox.Show(Loc.Format("App_StartFailed", ex.Message), Config.AppTitle,
                MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }
}
