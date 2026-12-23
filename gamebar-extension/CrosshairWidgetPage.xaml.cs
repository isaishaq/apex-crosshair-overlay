using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Gaming.XboxGameBar;
using Microsoft.Gaming.XboxGameBar.Input;
using Windows.Data.Json;
using Windows.Storage;
using Windows.System;
using Windows.UI;
using Windows.UI.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Navigation;
using Windows.UI.Xaml.Shapes;

namespace CrosshairGameBarWidget
{
    internal sealed class WidgetCrosshairModel
    {
        public string Name = "Pro Cyan (AR / SMG)";
        public bool OverlayVisible = true;
        public string ColorHex = "#00F0FF";
        public double MasterOpacity = 0.95;
        public bool ShowOutline = true;
        public double OutlineThickness = 1.0;
        public string OutlineColorHex = "#000000";
        public double OutlineOpacity = 0.85;
        public bool ShowDot = true;
        public double DotSize = 2.5;
        public bool ShowLines = true;
        public bool TStyle = false;
        public double LineLength = 7.0;
        public double LineThickness = 2.0;
        public double LineGap = 4.0;
        public double Rotation = 0.0;
        public bool ShowCircle = false;
        public double CircleRadius = 18.0;
        public double CircleThickness = 1.5;
        public int OffsetX = 0;
        public int OffsetY = 0;
    }

    public sealed partial class CrosshairWidgetPage : Page
    {
        private const string LocalSyncUrl = "http://127.0.0.1:47832/api/crosshair";
        private const string LocalCycleUrl = "http://127.0.0.1:47832/api/cycle";
        private const string CachedJsonKey = "LastSyncedCrosshairJson";

        private XboxGameBarWidget _widget;
        private XboxGameBarHotkeyWatcher _hotkeyWatcher;
        private DispatcherTimer _pollTimer;
        private HttpClient _httpClient;
        private bool _isPolling;
        private bool _studioConnected;
        private string _lastAppliedJson = "";

        private WidgetCrosshairModel _current = new WidgetCrosshairModel();
        private readonly List<WidgetCrosshairModel> _fallbackPresets;
        private int _fallbackIndex;

        public CrosshairWidgetPage()
        {
            this.InitializeComponent();
            _fallbackPresets = BuildFallbackPresets();
            _current = _fallbackPresets[0];

            _httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromMilliseconds(450)
            };

            LoadCachedSettings();
        }

