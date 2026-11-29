using System.Windows;
using System.Windows.Threading;
using ProductivityWallpaper.App.Services;

namespace ProductivityWallpaper.App;

public partial class App : Application
{
    private SingleInstanceGuard? _singleInstance;

    protected override void OnStartup(StartupEventArgs e)
    {
        // Una sola instancia: si ya hay una abierta, se le avisa y esta se cierra
        // sin crear ninguna ventana.
        _singleInstance = new SingleInstanceGuard();
        if (!_singleInstance.IsFirstInstance)
        {
            Shutdown();
            return;
        }

        _singleInstance.ListenForShowRequests(() =>
            Dispatcher.BeginInvoke(new Action(() => (MainWindow as MainWindow)?.BringToFront())));

        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception exception)
            {
                ErrorLog.Write(exception);
            }
        };
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            ErrorLog.Write(args.Exception);
            args.SetObserved();
        };

        base.OnStartup(e);

        // Windows la abre con --minimized al iniciar sesión (ver
        // WindowsStartupService): en ese caso arranca directo en la bandeja,
        // sin splash ni ventana, para no interrumpir al usuario.
        var startInTray = e.Args.Any(arg => string.Equals(arg, "--minimized", StringComparison.OrdinalIgnoreCase));
        if (startInTray)
        {
            var main = new MainWindow();
            MainWindow = main;
            main.StartInTray();
        }
        else
        {
            LaunchWithSplash();
        }
    }

    /// <summary>
    /// Muestra la pantalla de inicio, arma la ventana principal mientras
    /// tanto y hace el cambio con un fundido. Es async void a propósito: si
    /// algo falla, la excepción vuelve al hilo de UI y la atrapa
    /// OnDispatcherUnhandledException como cualquier otro error.
    /// </summary>
    private async void LaunchWithSplash()
    {
        var splash = new SplashWindow();
        splash.Show();

        // Deja que el splash se dibuje y empiece su animación antes de ocupar
        // el hilo de UI cargando preferencias, catálogo e imágenes.
        await Task.Delay(300);

        var main = new MainWindow();
        // WPF toma como MainWindow la primera ventana creada (el splash); se
        // corrige acá para que ShutdownMode=OnMainWindowClose siga apuntando
        // a la ventana real y cerrar el splash no termine la app.
        MainWindow = main;

        await splash.WaitForMinimumDisplayAsync();
        main.Show();
        await splash.FadeOutAndCloseAsync();
        main.Activate();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _singleInstance?.Dispose();
        base.OnExit(e);
    }

    /// <summary>
    /// Red de seguridad: si algo no previsto revienta en el hilo de UI, el
    /// detalle técnico se guarda en error.log y se muestra un mensaje simple
    /// (sin rutas ni pila de llamadas) en vez de que la app desaparezca en
    /// silencio.
    /// </summary>
    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        ErrorLog.Write(e.Exception);
        MessageBox.Show(
            $"Productivity Wallpaper encontró un error inesperado y necesita cerrarse.\n\nSe guardó un detalle en:\n{ErrorLog.FilePath}",
            "Error inesperado",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
        Shutdown();
    }
}
