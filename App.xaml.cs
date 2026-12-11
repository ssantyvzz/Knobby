using System;
using System.Linq;
using System.Windows;
using VolumeControl.Services;
using VolumeControl.ViewModels;

namespace VolumeControl;

public partial class App : System.Windows.Application
{
    private SingleInstance? _instance;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        Native.SetCurrentProcessExplicitAppUserModelID("ControlVolumen.App");

        _instance = new SingleInstance();
        if (!_instance.Acquire())
        {
            Shutdown(); // ya hay otra ejecución: se le avisó para que muestre su ventana
            return;
        }

        ShutdownMode = ShutdownMode.OnExplicitShutdown; // la X solo oculta; "Salir" cierra de verdad

        Log.Init();
        DispatcherUnhandledException += (_, args) =>
        {
            Log.Error("Excepción no controlada en la UI", args.Exception);
            args.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            Log.Error("Excepción no controlada", args.ExceptionObject as Exception);
        AppDomain.CurrentDomain.ProcessExit += (_, _) => Log.Warn("Proceso finalizando");

        Log.Info($"=== Inicio (.NET {Environment.Version}, argumentos: {string.Join(' ', e.Args)}) ===");

        if (Autostart.IsEnabled())
            Autostart.SetEnabled(true); // renueva la ruta por si moviste el programa

        try
        {
            // Raíz de composición: aquí se crean y conectan las piezas
            var settings = new SettingsStore();
            var audio = new AudioController();
            var viewModel = new MainViewModel(audio, settings, new PresetService(settings), new IconProvider());
            var window = new MainWindow(viewModel, settings, _instance);
            viewModel.Start();
            if (!e.Args.Contains("--hidden"))
                window.ShowWindow();
        }
        catch (Exception ex)
        {
            Log.Error("La aplicación no pudo iniciar", ex);
            MessageBox.Show($"No se pudo iniciar la aplicación:\n{ex.Message}", Config.AppTitle,
                MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _instance?.Dispose();
        base.OnExit(e);
    }
}
