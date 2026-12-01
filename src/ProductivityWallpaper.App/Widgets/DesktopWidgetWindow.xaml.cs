using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using ProductivityWallpaper.App.Services;

namespace ProductivityWallpaper.App.Widgets;

public partial class DesktopWidgetWindow : Window
{
    private const int GwlExStyle = -20;
    private const int WsExToolWindow = 0x00000080;   // no aparece en Alt+Tab
    private const int WsExNoActivate = 0x08000000;   // hacer clic no le roba el foco a otras apps

    // Z-order: los widgets viven "pegados al escritorio", siempre debajo de
    // las ventanas normales, para no taparse nunca con la ventana de la app
    // (ni con ninguna otra) al mostrarse, al arrastrarlos o al hacerles clic.
    private const int WmWindowPosChanging = 0x0046;
    private const uint SwpNoSize = 0x0001;
    private const uint SwpNoMove = 0x0002;
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoActivate = 0x0010;
    private static readonly IntPtr HwndBottom = new(1);

    private readonly double? _savedLeft;
    private readonly double? _savedTop;
    private readonly int _slot;

    /// <summary>Se dispara al terminar de arrastrar el widget, con su nueva posición.</summary>
    public event Action<double, double>? Moved;

    public DesktopWidgetWindow(WidgetViewModelBase viewModel, double? savedLeft, double? savedTop, int slot)
    {
        InitializeComponent();

        _savedLeft = savedLeft;
        _savedTop = savedTop;
        _slot = slot;

        Content = viewModel;

        SourceInitialized += OnSourceInitialized;
        Loaded += (_, _) =>
        {
            ApplyPosition();
            PlayOpenAnimation();
        };
        MouseLeftButtonDown += OnMouseLeftButtonDown;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var handle = new WindowInteropHelper(this).Handle;
        var style = GetWindowLong(handle, GwlExStyle);
        SetWindowLong(handle, GwlExStyle, style | WsExToolWindow | WsExNoActivate);

        HwndSource.FromHwnd(handle)?.AddHook(KeepAtBottomHook);
        SetWindowPos(handle, HwndBottom, 0, 0, 0, 0, SwpNoMove | SwpNoSize | SwpNoActivate);
    }

    /// <summary>
    /// Cada vez que Windows va a cambiar el orden de esta ventana (al
    /// mostrarla, al hacerle clic, al arrastrarla), la manda al fondo.
    /// </summary>
    private static IntPtr KeepAtBottomHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmWindowPosChanging && lParam != IntPtr.Zero)
        {
            var pos = Marshal.PtrToStructure<WindowPos>(lParam);
            if ((pos.Flags & SwpNoZOrder) == 0)
            {
                pos.HwndInsertAfter = HwndBottom;
                Marshal.StructureToPtr(pos, lParam, fDeleteOld: false);
            }
        }

        return IntPtr.Zero;
    }

    private void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        try
        {
            DragMove();
        }
        catch (InvalidOperationException)
        {
            // DragMove solo es válido mientras el botón sigue apretado.
            return;
        }

        Moved?.Invoke(Left, Top);
    }

    /// <summary>
    /// Aparición suave: el widget se desvanece y sube unos píxeles hasta su
    /// lugar. FillBehavior.Stop deja la propiedad en su valor real al terminar,
    /// así no queda "tomada" por la animación y arrastrar el widget sigue
    /// funcionando. En modo de bajo rendimiento aparece directamente.
    /// </summary>
    private void PlayOpenAnimation()
    {
        if (!PerformanceProfile.AnimationsEnabled)
        {
            return;
        }

        var target = Top;
        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(380))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut },
            FillBehavior = FillBehavior.Stop
        });
        BeginAnimation(TopProperty, new DoubleAnimation(target + 16, target, TimeSpan.FromMilliseconds(420))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            FillBehavior = FillBehavior.Stop
        });
    }

    /// <summary>
    /// Posición guardada (si hay) o, por defecto, arriba a la derecha del
    /// área de trabajo, un widget debajo del otro. Siempre se corrige para
    /// que quede dentro de la pantalla (por si se desconectó un monitor).
    /// </summary>
    private void ApplyPosition()
    {
        var workArea = SystemParameters.WorkArea;
        var left = _savedLeft ?? workArea.Right - ActualWidth - 48;
        // El espacio entre widgets crece con el tamaño elegido, para que en
        // "Grande" el segundo widget no se monte sobre el primero.
        var scale = (Content as WidgetViewModelBase)?.Scale ?? 1.0;
        var top = _savedTop ?? workArea.Top + 64 + _slot * 220 * scale;

        var minLeft = SystemParameters.VirtualScreenLeft;
        var minTop = SystemParameters.VirtualScreenTop;
        var maxLeft = minLeft + SystemParameters.VirtualScreenWidth - ActualWidth;
        var maxTop = minTop + SystemParameters.VirtualScreenHeight - ActualHeight;

        Left = Math.Max(minLeft, Math.Min(left, maxLeft));
        Top = Math.Max(minTop, Math.Min(top, maxTop));
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowPos
    {
        public IntPtr Hwnd;
        public IntPtr HwndInsertAfter;
        public int X;
        public int Y;
        public int Cx;
        public int Cy;
        public uint Flags;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
}
