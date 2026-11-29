using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace ProductivityWallpaper.App;

/// <summary>
/// Pantalla de inicio con el logo. App.xaml.cs la muestra apenas arranca la
/// app, arma la ventana principal mientras tanto y después la cierra con un
/// fundido. Se garantiza un tiempo mínimo en pantalla para que no "parpadee"
/// en equipos rápidos.
/// </summary>
public partial class SplashWindow : Window
{
    private static readonly TimeSpan MinimumDisplayTime = TimeSpan.FromMilliseconds(1500);

    private readonly Stopwatch _visibleFor = new();

    public SplashWindow()
    {
        InitializeComponent();

        var version = typeof(SplashWindow).Assembly.GetName().Version;
        VersionText.Text = version is null ? string.Empty : $"v{version.Major}.{version.Minor}.{version.Build}";

        Loaded += (_, _) =>
        {
            _visibleFor.Start();
            PlayIntro();
        };
    }

    /// <summary>Espera lo que falte para cumplir el tiempo mínimo en pantalla.</summary>
    public async Task WaitForMinimumDisplayAsync()
    {
        var remaining = MinimumDisplayTime - _visibleFor.Elapsed;
        if (remaining > TimeSpan.Zero)
        {
            await Task.Delay(remaining);
        }
    }

    /// <summary>Desvanece la tarjeta y cierra la ventana.</summary>
    public Task FadeOutAndCloseAsync()
    {
        var done = new TaskCompletionSource();
        var fade = new DoubleAnimation(Card.Opacity, 0, Ms(220))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
        };
        fade.Completed += (_, _) =>
        {
            Close();
            done.TrySetResult();
        };
        Card.BeginAnimation(OpacityProperty, fade);
        return done.Task;
    }

    private void PlayIntro()
    {
        var easeOut = new CubicEase { EasingMode = EasingMode.EaseOut };

        Card.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, Ms(250)) { EasingFunction = easeOut });

        Logo.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, Ms(350))
        {
            BeginTime = Ms(100),
            EasingFunction = easeOut
        });

        // "Pop" del logo: crece de 80 % a 100 % con un leve rebote.
        var pop = new DoubleAnimation(0.8, 1, Ms(500))
        {
            BeginTime = Ms(100),
            EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.4 }
        };
        LogoScale.BeginAnimation(ScaleTransform.ScaleXProperty, pop);
        LogoScale.BeginAnimation(ScaleTransform.ScaleYProperty, pop);

        // Barra de carga: el segmento entra por la izquierda y sale por la
        // derecha de la pista, en loop.
        var run = new DoubleAnimation(-Runner.Width, Track.ActualWidth, Ms(1200))
        {
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        RunnerOffset.BeginAnimation(TranslateTransform.XProperty, run);
    }

    private static TimeSpan Ms(int milliseconds) => TimeSpan.FromMilliseconds(milliseconds);
}
