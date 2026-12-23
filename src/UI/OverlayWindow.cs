using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;
using CrosshairStudio.Models;
using CrosshairStudio.Native;
using CrosshairStudio.Rendering;

namespace CrosshairStudio.UI
{
    public class OverlayWindow : Window
    {
        private readonly Canvas _canvas;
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
            double initialSize = _settings.CalculateRequiredOverlayDiameter();

            // Game-agnostic utility title & shrink-wrapped micro-window bounds
            // (avoids fullscreen/viewport ESP overlay heuristics)
            Title = "CrosshairReticleWidget";
            Width = initialSize;
            Height = initialSize;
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
                Width = initialSize,
                Height = initialSize,
                Background = Brushes.Transparent,
                IsHitTestVisible = false,
                SnapsToDevicePixels = true
            };

            Content = _canvas;

            // Event-driven display change listener instead of continuous background SetWindowPos timer loops
            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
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
        }

        private void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (_settings != null)
                {
                    ApplySettings(_settings);
                }
            }));
        }

        private void RegisterGlobalHotkeys()
        {
            if (_hwnd == IntPtr.Zero) return;

            // Standard OS RegisterHotKey shortcut API (no low-level global input hooks)
            if (!Win32Interop.RegisterHotKey(_hwnd, HOTKEY_TOGGLE_OVERLAY, Win32Interop.MOD_NONE, Win32Interop.VK_F8))
            {
                Win32Interop.RegisterHotKey(_hwnd, HOTKEY_TOGGLE_OVERLAY, Win32Interop.MOD_CONTROL | Win32Interop.MOD_SHIFT, 0x58);
            }
            if (!Win32Interop.RegisterHotKey(_hwnd, HOTKEY_CYCLE_PRESET, Win32Interop.MOD_NONE, Win32Interop.VK_F9))
            {
                Win32Interop.RegisterHotKey(_hwnd, HOTKEY_CYCLE_PRESET, Win32Interop.MOD_CONTROL | Win32Interop.MOD_SHIFT, 0x43);
            }
            if (!Win32Interop.RegisterHotKey(_hwnd, HOTKEY_TOGGLE_STUDIO, Win32Interop.MOD_NONE, Win32Interop.VK_F10))
            {
                Win32Interop.RegisterHotKey(_hwnd, HOTKEY_TOGGLE_STUDIO, Win32Interop.MOD_CONTROL | Win32Interop.MOD_SHIFT, 0x4F);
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

            // Dynamically shrink-wrap window strictly around the reticle bounds
            double tightDiameter = _settings.CalculateRequiredOverlayDiameter();
            if (Math.Abs(Width - tightDiameter) > 0.5 || Math.Abs(Height - tightDiameter) > 0.5)
            {
                Width = tightDiameter;
                Height = tightDiameter;
                _canvas.Width = tightDiameter;
                _canvas.Height = tightDiameter;
            }

            _canvas.Visibility = Visibility.Visible;
            PositionOnScreen(_settings);
            CrosshairRenderer.Render(_canvas, _settings);

            if (_hwnd != IntPtr.Zero)
            {
                Win32Interop.MakeClickThroughOverlay(_hwnd);
            }
        }

        public void ResyncTopmostOnce()
        {
            if (_hwnd != IntPtr.Zero && _settings != null && _settings.OverlayVisible)
            {
                PositionOnScreen(_settings);
                Win32Interop.ForceTopmost(_hwnd);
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
            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            UnregisterGlobalHotkeys();
            if (_hwndSource != null)
            {
                _hwndSource.RemoveHook(WndProc);
            }
            base.OnClosed(e);
        }
    }
}