        protected override async void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);

            _widget = e.Parameter as XboxGameBarWidget;
            if (_widget != null)
            {
                _widget.PinningSupported = true;
                _widget.HorizontalResizeSupported = false;
                _widget.VerticalResizeSupported = false;

                _widget.GameBarDisplayModeChanged += OnGameBarDisplayModeChanged;
                _widget.PinnedChanged += OnPinnedChanged;

                // Optional in-game preset cycle shortcut via official Game Bar hotkey watcher (Ctrl+Alt+C)
                try
                {
                    var keys = new List<VirtualKey> { VirtualKey.Control, VirtualKey.Menu, VirtualKey.C };
                    _hotkeyWatcher = XboxGameBarHotkeyWatcher.CreateWatcher(_widget, keys);
                    _hotkeyWatcher.HotkeySetStateChanged += OnHotkeySetStateChanged;
                    _hotkeyWatcher.Start();
                }
                catch
                {
                }

                UpdateChromeForDisplayMode();

                // Automatically snap widget dead-center on launch
                try
                {
                    await _widget.CenterWindowAsync();
                }
                catch
                {
                }
            }

            RenderCrosshair();

            _pollTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(300)
            };
            _pollTimer.Tick += OnPollTimerTick;
            _pollTimer.Start();
        }

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            if (_pollTimer != null)
            {
                _pollTimer.Stop();
            }
            if (_hotkeyWatcher != null)
            {
                try { _hotkeyWatcher.Stop(); } catch { }
            }
            base.OnNavigatedFrom(e);
        }

        private async void OnHotkeySetStateChanged(XboxGameBarHotkeyWatcher sender, HotkeySetStateChangedArgs args)
        {
            if (!args.HotkeySetDown) return;
            await Dispatcher.RunAsync(CoreDispatcherPriority.Normal, async () =>
            {
                await CyclePresetInternalAsync();
            });
        }

        private async void OnGameBarDisplayModeChanged(XboxGameBarWidget sender, object args)
        {
            await Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
            {
                UpdateChromeForDisplayMode();
            });
        }

        private async void OnPinnedChanged(XboxGameBarWidget sender, object args)
        {
            await Dispatcher.RunAsync(CoreDispatcherPriority.Normal, async () =>
            {
                UpdateChromeForDisplayMode();
                if (_widget != null && _widget.Pinned)
                {
                    try { await _widget.CenterWindowAsync(); } catch { }
                }
            });
        }

        private void UpdateChromeForDisplayMode()
        {
            bool isPinnedInGame = _widget != null &&
                                  _widget.GameBarDisplayMode == XboxGameBarDisplayMode.PinnedOnly;

            if (isPinnedInGame)
            {
                // Pure transparent click-through reticle over Exclusive Fullscreen game
                ForegroundChrome.Visibility = Visibility.Collapsed;
                RootGrid.Background = new SolidColorBrush(Colors.Transparent);
            }
            else
            {
                ForegroundChrome.Visibility = Visibility.Visible;
                RootGrid.Background = new SolidColorBrush(Color.FromArgb(115, 13, 17, 23));
            }
        }

        private void OnRootGridSizeChanged(object sender, SizeChangedEventArgs e)
        {
            RenderCrosshair();
        }

        private async void OnCenterClicked(object sender, RoutedEventArgs e)
        {
            if (_widget != null)
            {
                try
                {
                    await _widget.CenterWindowAsync();
                }
                catch
                {
                }
            }
        }

        private async void OnCyclePresetClicked(object sender, RoutedEventArgs e)
        {
            await CyclePresetInternalAsync();
        }

        private async Task CyclePresetInternalAsync()
        {
            if (_studioConnected)
            {
                try
                {
                    string json = await _httpClient.GetStringAsync(LocalCycleUrl + "?t=" + Environment.TickCount);
                    ApplyJsonIfValid(json, true);
                    return;
                }
                catch
                {
                    _studioConnected = false;
                }
            }

            _fallbackIndex = (_fallbackIndex + 1) % _fallbackPresets.Count;
            _current = _fallbackPresets[_fallbackIndex];
            _lastAppliedJson = "";
            SyncStatusText.Text = "Preset: " + _current.Name + " (Pin & press Win+G)";
            RenderCrosshair();
        }

        private async void OnPollTimerTick(object sender, object e)
        {
            if (_isPolling) return;
            _isPolling = true;
            try
            {
                string json = await _httpClient.GetStringAsync(LocalSyncUrl + "?t=" + Environment.TickCount);
                ApplyJsonIfValid(json, true);
            }
            catch
            {
                if (_studioConnected)
                {
                    _studioConnected = false;
                    SyncStatusText.Text = "Pin above & press Win+G (Open Studio to customize)";
                }
            }
            finally
            {
                _isPolling = false;
            }
        }

        private void LoadCachedSettings()
        {
            try
            {
                object cached = ApplicationData.Current.LocalSettings.Values[CachedJsonKey];
                string json = cached as string;
                if (!string.IsNullOrWhiteSpace(json))
                {
                    ApplyJsonIfValid(json, false);
                }
            }
            catch
            {
            }
        }

        private void ApplyJsonIfValid(string json, bool fromLiveStudio)
        {
            if (string.IsNullOrWhiteSpace(json)) return;

            if (fromLiveStudio && !_studioConnected)
            {
                _studioConnected = true;
                SyncStatusText.Text = "● Live Synced with Studio (Pin & press Win+G)";
            }

            if (string.Equals(json, _lastAppliedJson, StringComparison.Ordinal))
            {
                return;
            }

            JsonObject obj;
            if (!JsonObject.TryParse(json, out obj)) return;

            WidgetCrosshairModel parsed = new WidgetCrosshairModel
            {
                Name = GetStr(obj, "Name", "Custom Crosshair"),
                OverlayVisible = GetBool(obj, "OverlayVisible", true),
                ColorHex = GetStr(obj, "ColorHex", "#00F0FF"),
                MasterOpacity = GetNum(obj, "MasterOpacity", 0.95),
                ShowOutline = GetBool(obj, "ShowOutline", true),
                OutlineThickness = GetNum(obj, "OutlineThickness", 1.0),
                OutlineColorHex = GetStr(obj, "OutlineColorHex", "#000000"),
                OutlineOpacity = GetNum(obj, "OutlineOpacity", 0.85),
                ShowDot = GetBool(obj, "ShowDot", true),
                DotSize = GetNum(obj, "DotSize", 2.5),
                ShowLines = GetBool(obj, "ShowLines", true),
                TStyle = GetBool(obj, "TStyle", false),
                LineLength = GetNum(obj, "LineLength", 7.0),
                LineThickness = GetNum(obj, "LineThickness", 2.0),
                LineGap = GetNum(obj, "LineGap", 4.0),
                Rotation = GetNum(obj, "Rotation", 0.0),
                ShowCircle = GetBool(obj, "ShowCircle", false),
                CircleRadius = GetNum(obj, "CircleRadius", 18.0),
                CircleThickness = GetNum(obj, "CircleThickness", 1.5),
                OffsetX = (int)Math.Round(GetNum(obj, "OffsetX", 0.0)),
                OffsetY = (int)Math.Round(GetNum(obj, "OffsetY", 0.0))
            };

            _current = parsed;
            _lastAppliedJson = json;

            if (fromLiveStudio)
            {
                try
                {
                    ApplicationData.Current.LocalSettings.Values[CachedJsonKey] = json;
                }
                catch
                {
                }
            }

            RenderCrosshair();
        }

        private void RenderCrosshair()
        {
            if (ReticleCanvas == null || _current == null) return;
            ReticleCanvas.Children.Clear();

            double width = RootGrid.ActualWidth > 0 ? RootGrid.ActualWidth : 240.0;
            double height = RootGrid.ActualHeight > 0 ? RootGrid.ActualHeight : 240.0;

            double cx = Math.Round(width / 2.0) + Clamp(_current.OffsetX, -80, 80);
            double cy = Math.Round(height / 2.0) + Clamp(_current.OffsetY, -80, 80);

            Color mainCol = ParseHex(_current.ColorHex, Color.FromArgb(255, 0, 240, 255));
            double masterAlpha = Clamp(_current.MasterOpacity, 0.05, 1.0);
            SolidColorBrush mainBrush = new SolidColorBrush(Color.FromArgb(
                (byte)Math.Round(masterAlpha * 255),
                mainCol.R,
                mainCol.G,
                mainCol.B));

            Color outCol = ParseHex(_current.OutlineColorHex, Colors.Black);
            double outAlpha = Clamp(_current.OutlineOpacity * masterAlpha, 0.05, 1.0);
            SolidColorBrush outlineBrush = new SolidColorBrush(Color.FromArgb(
                (byte)Math.Round(outAlpha * 255),
                outCol.R,
                outCol.G,
                outCol.B));

            bool hasOutline = _current.ShowOutline && _current.OutlineThickness > 0.05;
            double outThick = hasOutline ? Clamp(_current.OutlineThickness, 0.5, 6.0) : 0.0;

            // 1. Outer Circle / Spread Ring
            if (_current.ShowCircle && _current.CircleRadius > 0.5 && _current.CircleThickness > 0.1)
            {
                double r = _current.CircleRadius;
                double t = _current.CircleThickness;

                if (hasOutline)
                {
                    double outerDiameter = (r * 2.0) + t + (outThick * 2.0);
                    Ellipse ringOutline = new Ellipse
                    {
                        Width = outerDiameter,
                        Height = outerDiameter,
                        Stroke = outlineBrush,
                        StrokeThickness = t + (outThick * 2.0),
                        IsHitTestVisible = false
                    };
                    Canvas.SetLeft(ringOutline, cx - (outerDiameter / 2.0));
                    Canvas.SetTop(ringOutline, cy - (outerDiameter / 2.0));
                    ReticleCanvas.Children.Add(ringOutline);
                }

                double diameter = (r * 2.0) + t;
                Ellipse ring = new Ellipse
                {
                    Width = diameter,
                    Height = diameter,
                    Stroke = mainBrush,
                    StrokeThickness = t,
                    IsHitTestVisible = false
                };
                Canvas.SetLeft(ring, cx - (diameter / 2.0));
                Canvas.SetTop(ring, cy - (diameter / 2.0));
                ReticleCanvas.Children.Add(ring);
            }

            // 2. Crosshair Lines
            if (_current.ShowLines && _current.LineLength > 0.2 && _current.LineThickness > 0.2)
            {
                Canvas linesLayer = new Canvas
                {
                    Width = width,
                    Height = height,
                    IsHitTestVisible = false
                };

                if (Math.Abs(_current.Rotation) > 0.01)
                {
                    linesLayer.RenderTransform = new RotateTransform
                    {
                        Angle = _current.Rotation,
                        CenterX = cx,
                        CenterY = cy
                    };
                }

                double len = _current.LineLength;
                double thick = _current.LineThickness;
                double gap = Math.Max(0.0, _current.LineGap);

                if (hasOutline)
                {
                    AddRect(linesLayer, cx - gap - len - outThick, cy - (thick / 2.0) - outThick, len + (outThick * 2.0), thick + (outThick * 2.0), outlineBrush);
                    AddRect(linesLayer, cx + gap - outThick, cy - (thick / 2.0) - outThick, len + (outThick * 2.0), thick + (outThick * 2.0), outlineBrush);
                    AddRect(linesLayer, cx - (thick / 2.0) - outThick, cy + gap - outThick, thick + (outThick * 2.0), len + (outThick * 2.0), outlineBrush);
                    if (!_current.TStyle)
                    {
                        AddRect(linesLayer, cx - (thick / 2.0) - outThick, cy - gap - len - outThick, thick + (outThick * 2.0), len + (outThick * 2.0), outlineBrush);
                    }
                }

                AddRect(linesLayer, cx - gap - len, cy - (thick / 2.0), len, thick, mainBrush);
                AddRect(linesLayer, cx + gap, cy - (thick / 2.0), len, thick, mainBrush);
                AddRect(linesLayer, cx - (thick / 2.0), cy + gap, thick, len, mainBrush);
                if (!_current.TStyle)
                {
                    AddRect(linesLayer, cx - (thick / 2.0), cy - gap - len, thick, len, mainBrush);
                }

                ReticleCanvas.Children.Add(linesLayer);
            }

            // 3. Center Dot
            if (_current.ShowDot && _current.DotSize > 0.2)
            {
                double d = _current.DotSize;
                if (hasOutline)
                {
                    double od = d + (outThick * 2.0);
                    Ellipse dotOutline = new Ellipse
                    {
                        Width = od,
                        Height = od,
                        Fill = outlineBrush,
                        IsHitTestVisible = false
                    };
                    Canvas.SetLeft(dotOutline, cx - (od / 2.0));
                    Canvas.SetTop(dotOutline, cy - (od / 2.0));
                    ReticleCanvas.Children.Add(dotOutline);
                }

                Ellipse dot = new Ellipse
                {
                    Width = d,
                    Height = d,
                    Fill = mainBrush,
                    IsHitTestVisible = false
                };
                Canvas.SetLeft(dot, cx - (d / 2.0));
                Canvas.SetTop(dot, cy - (d / 2.0));
                ReticleCanvas.Children.Add(dot);
            }
        }

        private static void AddRect(Canvas layer, double x, double y, double w, double h, Brush fill)
        {
            if (w <= 0 || h <= 0) return;
            Rectangle rect = new Rectangle
            {
                Width = w,
                Height = h,
                Fill = fill,
                UseLayoutRounding = true,
                IsHitTestVisible = false
            };
            Canvas.SetLeft(rect, x);
            Canvas.SetTop(rect, y);
            layer.Children.Add(rect);
        }

        private static Color ParseHex(string hex, Color fallback)
        {
            if (string.IsNullOrWhiteSpace(hex)) return fallback;
            string s = hex.Trim();
            if (s.StartsWith("#")) s = s.Substring(1);
            if (s.Length == 6)
            {
                byte r, g, b;
                if (byte.TryParse(s.Substring(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out r) &&
                    byte.TryParse(s.Substring(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out g) &&
                    byte.TryParse(s.Substring(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out b))
                {
                    return Color.FromArgb(255, r, g, b);
                }
            }
            return fallback;
        }

        private static string GetStr(JsonObject obj, string key, string fallback)
        {
            if (obj.ContainsKey(key) && obj[key].ValueType == JsonValueType.String)
            {
                return obj[key].GetString();
            }
            return fallback;
        }

        private static double GetNum(JsonObject obj, string key, double fallback)
        {
            if (obj.ContainsKey(key) && obj[key].ValueType == JsonValueType.Number)
            {
                return obj[key].GetNumber();
            }
            return fallback;
        }

        private static bool GetBool(JsonObject obj, string key, bool fallback)
        {
            if (obj.ContainsKey(key) && obj[key].ValueType == JsonValueType.Boolean)
            {
                return obj[key].GetBoolean();
            }
            return fallback;
        }

        private static double Clamp(double v, double min, double max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }

        private static List<WidgetCrosshairModel> BuildFallbackPresets()
        {
            return new List<WidgetCrosshairModel>
            {
                new WidgetCrosshairModel { Name = "Pro Cyan", ColorHex = "#00F0FF", ShowDot = true, DotSize = 2.5, ShowLines = true, LineLength = 7, LineThickness = 2, LineGap = 4 },
                new WidgetCrosshairModel { Name = "Precision Dot", ColorHex = "#00FF66", ShowDot = true, DotSize = 4.0, ShowLines = false },
                new WidgetCrosshairModel { Name = "Headshot T-Cross", ColorHex = "#FF3355", ShowDot = false, ShowLines = true, TStyle = true, LineLength = 8, LineThickness = 2, LineGap = 3.5 },
                new WidgetCrosshairModel { Name = "Shotgun Ring", ColorHex = "#FFEE00", ShowDot = true, DotSize = 3.0, ShowLines = true, LineLength = 4, LineThickness = 2, LineGap = 16, ShowCircle = true, CircleRadius = 18, CircleThickness = 1.5 },
                new WidgetCrosshairModel { Name = "Hitmarker X", ColorHex = "#FF00FF", ShowDot = false, ShowLines = true, LineLength = 6.5, LineThickness = 2, LineGap = 4, Rotation = 45 }
            };
        }
    }
}
