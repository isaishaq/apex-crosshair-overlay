using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using ApexCrosshair.Models;
using ApexCrosshair.Native;
using ApexCrosshair.Rendering;

namespace ApexCrosshair.UI
{
    public class OverlayWindow : Window
    {
        private const double OverlayCanvasSize = 320.0;

        private readonly Canvas _canvas;
        private readonly DispatcherTimer _topmostTimer;
        private CrosshairSettings _settings;
        private IntPtr _hwnd = IntPtr.Zero;
        private HwndSource _hwndSource;

        public event Action<int> GlobalHotkeyPressed;

        public const int HOTKEY_TOGGLE_OVERLAY = 9001;
        public const int HOTKEY_CYCLE_PRESET = 9002;
        public const int HOTKEY_TOGGLE_STUDIO = 9003;

        public IntPtr WindowHandle
        {
            get { return _hwnd; }
        }

        public OverlayWindow(CrosshairSettings initialSettings)
        {
            _settings = initialSettings ?? new CrosshairSettings();

            Title = "ApexCrosshairOverlay";
            Width = OverlayCanvasSize;
            Height = OverlayCanvasSize;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            Focusable = false;
            IsHitTestVisible = false;
            SnapsToDevicePixels = true;
            UseLayoutRounding = true;

            _canvas = new Canvas
            {
                Width = OverlayCanvasSize,
                Height = OverlayCanvasSize,
                Background = Brushes.Transparent,
                IsHitTestVisible = false,
                SnapsToDevicePixels = true
            };

            Content = _canvas;

            _topmostTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1.5)
            };
            _topmostTimer.Tick += OnTopmostTimerTick;
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);

            _hwnd = new WindowInteropHelper(this).Handle;
            Win32Interop.MakeClickThroughOverlay(_hwnd);

            _hwndSource = HwndSource.FromHwnd(_hwnd);
            if (_hwndSource != null)
            {
                _hwndSource.AddHook(WndProc);
            }

            RegisterGlobalHotkeys();
            ApplySettings(_settings);
            _topmostTimer.Start();
        }

        private void RegisterGlobalHotkeys()
        {
            if (_hwnd == IntPtr.Zero) return;

            // Primary single-key hotkeys (F8, F9, F10) + Ctrl+Shift fallbacks if a key is taken
            if (!Win32Interop.RegisterHotKey(_hwnd, HOTKEY_TOGGLE_OVERLAY, Win32Interop.MOD_NONE, Win32Interop.VK_F8))
            {
                Win32Interop.RegisterHotKey(_hwnd, HOTKEY_TOGGLE_OVERLAY, Win32Interop.MOD_CONTROL | Win32Interop.MOD_SHIFT, 0x58); // Ctrl+Shift+X
            }
            if (!Win32Interop.RegisterHotKey(_hwnd, HOTKEY_CYCLE_PRESET, Win32Interop.MOD_NONE, Win32Interop.VK_F9))
            {
                Win32Interop.RegisterHotKey(_hwnd, HOTKEY_CYCLE_PRESET, Win32Interop.MOD_CONTROL | Win32Interop.MOD_SHIFT, 0x43); // Ctrl+Shift+C
            }
            if (!Win32Interop.RegisterHotKey(_hwnd, HOTKEY_TOGGLE_STUDIO, Win32Interop.MOD_NONE, Win32Interop.VK_F10))
            {
                Win32Interop.RegisterHotKey(_hwnd, HOTKEY_TOGGLE_STUDIO, Win32Interop.MOD_CONTROL | Win32Interop.MOD_SHIFT, 0x4F); // Ctrl+Shift+O
            }
        }

        public void UnregisterGlobalHotkeys()
        {
            if (_hwnd == IntPtr.Zero) return;
            Win32Interop.UnregisterHotKey(_hwnd, HOTKEY_TOGGLE_OVERLAY);
            Win32Interop.UnregisterHotKey(_hwnd, HOTKEY_CYCLE_PRESET);
            Win32Interop.UnregisterHotKey(_hwnd, HOTKEY_TOGGLE_STUDIO);
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == Win32Interop.WM_HOTKEY)
            {
                int id = wParam.ToInt32();
                Action<int> handler = GlobalHotkeyPressed;
                if (handler != null)
                {
                    handler(id);
                }
                handled = true;
            }
            return IntPtr.Zero;
        }

        private void OnTopmostTimerTick(object sender, EventArgs e)
        {
            if (_settings != null && _settings.OverlayVisible && _settings.AlwaysReinforceTopmost && _hwnd != IntPtr.Zero)
            {
                Win32Interop.ForceTopmost(_hwnd);
            }
        }

        public static List<System.Windows.Forms.Screen> GetOrderedScreens()
        {
            List<System.Windows.Forms.Screen> ordered = new List<System.Windows.Forms.Screen>();
            System.Windows.Forms.Screen primary = System.Windows.Forms.Screen.PrimaryScreen;
            if (primary != null)
            {
                ordered.Add(primary);
            }

            foreach (System.Windows.Forms.Screen s in System.Windows.Forms.Screen.AllScreens)
            {
                if (primary == null || s.DeviceName != primary.DeviceName)
                {
                    ordered.Add(s);
                }
            }
            return ordered;
        }

        public void ApplySettings(CrosshairSettings settings)
        {
            if (settings == null) return;
            _settings = settings;

            if (!_settings.OverlayVisible)
            {
                _canvas.Visibility = Visibility.Hidden;
                return;
            }

            _canvas.Visibility = Visibility.Visible;
            PositionOnScreen(_settings);
            CrosshairRenderer.Render(_canvas, _settings);

            if (_hwnd != IntPtr.Zero)
            {
                Win32Interop.MakeClickThroughOverlay(_hwnd);
            }
        }

        public void PositionOnScreen(CrosshairSettings settings)
        {
            List<System.Windows.Forms.Screen> screens = GetOrderedScreens();
            if (screens.Count == 0) return;

            int idx = settings.MonitorIndex;
            if (idx < 0 || idx >= screens.Count) idx = 0;

            System.Windows.Forms.Screen target = screens[idx];
            double physCenterX = target.Bounds.Left + (target.Bounds.Width / 2.0) + settings.OffsetX;
            double physCenterY = target.Bounds.Top + (target.Bounds.Height / 2.0) + settings.OffsetY;

            double dipX = physCenterX;
            double dipY = physCenterY;

            PresentationSource source = PresentationSource.FromVisual(this);
            if (source != null && source.CompositionTarget != null)
            {
                Point transformed = source.CompositionTarget.TransformFromDevice.Transform(new Point(physCenterX, physCenterY));
                dipX = transformed.X;
                dipY = transformed.Y;
            }

            Left = Math.Round(dipX - (Width / 2.0));
            Top = Math.Round(dipY - (Height / 2.0));
        }

        protected override void OnClosed(EventArgs e)
        {
            _topmostTimer.Stop();
            UnregisterGlobalHotkeys();
            if (_hwndSource != null)
            {
                _hwndSource.RemoveHook(WndProc);
            }
            base.OnClosed(e);
        }
    }
}
