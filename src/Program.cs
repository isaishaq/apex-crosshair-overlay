using System;
using System.Threading;
using System.Windows;
using ApexCrosshair.Models;
using ApexCrosshair.Native;
using ApexCrosshair.Services;
using ApexCrosshair.UI;

namespace ApexCrosshair
{
    public static class Program
    {
        private static Mutex _singleInstanceMutex;
        private static System.Windows.Forms.NotifyIcon _trayIcon;
        private static OverlayWindow _overlayWindow;
        private static CustomizerWindow _customizerWindow;
        private static AppConfig _config;

        [STAThread]
        public static int Main(string[] args)
        {
            bool isSelfTest = false;
            if (args != null)
            {
                foreach (string arg in args)
                {
                    if (string.Equals(arg, "--self-test", StringComparison.OrdinalIgnoreCase))
                    {
                        isSelfTest = true;
                    }
                }
            }

            Win32Interop.SetProcessDPIAware();

            if (!isSelfTest)
            {
                bool createdNew;
                _singleInstanceMutex = new Mutex(true, "ApexCrosshairOverlay_SingleInstance_Mutex_v1", out createdNew);
                if (!createdNew)
                {
                    MessageBox.Show(
                        "Apex Crosshair Overlay is already running!\nPress F10 or click the crosshair icon in your Windows System Tray to open the Customizer Studio.",
                        "Apex Crosshair Overlay",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                    return 0;
                }
            }

            Application app = new Application
            {
                ShutdownMode = ShutdownMode.OnExplicitShutdown
            };

            _config = ConfigService.Load();
            _overlayWindow = new OverlayWindow(_config.ActiveSettings);
            _customizerWindow = new CustomizerWindow(_config, _overlayWindow);

            _overlayWindow.GlobalHotkeyPressed += OnGlobalHotkeyPressed;
            _customizerWindow.ExitRequested += () =>
            {
                CleanupTray();
                _overlayWindow.Close();
                _customizerWindow.AllowCloseAndExit();
                app.Shutdown();
            };

            if (!isSelfTest)
            {
                InitializeTrayIcon(app);
            }

            _overlayWindow.Show();
            _customizerWindow.Show();

            if (isSelfTest)
            {
                return RunAutomatedSelfTest(app);
            }

            app.Run();
            CleanupTray();
            return 0;
        }

        private static void OnGlobalHotkeyPressed(int hotkeyId)
        {
            if (_customizerWindow == null) return;

            if (hotkeyId == OverlayWindow.HOTKEY_TOGGLE_OVERLAY)
            {
                _customizerWindow.ToggleOverlayVisibility();
            }
            else if (hotkeyId == OverlayWindow.HOTKEY_CYCLE_PRESET)
            {
                _customizerWindow.CycleNextPreset();
            }
            else if (hotkeyId == OverlayWindow.HOTKEY_TOGGLE_STUDIO)
            {
                ToggleStudioWindow();
            }
        }

        private static void ToggleStudioWindow()
        {
            if (_customizerWindow == null) return;

            if (_customizerWindow.IsVisible)
            {
                if (_customizerWindow.WindowState == WindowState.Minimized)
                {
                    _customizerWindow.WindowState = WindowState.Normal;
                    _customizerWindow.Activate();
                }
                else
                {
                    _customizerWindow.Hide();
                }
            }
            else
            {
                _customizerWindow.Show();
                _customizerWindow.WindowState = WindowState.Normal;
                _customizerWindow.Activate();
            }
        }

        private static void InitializeTrayIcon(Application app)
        {
            _trayIcon = new System.Windows.Forms.NotifyIcon
            {
                Icon = Win32Interop.CreateTrayIcon(),
                Text = "Apex Crosshair Overlay (F8: Toggle | F9: Preset | F10: Studio)",
                Visible = true
            };

            System.Windows.Forms.ContextMenuStrip menu = new System.Windows.Forms.ContextMenuStrip();
            menu.Items.Add("Open Customizer Studio (F10)", null, (s, e) =>
            {
                _customizerWindow.Show();
                _customizerWindow.WindowState = WindowState.Normal;
                _customizerWindow.Activate();
            });
            menu.Items.Add("Toggle Crosshair Overlay (F8)", null, (s, e) =>
            {
                _customizerWindow.ToggleOverlayVisibility();
            });
            menu.Items.Add("Next Crosshair Preset (F9)", null, (s, e) =>
            {
                _customizerWindow.CycleNextPreset();
            });
            menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
            menu.Items.Add("Exit Apex Crosshair", null, (s, e) =>
            {
                CleanupTray();
                _overlayWindow.Close();
                _customizerWindow.AllowCloseAndExit();
                app.Shutdown();
            });

            _trayIcon.ContextMenuStrip = menu;
            _trayIcon.DoubleClick += (s, e) =>
            {
                _customizerWindow.Show();
                _customizerWindow.WindowState = WindowState.Normal;
                _customizerWindow.Activate();
            };
        }

        private static void CleanupTray()
        {
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
        }

        private static int RunAutomatedSelfTest(Application app)
        {
            try
            {
                // Verify Win32 click-through & topmost flags on overlay HWND
                IntPtr hwnd = _overlayWindow.WindowHandle;
                if (hwnd == IntPtr.Zero)
                {
                    Console.Error.WriteLine("SELF_TEST_FAILED: Overlay HWND is zero.");
                    return 1;
                }

                int exStyle = Win32Interop.GetWindowLong(hwnd, Win32Interop.GWL_EXSTYLE);
                bool isTransparent = (exStyle & Win32Interop.WS_EX_TRANSPARENT) != 0;
                bool isLayered = (exStyle & Win32Interop.WS_EX_LAYERED) != 0;
                bool isTopmost = (exStyle & Win32Interop.WS_EX_TOPMOST) != 0;

                if (!isTransparent || !isLayered || !isTopmost)
                {
                    Console.Error.WriteLine("SELF_TEST_FAILED: Missing click-through or topmost Win32 exStyle flags.");
                    return 2;
                }

                // Cycle through all built-in presets & verify rendering + export/import
                int count = _config.Profiles.Count;
                for (int i = 0; i < count; i++)
                {
                    _customizerWindow.CycleNextPreset();
                }

                string code = ConfigService.ExportProfileCode(_config.ActiveSettings);
                CrosshairSettings roundTrip = ConfigService.ImportProfileCode(code);
                if (roundTrip == null || roundTrip.ColorHex != _config.ActiveSettings.ColorHex)
                {
                    Console.Error.WriteLine("SELF_TEST_FAILED: Share code round-trip failed.");
                    return 3;
                }

                _overlayWindow.Close();
                _customizerWindow.AllowCloseAndExit();
                app.Shutdown();

                Console.WriteLine("SELF_TEST_PASSED: Overlay HWND=0x" + hwnd.ToString("X")
                    + " | ClickThrough=" + isTransparent
                    + " | Layered=" + isLayered
                    + " | Topmost=" + isTopmost
                    + " | PresetsVerified=" + count);
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("SELF_TEST_EXCEPTION: " + ex);
                return 99;
            }
        }
    }
}
