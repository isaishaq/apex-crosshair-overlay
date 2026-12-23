using System;
using System.IO;
using System.Threading;
using System.Windows;
using CrosshairStudio.Models;
using CrosshairStudio.Native;
using CrosshairStudio.Services;
using CrosshairStudio.UI;

namespace CrosshairStudio
{
    public static class Program
    {
        private static Mutex _singleInstanceMutex;
        private static System.Windows.Forms.NotifyIcon _trayIcon;
        private static OverlayWindow _overlayWindow;
        private static CustomizerWindow _customizerWindow;
        private static AppConfig _config;
        private static GameBarSyncServer _syncServer;

        [STAThread]
        public static int Main(string[] args)
        {
            bool isSelfTest = false;
            string reportPath = null;

            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (string.Equals(args[i], "--self-test", StringComparison.OrdinalIgnoreCase))
                    {
                        isSelfTest = true;
                    }
                    else if (string.Equals(args[i], "--report", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    {
                        reportPath = args[i + 1];
                    }
                }
            }

            Win32Interop.SetProcessDPIAware();

            if (!isSelfTest)
            {
                bool createdNew;
                _singleInstanceMutex = new Mutex(true, "CrosshairOverlayStudio_SingleInstance_v1", out createdNew);
                if (!createdNew)
                {
                    MessageBox.Show(
                        "Crosshair Overlay Studio is already running!\nPress F10 or click the crosshair icon in your Windows System Tray to open the Customizer Studio.",
                        "Crosshair Overlay Studio",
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
                _syncServer = new GameBarSyncServer(
                    () => _config.ActiveSettings,
                    () => app.Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (_customizerWindow != null) _customizerWindow.CycleNextPreset();
                    })));
                _syncServer.Start();
                InitializeTrayIcon(app);
            }

            _overlayWindow.Show();
            _customizerWindow.Show();

            if (isSelfTest)
            {
                return RunAutomatedSelfTest(app, reportPath);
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
                Text = "Crosshair Overlay Studio (F8: Toggle | F9: Preset | F10: Studio)",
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
            menu.Items.Add("Re-Sync Overlay Topmost", null, (s, e) =>
            {
                _overlayWindow.ResyncTopmostOnce();
            });
            menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
            menu.Items.Add("Exit Crosshair Studio", null, (s, e) =>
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
            if (_syncServer != null)
            {
                _syncServer.Dispose();
                _syncServer = null;
            }
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
        }

        private static int RunAutomatedSelfTest(Application app, string reportPath)
        {
            try
            {
                IntPtr hwnd = _overlayWindow.WindowHandle;
                if (hwnd == IntPtr.Zero)
                {
                    return 1;
                }

                int exStyle = Win32Interop.GetWindowLong(hwnd, Win32Interop.GWL_EXSTYLE);
                bool isTransparent = (exStyle & Win32Interop.WS_EX_TRANSPARENT) != 0;
                bool isLayered = (exStyle & Win32Interop.WS_EX_LAYERED) != 0;
                bool isTopmost = (exStyle & Win32Interop.WS_EX_TOPMOST) != 0;
                bool isNoActivate = (exStyle & Win32Interop.WS_EX_NOACTIVATE) != 0;

                if (!isTransparent || !isLayered || !isTopmost || !isNoActivate)
                {
                    return 2;
                }

                // Verify micro-window bounds (must never be fullscreen or large ESP viewport size)
                double defaultWidth = _overlayWindow.Width;
                double defaultHeight = _overlayWindow.Height;
                if (defaultWidth > 240 || defaultHeight > 240 || defaultWidth < 32)
                {
                    return 3;
                }

                int count = _config.Profiles.Count;
                double maxObservedDiameter = defaultWidth;
                for (int i = 0; i < count; i++)
                {
                    _customizerWindow.CycleNextPreset();
                    maxObservedDiameter = Math.Max(maxObservedDiameter, _overlayWindow.Width);
                }

                if (maxObservedDiameter > 240)
                {
                    return 4;
                }

                string code = ConfigService.ExportProfileCode(_config.ActiveSettings);
                CrosshairSettings roundTrip = ConfigService.ImportProfileCode(code);
                if (roundTrip == null || roundTrip.ColorHex != _config.ActiveSettings.ColorHex)
                {
                    return 5;
                }

                if (!string.IsNullOrWhiteSpace(reportPath))
                {
                    string summary = string.Format(
                        "SELF_TEST_PASSED\nOverlayTitle={0}\nDefaultFootprint={1}x{2}\nMaxPresetFootprint={3}x{3}\nClickThrough={4}\nLayered={5}\nTopmost={6}\nNoActivate={7}\nPresetsTested={8}",
                        _overlayWindow.Title,
                        defaultWidth,
                        defaultHeight,
                        maxObservedDiameter,
                        isTransparent,
                        isLayered,
                        isTopmost,
                        isNoActivate,
                        count);
                    File.WriteAllText(reportPath, summary);
                }

                _overlayWindow.Close();
                _customizerWindow.AllowCloseAndExit();
                app.Shutdown();
                return 0;
            }
            catch
            {
                return 99;
            }
        }
    }
}
