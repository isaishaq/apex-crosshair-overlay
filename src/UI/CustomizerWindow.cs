using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using CrosshairStudio.Models;
using CrosshairStudio.Rendering;
using CrosshairStudio.Services;

namespace CrosshairStudio.UI
{
    public class CustomizerWindow : Window
    {
        private readonly AppConfig _config;
        private readonly OverlayWindow _overlay;
        private bool _isUpdatingUi;
        private bool _allowRealClose;

        public event Action ExitRequested;

        // Palette brushes
        private static readonly Brush BgMain = BrushFromHex("#0D1117");
        private static readonly Brush BgCard = BrushFromHex("#161B22");
        private static readonly Brush BgInput = BrushFromHex("#090D12");
        private static readonly Brush BorderSubtle = BrushFromHex("#262C36");
        private static readonly Brush AccentRed = BrushFromHex("#FF4655");
        private static readonly Brush AccentCyan = BrushFromHex("#00F0FF");
        private static readonly Brush AccentGreen = BrushFromHex("#00E676");
        private static readonly Brush TextPrimary = BrushFromHex("#F0F6FC");
        private static readonly Brush TextMuted = BrushFromHex("#8B949E");

        // Header & status UI
        private Border _statusBadge;
        private TextBlock _statusBadgeText;
        private Button _toggleOverlayBtn;

        // Preview UI
        private Border _previewBackdrop;
        private Canvas _previewCanvas;
        private TextBlock _statusFeedbackText;

        // Profiles UI
        private ComboBox _profileCombo;
        private TextBox _profileNameBox;

        // Color & Opacity UI
        private TextBox _colorHexBox;
        private Border _colorPreviewChip;
        private Slider _redSlider;
        private TextBlock _redValText;
        private Slider _greenSlider;
        private TextBlock _greenValText;
        private Slider _blueSlider;
        private TextBlock _blueValText;
        private Slider _opacitySlider;
        private TextBlock _opacityValText;

        // Lines UI
        private CheckBox _showLinesCheck;
        private CheckBox _tStyleCheck;
        private Slider _lineLengthSlider;
        private TextBlock _lineLengthVal;
        private Slider _lineThickSlider;
        private TextBlock _lineThickVal;
        private Slider _lineGapSlider;
        private TextBlock _lineGapVal;
        private Slider _rotationSlider;
        private TextBlock _rotationVal;

        // Dot UI
        private CheckBox _showDotCheck;
        private Slider _dotSizeSlider;
        private TextBlock _dotSizeVal;

        // Circle UI
        private CheckBox _showCircleCheck;
        private Slider _circleRadiusSlider;
        private TextBlock _circleRadiusVal;
        private Slider _circleThickSlider;
        private TextBlock _circleThickVal;

        // Outline UI
        private CheckBox _showOutlineCheck;
        private Slider _outlineThickSlider;
        private TextBlock _outlineThickVal;
        private Slider _outlineOpacitySlider;
        private TextBlock _outlineOpacityVal;
        private TextBox _outlineHexBox;

        // Display & Position UI
        private ComboBox _monitorCombo;
        private Slider _offsetXSlider;
        private TextBlock _offsetXVal;
        private Slider _offsetYSlider;
        private TextBlock _offsetYVal;
        private TextBlock _footprintInfoText;

        public CustomizerWindow(AppConfig config, OverlayWindow overlay)
        {
            _config = config;
            _overlay = overlay;

            Title = "Crosshair Overlay Studio";
            Width = 980;
            Height = 760;
            MinWidth = 880;
            MinHeight = 620;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = BgMain;
            Foreground = TextPrimary;
            FontFamily = new FontFamily("Segoe UI");
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;

            BuildLayout();
            PopulateMonitors();
            PopulateProfiles();
            SyncControlsFromSettings();
        }

        public void AllowCloseAndExit()
        {
            _allowRealClose = true;
            Close();
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if (!_allowRealClose)
            {
                // Keep overlay running in system tray when user clicks X
                e.Cancel = true;
                Hide();
                return;
            }
            base.OnClosing(e);
        }

        private void BuildLayout()
        {
            Grid root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Header
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Game mode banner
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Body

            // 1. Header Bar
            Border headerBorder = new Border
            {
                Background = BgCard,
                BorderBrush = BorderSubtle,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(20, 14, 20, 14)
            };

            Grid headerGrid = new Grid();
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel brandStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Border accentBar = new Border
            {
                Width = 5,
                Height = 26,
                Background = AccentRed,
                CornerRadius = new CornerRadius(2),
                Margin = new Thickness(0, 0, 12, 0)
            };
            brandStack.Children.Add(accentBar);

            StackPanel titleTextStack = new StackPanel();
            titleTextStack.Children.Add(new TextBlock
            {
                Text = "CROSSHAIR // OVERLAY STUDIO",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = TextPrimary
            });
            titleTextStack.Children.Add(new TextBlock
            {
                Text = "External shrink-wrapped desktop reticle widget (zero hooks / zero memory access)",
                FontSize = 11.5,
                Foreground = TextMuted
            });
            brandStack.Children.Add(titleTextStack);

            _statusBadgeText = new TextBlock
            {
                Text = "OVERLAY ACTIVE",
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex("#052916")
            };
            _statusBadge = new Border
            {
                Background = AccentGreen,
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(10, 3, 10, 3),
                Margin = new Thickness(16, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = _statusBadgeText
            };
            brandStack.Children.Add(_statusBadge);
            Grid.SetColumn(brandStack, 0);
            headerGrid.Children.Add(brandStack);

            StackPanel headerActions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _toggleOverlayBtn = CreateStyledButton("Hide Overlay (F8)", AccentRed, Brushes.White, true);
            _toggleOverlayBtn.Margin = new Thickness(0, 0, 10, 0);
            _toggleOverlayBtn.Click += (s, e) => ToggleOverlayVisibility();
            headerActions.Children.Add(_toggleOverlayBtn);

            Button hideTrayBtn = CreateStyledButton("Minimize to Tray (F10)", BgInput, TextPrimary, false);
            hideTrayBtn.Margin = new Thickness(0, 0, 8, 0);
            hideTrayBtn.Click += (s, e) => Hide();
            headerActions.Children.Add(hideTrayBtn);

            Button exitAppBtn = CreateStyledButton("Exit", BgInput, TextMuted, false);
            exitAppBtn.Click += (s, e) =>
            {
                Action handler = ExitRequested;
                if (handler != null) handler();
            };
            headerActions.Children.Add(exitAppBtn);

            Grid.SetColumn(headerActions, 1);
            headerGrid.Children.Add(headerActions);
            headerBorder.Child = headerGrid;
            Grid.SetRow(headerBorder, 0);
            root.Children.Add(headerBorder);

            // 2. Apex Legends Tip Banner
            Border tipBanner = new Border
            {
                Background = BrushFromHex("#121D2B"),
                BorderBrush = BrushFromHex("#1E334A"),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(20, 7, 20, 7)
            };
            TextBlock tipText = new TextBlock
            {
                Text = "Anti-Cheat Safe Mode: Set game Display Mode to Borderless Window. Uses a tiny shrink-wrapped desktop widget with zero DLL/DirectX hooks, zero process/memory handles, zero low-level input hooks, and zero background z-order polling.",
                FontSize = 11.5,
                Foreground = BrushFromHex("#79C0FF"),
                TextWrapping = TextWrapping.Wrap
            };
            tipBanner.Child = tipText;
            Grid.SetRow(tipBanner, 1);
            root.Children.Add(tipBanner);

            // 3. Main Two-Column Body
            Grid bodyGrid = new Grid { Margin = new Thickness(16) };
            bodyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(320) });
            bodyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            bodyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Left Column: Sticky Live Preview + Profiles + Hotkeys
            ScrollViewer leftScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };
            StackPanel leftCol = new StackPanel();
            leftCol.Children.Add(BuildPreviewCard());
            leftCol.Children.Add(BuildExclusiveFullscreenCard());
            leftCol.Children.Add(BuildProfilesCard());
            leftCol.Children.Add(BuildHotkeysCard());
            leftScroll.Content = leftCol;
            Grid.SetColumn(leftScroll, 0);
            bodyGrid.Children.Add(leftScroll);

            // Right Column: Scrollable Customization Controls
            ScrollViewer rightScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(0, 0, 6, 0)
            };
            StackPanel rightCol = new StackPanel();
            rightCol.Children.Add(BuildColorCard());
            rightCol.Children.Add(BuildLinesCard());
            rightCol.Children.Add(BuildDotAndCircleGrid());
            rightCol.Children.Add(BuildOutlineCard());
            rightCol.Children.Add(BuildPositionCard());
            rightScroll.Content = rightCol;
            Grid.SetColumn(rightScroll, 2);
            bodyGrid.Children.Add(rightScroll);

            Grid.SetRow(bodyGrid, 2);
            root.Children.Add(bodyGrid);

            Content = root;
        }

        private UIElement BuildPreviewCard()
        {
            StackPanel cardContent = new StackPanel();
            cardContent.Children.Add(CreateSectionHeader("LIVE RETICLE PREVIEW", "1:1 pixel match with your live screen overlay"));

            _previewBackdrop = new Border
            {
                Height = 190,
                CornerRadius = new CornerRadius(6),
                BorderBrush = BorderSubtle,
                BorderThickness = new Thickness(1),
                Background = CreatePreviewGradient("#181D26", "#0D1017"),
                Margin = new Thickness(0, 8, 0, 8),
                ClipToBounds = true
            };

            Grid previewHost = new Grid();

            // Subtle alignment guide ticks on outer frame
            Line hGuideLeft = new Line { X1 = 0, Y1 = 95, X2 = 30, Y2 = 95, Stroke = BrushFromHex("#30FFFFFF"), StrokeThickness = 1 };
            Line hGuideRight = new Line { X1 = 250, Y1 = 95, X2 = 280, Y2 = 95, Stroke = BrushFromHex("#30FFFFFF"), StrokeThickness = 1 };
            Line vGuideTop = new Line { X1 = 140, Y1 = 0, X2 = 140, Y2 = 25, Stroke = BrushFromHex("#30FFFFFF"), StrokeThickness = 1 };
            Line vGuideBottom = new Line { X1 = 140, Y1 = 165, X2 = 140, Y2 = 190, Stroke = BrushFromHex("#30FFFFFF"), StrokeThickness = 1 };
            previewHost.Children.Add(hGuideLeft);
            previewHost.Children.Add(hGuideRight);
            previewHost.Children.Add(vGuideTop);
            previewHost.Children.Add(vGuideBottom);

            _previewCanvas = new Canvas
            {
                Width = 280,
                Height = 190,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            previewHost.Children.Add(_previewCanvas);
            _previewBackdrop.Child = previewHost;
            cardContent.Children.Add(_previewBackdrop);

            // Map contrast test backdrop switcher
            cardContent.Children.Add(new TextBlock
            {
                Text = "Test Map Lighting Contrast:",
                FontSize = 11,
                Foreground = TextMuted,
                Margin = new Thickness(0, 0, 0, 4)
            });

            UniformGrid bgButtons = new UniformGrid { Columns = 4 };
            bgButtons.Children.Add(CreateBackdropButton("Dark", "#1C222D", "#0E1117"));
            bgButtons.Children.Add(CreateBackdropButton("Snow", "#E6EEF8", "#B9CBE0"));
            bgButtons.Children.Add(CreateBackdropButton("Sky", "#6BB5E8", "#3B7CB0"));
            bgButtons.Children.Add(CreateBackdropButton("Foliage", "#3D5E38", "#233B20"));
            cardContent.Children.Add(bgButtons);

            return WrapCard(cardContent);
        }

        private Button CreateBackdropButton(string label, string topHex, string bottomHex)
        {
            Button btn = CreateStyledButton(label, BgInput, TextPrimary, false);
            btn.FontSize = 11;
            btn.Padding = new Thickness(4, 4, 4, 4);
            btn.Margin = new Thickness(2);
            btn.Click += (s, e) =>
            {
                _previewBackdrop.Background = CreatePreviewGradient(topHex, bottomHex);
            };
            return btn;
        }

        private UIElement BuildExclusiveFullscreenCard()
        {
            StackPanel sp = new StackPanel();
            sp.Children.Add(CreateSectionHeader("EXCLUSIVE FULLSCREEN (GAME BAR)", "Like Crosshair X: renders inside Exclusive Fullscreen via Win+G"));

            TextBlock steps = new TextBlock
            {
                Text = "1. Click 'Install Extension' once.\n2. Press Win + G in-game, open 'Crosshair Studio' & click Pin.\n3. Live-syncs automatically with all sliders in this Studio!",
                FontSize = 11,
                Foreground = TextMuted,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 6, 0, 8)
            };
            sp.Children.Add(steps);

            Grid btnRow = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            btnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            btnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            btnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Button installBtn = CreateStyledButton("Install Extension", AccentRed, Brushes.White, true);
            installBtn.FontSize = 11;
            installBtn.Padding = new Thickness(6, 5, 6, 5);
            installBtn.Click += (s, e) => LaunchFullscreenExtensionInstaller();
            Grid.SetColumn(installBtn, 0);
            btnRow.Children.Add(installBtn);

            Button openGameBarBtn = CreateStyledButton("Open Widget (Win+G)", BgInput, AccentCyan, false);
            openGameBarBtn.FontSize = 11;
            openGameBarBtn.Padding = new Thickness(6, 5, 6, 5);
            openGameBarBtn.Click += (s, e) => OpenGameBarWidgetUri();
            Grid.SetColumn(openGameBarBtn, 2);
            btnRow.Children.Add(openGameBarBtn);

            sp.Children.Add(btnRow);

            TextBlock syncBadge = new TextBlock
            {
                Text = "● Live Sync Server Active (127.0.0.1:47832)",
                FontSize = 10.5,
                Foreground = AccentGreen
            };
            sp.Children.Add(syncBadge);

            return WrapCard(sp);
        }

        private void LaunchFullscreenExtensionInstaller()
        {
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string[] candidates = new[]
                {
                    System.IO.Path.Combine(baseDir, "install-fullscreen-extension.ps1"),
                    System.IO.Path.Combine(baseDir, "..", "install-fullscreen-extension.ps1"),
                    System.IO.Path.Combine(baseDir, "gamebar-extension", "install-fullscreen-extension.ps1")
                };

                string scriptPath = null;
                foreach (string c in candidates)
                {
                    if (System.IO.File.Exists(c))
                    {
                        scriptPath = System.IO.Path.GetFullPath(c);
                        break;
                    }
                }

                if (scriptPath == null)
                {
                    ShowFeedback("Installer script install-fullscreen-extension.ps1 not found.", true);
                    return;
                }

                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-NoProfile -ExecutionPolicy Bypass -File \"" + scriptPath + "\"",
                    UseShellExecute = true
                };
                Process.Start(psi);
                ShowFeedback("Launched Xbox Game Bar Extension installer...", false);
            }
            catch (Exception ex)
            {
                ShowFeedback("Could not launch installer: " + ex.Message, true);
            }
        }

        private void OpenGameBarWidgetUri()
        {
            try
            {
                // Activate our Xbox Game Bar widget directly via official ms-gamebarwidget protocol
                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = "ms-gamebar://",
                    UseShellExecute = true
                };
                Process.Start(psi);
                ShowFeedback("Opened Xbox Game Bar! Select 'Crosshair Studio' from Widgets & click Pin.", false);
            }
            catch
            {
                ShowFeedback("Press Win + G on your keyboard to open Xbox Game Bar.", false);
            }
        }

        private Brush CreatePreviewGradient(string topHex, string bottomHex)
        {
            return new LinearGradientBrush(
                CrosshairRenderer.ParseHexColor(topHex, Colors.Black),
                CrosshairRenderer.ParseHexColor(bottomHex, Colors.Black),
                90.0);
        }

        private UIElement BuildProfilesCard()
        {
            StackPanel sp = new StackPanel();
            sp.Children.Add(CreateSectionHeader("PRESETS & PROFILES", "Switch presets in-game anytime with F9"));

            _profileCombo = new ComboBox
            {
                Margin = new Thickness(0, 8, 0, 8),
                Height = 30,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            _profileCombo.SelectionChanged += OnProfileSelectionChanged;
            sp.Children.Add(_profileCombo);

            Grid row1 = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            row1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            row1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Button cycleBtn = CreateStyledButton("Next Preset (F9)", BgInput, AccentCyan, false);
            cycleBtn.Click += (s, e) => CycleNextPreset();
            Grid.SetColumn(cycleBtn, 0);
            row1.Children.Add(cycleBtn);

            Button resetDefaultsBtn = CreateStyledButton("Restore Defaults", BgInput, TextMuted, false);
            resetDefaultsBtn.Click += (s, e) => RestoreDefaultPresets();
            Grid.SetColumn(resetDefaultsBtn, 2);
            row1.Children.Add(resetDefaultsBtn);
            sp.Children.Add(row1);

            sp.Children.Add(new TextBlock
            {
                Text = "Profile Name:",
                FontSize = 11,
                Foreground = TextMuted,
                Margin = new Thickness(0, 2, 0, 4)
            });

            _profileNameBox = CreateStyledTextBox("My Custom Crosshair");
            _profileNameBox.Margin = new Thickness(0, 0, 0, 8);
            sp.Children.Add(_profileNameBox);

            UniformGrid saveRow = new UniformGrid { Columns = 3, Margin = new Thickness(0, 0, 0, 8) };
            Button updateBtn = CreateStyledButton("Save", AccentRed, Brushes.White, true);
            updateBtn.Margin = new Thickness(0, 0, 4, 0);
            updateBtn.Click += (s, e) => SaveOrUpdateCurrentProfile(false);
            saveRow.Children.Add(updateBtn);

            Button saveNewBtn = CreateStyledButton("Save New", BgInput, TextPrimary, false);
            saveNewBtn.Margin = new Thickness(2, 0, 2, 0);
            saveNewBtn.Click += (s, e) => SaveOrUpdateCurrentProfile(true);
            saveRow.Children.Add(saveNewBtn);

            Button deleteBtn = CreateStyledButton("Delete", BgInput, AccentRed, false);
            deleteBtn.Margin = new Thickness(4, 0, 0, 0);
            deleteBtn.Click += (s, e) => DeleteSelectedProfile();
            saveRow.Children.Add(deleteBtn);
            sp.Children.Add(saveRow);

            UniformGrid shareRow = new UniformGrid { Columns = 2 };
            Button copyCodeBtn = CreateStyledButton("Copy Share Code", BgInput, TextPrimary, false);
            copyCodeBtn.Margin = new Thickness(0, 0, 3, 0);
            copyCodeBtn.Click += (s, e) => CopyShareCodeToClipboard();
            shareRow.Children.Add(copyCodeBtn);

            Button importCodeBtn = CreateStyledButton("Import Clipboard", BgInput, TextPrimary, false);
            importCodeBtn.Margin = new Thickness(3, 0, 0, 0);
            importCodeBtn.Click += (s, e) => ImportShareCodeFromClipboard();
            shareRow.Children.Add(importCodeBtn);
            sp.Children.Add(shareRow);

            _statusFeedbackText = new TextBlock
            {
                Text = "",
                FontSize = 11,
                Foreground = AccentGreen,
                Margin = new Thickness(0, 6, 0, 0),
                TextWrapping = TextWrapping.Wrap,
                Visibility = Visibility.Collapsed
            };
            sp.Children.Add(_statusFeedbackText);

            return WrapCard(sp);
        }

        private UIElement BuildHotkeysCard()
        {
            StackPanel sp = new StackPanel();
            sp.Children.Add(CreateSectionHeader("IN-GAME GLOBAL HOTKEYS", "Registered via standard OS RegisterHotKey (no input hooks)"));

            sp.Children.Add(CreateHotkeyRow("F8", "Show / Hide Crosshair Overlay"));
            sp.Children.Add(CreateHotkeyRow("F9", "Cycle Saved Crosshair Presets"));
            sp.Children.Add(CreateHotkeyRow("F10", "Open / Hide Customizer Studio"));

            return WrapCard(sp);
        }

        private UIElement CreateHotkeyRow(string keyLabel, string desc)
        {
            Grid g = new Grid { Margin = new Thickness(0, 6, 0, 0) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(48) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border kbd = new Border
            {
                Background = BgInput,
                BorderBrush = BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(6, 2, 6, 2),
                HorizontalAlignment = HorizontalAlignment.Left,
                Child = new TextBlock
                {
                    Text = keyLabel,
                    FontSize = 11,
                    FontWeight = FontWeights.Bold,
                    Foreground = AccentCyan
                }
            };
            Grid.SetColumn(kbd, 0);
            g.Children.Add(kbd);

            TextBlock txt = new TextBlock
            {
                Text = desc,
                FontSize = 12,
                Foreground = TextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(txt, 1);
            g.Children.Add(txt);

            return g;
        }

        private UIElement BuildColorCard()
        {
            StackPanel sp = new StackPanel();
            sp.Children.Add(CreateSectionHeader("COLOR & VISIBILITY", "Pick high-contrast competitive colors or fine-tune RGB"));

            // Swatches + Hex input
            WrapPanel swatchBar = new WrapPanel { Margin = new Thickness(0, 8, 0, 8) };
            string[] swatches = new[]
            {
                "#00F0FF", // Cyber Cyan
                "#00FF66", // Neon Green
                "#FF3355", // Apex Crimson
                "#FF00FF", // Hot Magenta
                "#FFEE00", // Optic Yellow
                "#FF8800", // Solar Orange
                "#FFFFFF", // Pure White
                "#4D79FF"  // Electric Blue
            };

            foreach (string hex in swatches)
            {
                string capturedHex = hex;
                Border swatch = new Border
                {
                    Width = 28,
                    Height = 28,
                    CornerRadius = new CornerRadius(5),
                    Background = BrushFromHex(capturedHex),
                    BorderBrush = Brushes.White,
                    BorderThickness = new Thickness(1),
                    Margin = new Thickness(0, 0, 8, 4),
                    Cursor = Cursors.Hand,
                    ToolTip = capturedHex
                };
                swatch.MouseLeftButtonDown += (s, e) => ApplyHexColor(capturedHex);
                swatchBar.Children.Add(swatch);
            }

            StackPanel hexPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(8, 0, 0, 4) };
            _colorPreviewChip = new Border
            {
                Width = 28,
                Height = 28,
                CornerRadius = new CornerRadius(5),
                BorderBrush = BorderSubtle,
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 6, 0)
            };
            hexPanel.Children.Add(_colorPreviewChip);

            _colorHexBox = CreateStyledTextBox("#00F0FF");
            _colorHexBox.Width = 90;
            _colorHexBox.TextChanged += OnColorHexTextChanged;
            hexPanel.Children.Add(_colorHexBox);
            swatchBar.Children.Add(hexPanel);

            sp.Children.Add(swatchBar);

            sp.Children.Add(CreateSliderRow("Red (R)", 0, 255, 1, out _redSlider, out _redValText, OnRgbSliderChanged));
            sp.Children.Add(CreateSliderRow("Green (G)", 0, 255, 1, out _greenSlider, out _greenValText, OnRgbSliderChanged));
            sp.Children.Add(CreateSliderRow("Blue (B)", 0, 255, 1, out _blueSlider, out _blueValText, OnRgbSliderChanged));
            sp.Children.Add(CreateSliderRow("Master Opacity", 10, 100, 1, out _opacitySlider, out _opacityValText, OnSettingChanged));

            return WrapCard(sp);
        }

        private UIElement BuildLinesCard()
        {
            StackPanel sp = new StackPanel();
            sp.Children.Add(CreateSectionHeader("CROSSHAIR ARMS / LINES", "Configure classic 4-way cross, open-top headshot T-cross, or 45° X-reticle"));

            WrapPanel toggles = new WrapPanel { Margin = new Thickness(0, 8, 0, 6) };
            _showLinesCheck = CreateStyledCheckBox("Enable Crosshair Lines", OnSettingChanged);
            _showLinesCheck.Margin = new Thickness(0, 0, 24, 4);
            toggles.Children.Add(_showLinesCheck);

            _tStyleCheck = CreateStyledCheckBox("T-Crosshair (Hide Top Line for Clear Headshot View)", OnSettingChanged);
            toggles.Children.Add(_tStyleCheck);
            sp.Children.Add(toggles);

            sp.Children.Add(CreateSliderRow("Line Length (px)", 1, 50, 0.5, out _lineLengthSlider, out _lineLengthVal, OnSettingChanged));
            sp.Children.Add(CreateSliderRow("Line Thickness (px)", 1, 16, 0.5, out _lineThickSlider, out _lineThickVal, OnSettingChanged));
            sp.Children.Add(CreateSliderRow("Center Gap (px)", 0, 40, 0.5, out _lineGapSlider, out _lineGapVal, OnSettingChanged));

            Grid rotRow = new Grid();
            rotRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            rotRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            UIElement sliderElem = CreateSliderRow("Rotation Angle (°)", 0, 90, 1, out _rotationSlider, out _rotationVal, OnSettingChanged);
            Grid.SetColumn(sliderElem, 0);
            rotRow.Children.Add(sliderElem);

            StackPanel quickRot = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 0, 0, 0)
            };
            Button btn0 = CreateStyledButton("0° (+)", BgInput, TextPrimary, false);
            btn0.Padding = new Thickness(8, 3, 8, 3);
            btn0.Margin = new Thickness(0, 0, 4, 0);
            btn0.Click += (s, e) => { _rotationSlider.Value = 0; };
            quickRot.Children.Add(btn0);

            Button btn45 = CreateStyledButton("45° (X)", BgInput, TextPrimary, false);
            btn45.Padding = new Thickness(8, 3, 8, 3);
            btn45.Click += (s, e) => { _rotationSlider.Value = 45; };
            quickRot.Children.Add(btn45);

            Grid.SetColumn(quickRot, 1);
            rotRow.Children.Add(quickRot);
            sp.Children.Add(rotRow);

            return WrapCard(sp);
        }

        private UIElement BuildDotAndCircleGrid()
        {
            Grid twoCol = new Grid();
            twoCol.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            twoCol.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            twoCol.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Center Dot Card
            StackPanel dotPanel = new StackPanel();
            dotPanel.Children.Add(CreateSectionHeader("CENTER DOT", "Precision focal point for Wingman / Marksman"));
            _showDotCheck = CreateStyledCheckBox("Enable Center Dot", OnSettingChanged);
            _showDotCheck.Margin = new Thickness(0, 8, 0, 6);
            dotPanel.Children.Add(_showDotCheck);
            dotPanel.Children.Add(CreateSliderRow("Dot Diameter (px)", 1, 20, 0.5, out _dotSizeSlider, out _dotSizeVal, OnSettingChanged));
            UIElement dotCard = WrapCard(dotPanel);
            Grid.SetColumn(dotCard, 0);
            twoCol.Children.Add(dotCard);

            // Outer Circle Card
            StackPanel circlePanel = new StackPanel();
            circlePanel.Children.Add(CreateSectionHeader("OUTER CIRCLE / RING", "Spread ring for Shotguns & Hipfire tracking"));
            _showCircleCheck = CreateStyledCheckBox("Enable Outer Circle", OnSettingChanged);
            _showCircleCheck.Margin = new Thickness(0, 8, 0, 6);
            circlePanel.Children.Add(_showCircleCheck);
            circlePanel.Children.Add(CreateSliderRow("Radius (px)", 3, 100, 0.5, out _circleRadiusSlider, out _circleRadiusVal, OnSettingChanged));
            circlePanel.Children.Add(CreateSliderRow("Thickness (px)", 0.5, 10, 0.5, out _circleThickSlider, out _circleThickVal, OnSettingChanged));
            UIElement circleCard = WrapCard(circlePanel);
            Grid.SetColumn(circleCard, 2);
            twoCol.Children.Add(circleCard);

            return twoCol;
        }

        private UIElement BuildOutlineCard()
        {
            StackPanel sp = new StackPanel();
            sp.Children.Add(CreateSectionHeader("HIGH-CONTRAST OUTLINE", "Prevents bright snow, sky, or muzzle flash from washing out your reticle"));

            WrapPanel topRow = new WrapPanel { Margin = new Thickness(0, 8, 0, 6), VerticalAlignment = VerticalAlignment.Center };
            _showOutlineCheck = CreateStyledCheckBox("Enable Outline Border", OnSettingChanged);
            _showOutlineCheck.Margin = new Thickness(0, 4, 20, 4);
            topRow.Children.Add(_showOutlineCheck);

            topRow.Children.Add(new TextBlock
            {
                Text = "Outline Color:",
                FontSize = 12,
                Foreground = TextMuted,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            });

            _outlineHexBox = CreateStyledTextBox("#000000");
            _outlineHexBox.Width = 82;
            _outlineHexBox.Margin = new Thickness(0, 0, 8, 0);
            _outlineHexBox.TextChanged += (s, e) => OnSettingChanged(s, e);
            topRow.Children.Add(_outlineHexBox);

            Button blackBtn = CreateStyledButton("Black", BgInput, TextPrimary, false);
            blackBtn.Padding = new Thickness(8, 3, 8, 3);
            blackBtn.Margin = new Thickness(0, 0, 4, 0);
            blackBtn.Click += (s, e) => { _outlineHexBox.Text = "#000000"; };
            topRow.Children.Add(blackBtn);

            Button whiteBtn = CreateStyledButton("White", BgInput, TextPrimary, false);
            whiteBtn.Padding = new Thickness(8, 3, 8, 3);
            whiteBtn.Click += (s, e) => { _outlineHexBox.Text = "#FFFFFF"; };
            topRow.Children.Add(whiteBtn);

            sp.Children.Add(topRow);
            sp.Children.Add(CreateSliderRow("Outline Thickness (px)", 0.5, 4.0, 0.25, out _outlineThickSlider, out _outlineThickVal, OnSettingChanged));
            sp.Children.Add(CreateSliderRow("Outline Opacity", 10, 100, 1, out _outlineOpacitySlider, out _outlineOpacityVal, OnSettingChanged));

            return WrapCard(sp);
        }

        private UIElement BuildPositionCard()
        {
            StackPanel sp = new StackPanel();
            sp.Children.Add(CreateSectionHeader("DISPLAY & PIXEL ALIGNMENT", "Select your gaming monitor and fine-tune pixel center if needed"));

            Grid monRow = new Grid { Margin = new Thickness(0, 8, 0, 8) };
            monRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(130) });
            monRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            monRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBlock monLbl = new TextBlock
            {
                Text = "Target Monitor:",
                FontSize = 12,
                Foreground = TextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(monLbl, 0);
            monRow.Children.Add(monLbl);

            _monitorCombo = new ComboBox
            {
                Height = 28,
                VerticalContentAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            };
            _monitorCombo.SelectionChanged += OnSettingChanged;
            Grid.SetColumn(_monitorCombo, 1);
            monRow.Children.Add(_monitorCombo);

            Button refreshMonBtn = CreateStyledButton("Refresh Displays", BgInput, TextPrimary, false);
            refreshMonBtn.Click += (s, e) => PopulateMonitors();
            Grid.SetColumn(refreshMonBtn, 2);
            monRow.Children.Add(refreshMonBtn);
            sp.Children.Add(monRow);

            sp.Children.Add(BuildOffsetRow("Horizontal Offset X (px)", out _offsetXSlider, out _offsetXVal));
            sp.Children.Add(BuildOffsetRow("Vertical Offset Y (px)", out _offsetYSlider, out _offsetYVal));

            Grid syncRow = new Grid { Margin = new Thickness(0, 8, 0, 0) };
            syncRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            syncRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _footprintInfoText = new TextBlock
            {
                Text = "Active Overlay Footprint: 46x46 px (Shrink-wrapped micro-window)",
                FontSize = 11.5,
                Foreground = AccentGreen,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(_footprintInfoText, 0);
            syncRow.Children.Add(_footprintInfoText);

            Button resyncBtn = CreateStyledButton("Re-Sync Topmost", BgInput, AccentCyan, false);
            resyncBtn.Click += (s, e) =>
            {
                _overlay.ResyncTopmostOnce();
                ShowFeedback("Re-synced overlay topmost z-order.", false);
            };
            Grid.SetColumn(resyncBtn, 1);
            syncRow.Children.Add(resyncBtn);
            sp.Children.Add(syncRow);

            return WrapCard(sp);
        }

        private UIElement BuildOffsetRow(string label, out Slider slider, out TextBlock valueLabel)
        {
            Grid row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            UIElement baseRow = CreateSliderRow(label, -250, 250, 1, out slider, out valueLabel, OnSettingChanged);
            Slider capturedSlider = slider;
            Grid.SetColumn(baseRow, 0);
            row.Children.Add(baseRow);

            StackPanel nudges = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 0, 0, 0)
            };

            Button minusBtn = CreateStyledButton("-1", BgInput, TextPrimary, false);
            minusBtn.Padding = new Thickness(7, 2, 7, 2);
            minusBtn.Margin = new Thickness(0, 0, 3, 0);
            minusBtn.Click += (s, e) => { capturedSlider.Value = Math.Max(capturedSlider.Minimum, capturedSlider.Value - 1); };
            nudges.Children.Add(minusBtn);

            Button zeroBtn = CreateStyledButton("0", BgInput, AccentCyan, false);
            zeroBtn.Padding = new Thickness(7, 2, 7, 2);
            zeroBtn.Margin = new Thickness(0, 0, 3, 0);
            zeroBtn.Click += (s, e) => { capturedSlider.Value = 0; };
            nudges.Children.Add(zeroBtn);

            Button plusBtn = CreateStyledButton("+1", BgInput, TextPrimary, false);
            plusBtn.Padding = new Thickness(7, 2, 7, 2);
            plusBtn.Click += (s, e) => { capturedSlider.Value = Math.Min(capturedSlider.Maximum, capturedSlider.Value + 1); };
            nudges.Children.Add(plusBtn);

            Grid.SetColumn(nudges, 1);
            row.Children.Add(nudges);

            return row;
        }

        // --- UI Helpers ---

        private Border WrapCard(UIElement child)
        {
            return new Border
            {
                Background = BgCard,
                BorderBrush = BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(14),
                Margin = new Thickness(0, 0, 0, 12),
                Child = child
            };
        }

        private UIElement CreateSectionHeader(string title, string subtitle)
        {
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Foreground = AccentCyan
            });
            if (!string.IsNullOrEmpty(subtitle))
            {
                sp.Children.Add(new TextBlock
                {
                    Text = subtitle,
                    FontSize = 11,
                    Foreground = TextMuted,
                    Margin = new Thickness(0, 1, 0, 0)
                });
            }
            return sp;
        }

        private UIElement CreateSliderRow(
            string label,
            double min,
            double max,
            double tick,
            out Slider slider,
            out TextBlock valBlock,
            RoutedPropertyChangedEventHandler<double> handler)
        {
            Grid g = new Grid { Margin = new Thickness(0, 5, 0, 5) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(145) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(52) });

            TextBlock lbl = new TextBlock
            {
                Text = label,
                FontSize = 12,
                Foreground = TextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(lbl, 0);
            g.Children.Add(lbl);

            slider = new Slider
            {
                Minimum = min,
                Maximum = max,
                TickFrequency = tick,
                IsSnapToTickEnabled = true,
                VerticalAlignment = VerticalAlignment.Center
            };
            slider.ValueChanged += handler;
            Grid.SetColumn(slider, 1);
            g.Children.Add(slider);

            valBlock = new TextBlock
            {
                Text = "0",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = AccentCyan,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(valBlock, 2);
            g.Children.Add(valBlock);

            return g;
        }

        private CheckBox CreateStyledCheckBox(string label, RoutedEventHandler onChanged)
        {
            CheckBox cb = new CheckBox
            {
                Content = new TextBlock
                {
                    Text = label,
                    Foreground = TextPrimary,
                    FontSize = 12
                },
                VerticalContentAlignment = VerticalAlignment.Center
            };
            cb.Checked += onChanged;
            cb.Unchecked += onChanged;
            return cb;
        }

        private TextBox CreateStyledTextBox(string placeholder)
        {
            return new TextBox
            {
                Text = placeholder,
                Background = BgInput,
                Foreground = TextPrimary,
                CaretBrush = AccentCyan,
                BorderBrush = BorderSubtle,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(8, 4, 8, 4),
                FontSize = 12,
                VerticalContentAlignment = VerticalAlignment.Center
            };
        }

        private Button CreateStyledButton(string text, Brush bg, Brush fg, bool bold)
        {
            Button btn = new Button
            {
                Content = text,
                Background = bg,
                Foreground = fg,
                BorderBrush = BorderSubtle,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(12, 6, 12, 6),
                FontSize = 12,
                FontWeight = bold ? FontWeights.Bold : FontWeights.SemiBold,
                Cursor = Cursors.Hand
            };
            return btn;
        }

        private static Brush BrushFromHex(string hex)
        {
            Color c = CrosshairRenderer.ParseHexColor(hex, Colors.Black);
            SolidColorBrush b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        // --- Data Binding & Event Logic ---

        public void PopulateMonitors()
        {
            bool prev = _isUpdatingUi;
            _isUpdatingUi = true;
            try
            {
                _monitorCombo.Items.Clear();
                List<System.Windows.Forms.Screen> screens = OverlayWindow.GetOrderedScreens();
                for (int i = 0; i < screens.Count; i++)
                {
                    System.Windows.Forms.Screen s = screens[i];
                    string tag = s.Primary ? " [Primary]" : "";
                    _monitorCombo.Items.Add(string.Format(
                        "Display {0}{1} ({2}x{3})",
                        i + 1,
                        tag,
                        s.Bounds.Width,
                        s.Bounds.Height));
                }

                int idx = _config.ActiveSettings.MonitorIndex;
                if (idx < 0 || idx >= _monitorCombo.Items.Count) idx = 0;
                if (_monitorCombo.Items.Count > 0)
                {
                    _monitorCombo.SelectedIndex = idx;
                }
            }
            finally
            {
                _isUpdatingUi = prev;
            }
        }

        public void PopulateProfiles()
        {
            bool prev = _isUpdatingUi;
            _isUpdatingUi = true;
            try
            {
                _profileCombo.Items.Clear();
                for (int i = 0; i < _config.Profiles.Count; i++)
                {
                    _profileCombo.Items.Add(_config.Profiles[i].Name);
                }
                int idx = _config.ActiveProfileIndex;
                if (idx >= 0 && idx < _profileCombo.Items.Count)
                {
                    _profileCombo.SelectedIndex = idx;
                }
            }
            finally
            {
                _isUpdatingUi = prev;
            }
        }

        public void SyncControlsFromSettings()
        {
            _isUpdatingUi = true;
            try
            {
                CrosshairSettings s = _config.ActiveSettings;

                _profileNameBox.Text = s.Name ?? "Custom Crosshair";

                Color mainCol = CrosshairRenderer.ParseHexColor(s.ColorHex, Color.FromRgb(0, 240, 255));
                string normalizedHex = string.Format("#{0:X2}{1:X2}{2:X2}", mainCol.R, mainCol.G, mainCol.B);
                _colorHexBox.Text = normalizedHex;
                _colorPreviewChip.Background = new SolidColorBrush(mainCol);

                _redSlider.Value = mainCol.R;
                _greenSlider.Value = mainCol.G;
                _blueSlider.Value = mainCol.B;
                _opacitySlider.Value = Math.Round(s.MasterOpacity * 100.0);

                _showLinesCheck.IsChecked = s.ShowLines;
                _tStyleCheck.IsChecked = s.TStyle;
                _lineLengthSlider.Value = s.LineLength;
                _lineThickSlider.Value = s.LineThickness;
                _lineGapSlider.Value = s.LineGap;
                _rotationSlider.Value = s.Rotation;

                _showDotCheck.IsChecked = s.ShowDot;
                _dotSizeSlider.Value = s.DotSize;

                _showCircleCheck.IsChecked = s.ShowCircle;
                _circleRadiusSlider.Value = s.CircleRadius;
                _circleThickSlider.Value = s.CircleThickness;

                _showOutlineCheck.IsChecked = s.ShowOutline;
                _outlineHexBox.Text = string.IsNullOrWhiteSpace(s.OutlineColorHex) ? "#000000" : s.OutlineColorHex;
                _outlineThickSlider.Value = s.OutlineThickness;
                _outlineOpacitySlider.Value = Math.Round(s.OutlineOpacity * 100.0);

                if (s.MonitorIndex >= 0 && s.MonitorIndex < _monitorCombo.Items.Count)
                {
                    _monitorCombo.SelectedIndex = s.MonitorIndex;
                }
                _offsetXSlider.Value = s.OffsetX;
                _offsetYSlider.Value = s.OffsetY;

                UpdateValueReadouts();
                UpdateOverlayStatusHeader();
                RefreshPreviewAndOverlay();
            }
            finally
            {
                _isUpdatingUi = false;
            }
        }

        private void UpdateValueReadouts()
        {
            _redValText.Text = ((int)Math.Round(_redSlider.Value)).ToString();
            _greenValText.Text = ((int)Math.Round(_greenSlider.Value)).ToString();
            _blueValText.Text = ((int)Math.Round(_blueSlider.Value)).ToString();
            _opacityValText.Text = ((int)Math.Round(_opacitySlider.Value)) + "%";

            _lineLengthVal.Text = _lineLengthSlider.Value.ToString("0.#", CultureInfo.InvariantCulture) + " px";
            _lineThickVal.Text = _lineThickSlider.Value.ToString("0.#", CultureInfo.InvariantCulture) + " px";
            _lineGapVal.Text = _lineGapSlider.Value.ToString("0.#", CultureInfo.InvariantCulture) + " px";
            _rotationVal.Text = ((int)Math.Round(_rotationSlider.Value)) + "°";

            _dotSizeVal.Text = _dotSizeSlider.Value.ToString("0.#", CultureInfo.InvariantCulture) + " px";
            _circleRadiusVal.Text = _circleRadiusSlider.Value.ToString("0.#", CultureInfo.InvariantCulture) + " px";
            _circleThickVal.Text = _circleThickSlider.Value.ToString("0.#", CultureInfo.InvariantCulture) + " px";

            _outlineThickVal.Text = _outlineThickSlider.Value.ToString("0.##", CultureInfo.InvariantCulture) + " px";
            _outlineOpacityVal.Text = ((int)Math.Round(_outlineOpacitySlider.Value)) + "%";

            _offsetXVal.Text = ((int)Math.Round(_offsetXSlider.Value)) + " px";
            _offsetYVal.Text = ((int)Math.Round(_offsetYSlider.Value)) + " px";

            if (_footprintInfoText != null && _config != null && _config.ActiveSettings != null)
            {
                int dim = (int)Math.Round(_config.ActiveSettings.CalculateRequiredOverlayDiameter());
                _footprintInfoText.Text = string.Format("Active Overlay Footprint: {0}x{0} px (Shrink-wrapped micro-window)", dim);
            }
        }

        private void ApplyHexColor(string hex)
        {
            Color parsed = CrosshairRenderer.ParseHexColor(hex, Color.FromRgb(0, 240, 255));
            string clean = string.Format("#{0:X2}{1:X2}{2:X2}", parsed.R, parsed.G, parsed.B);

            _isUpdatingUi = true;
            try
            {
                _colorHexBox.Text = clean;
                _redSlider.Value = parsed.R;
                _greenSlider.Value = parsed.G;
                _blueSlider.Value = parsed.B;
                _colorPreviewChip.Background = new SolidColorBrush(parsed);
                _config.ActiveSettings.ColorHex = clean;
                UpdateValueReadouts();
            }
            finally
            {
                _isUpdatingUi = false;
            }

            CommitAndRender();
        }

        private void OnColorHexTextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isUpdatingUi) return;
            string txt = _colorHexBox.Text != null ? _colorHexBox.Text.Trim() : "";
            string candidate = txt.StartsWith("#") ? txt : "#" + txt;
            if (candidate.Length != 7) return;

            try
            {
                object obj = ColorConverter.ConvertFromString(candidate);
                if (obj is Color)
                {
                    Color c = (Color)obj;
                    _isUpdatingUi = true;
                    try
                    {
                        _redSlider.Value = c.R;
                        _greenSlider.Value = c.G;
                        _blueSlider.Value = c.B;
                        _colorPreviewChip.Background = new SolidColorBrush(c);
                        _config.ActiveSettings.ColorHex = candidate.ToUpperInvariant();
                        UpdateValueReadouts();
                    }
                    finally
                    {
                        _isUpdatingUi = false;
                    }
                    CommitAndRender();
                }
            }
            catch
            {
            }
        }

        private void OnRgbSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isUpdatingUi) return;
            byte r = (byte)Math.Round(_redSlider.Value);
            byte g = (byte)Math.Round(_greenSlider.Value);
            byte b = (byte)Math.Round(_blueSlider.Value);
            string hex = string.Format("#{0:X2}{1:X2}{2:X2}", r, g, b);

            _isUpdatingUi = true;
            try
            {
                _colorHexBox.Text = hex;
                _colorPreviewChip.Background = new SolidColorBrush(Color.FromRgb(r, g, b));
                _config.ActiveSettings.ColorHex = hex;
                UpdateValueReadouts();
            }
            finally
            {
                _isUpdatingUi = false;
            }

            CommitAndRender();
        }

        private void OnSettingChanged(object sender, EventArgs e)
        {
            if (_isUpdatingUi) return;

            CrosshairSettings s = _config.ActiveSettings;
            s.MasterOpacity = _opacitySlider.Value / 100.0;

            s.ShowLines = _showLinesCheck.IsChecked == true;
            s.TStyle = _tStyleCheck.IsChecked == true;
            s.LineLength = _lineLengthSlider.Value;
            s.LineThickness = _lineThickSlider.Value;
            s.LineGap = _lineGapSlider.Value;
            s.Rotation = _rotationSlider.Value;

            s.ShowDot = _showDotCheck.IsChecked == true;
            s.DotSize = _dotSizeSlider.Value;

            s.ShowCircle = _showCircleCheck.IsChecked == true;
            s.CircleRadius = _circleRadiusSlider.Value;
            s.CircleThickness = _circleThickSlider.Value;

            s.ShowOutline = _showOutlineCheck.IsChecked == true;
            s.OutlineColorHex = _outlineHexBox.Text;
            s.OutlineThickness = _outlineThickSlider.Value;
            s.OutlineOpacity = _outlineOpacitySlider.Value / 100.0;

            if (_monitorCombo.SelectedIndex >= 0)
            {
                s.MonitorIndex = _monitorCombo.SelectedIndex;
            }
            s.OffsetX = (int)Math.Round(_offsetXSlider.Value);
            s.OffsetY = (int)Math.Round(_offsetYSlider.Value);

            UpdateValueReadouts();
            CommitAndRender();
        }

        private void CommitAndRender()
        {
            RefreshPreviewAndOverlay();
            ConfigService.Save(_config);
        }

        private void RefreshPreviewAndOverlay()
        {
            CrosshairRenderer.Render(_previewCanvas, _config.ActiveSettings);
            _overlay.ApplySettings(_config.ActiveSettings);
        }

        public void ToggleOverlayVisibility()
        {
            _config.ActiveSettings.OverlayVisible = !_config.ActiveSettings.OverlayVisible;
            UpdateOverlayStatusHeader();
            CommitAndRender();
        }

        private void UpdateOverlayStatusHeader()
        {
            if (_config.ActiveSettings.OverlayVisible)
            {
                _statusBadge.Background = AccentGreen;
                _statusBadgeText.Text = "OVERLAY ACTIVE";
                _statusBadgeText.Foreground = BrushFromHex("#052916");
                _toggleOverlayBtn.Content = "Hide Overlay (F8)";
                _toggleOverlayBtn.Background = AccentRed;
            }
            else
            {
                _statusBadge.Background = BorderSubtle;
                _statusBadgeText.Text = "OVERLAY HIDDEN";
                _statusBadgeText.Foreground = TextMuted;
                _toggleOverlayBtn.Content = "Show Overlay (F8)";
                _toggleOverlayBtn.Background = AccentGreen;
                _toggleOverlayBtn.Foreground = BrushFromHex("#052916");
            }
        }

        private void OnProfileSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isUpdatingUi) return;
            int idx = _profileCombo.SelectedIndex;
            if (idx < 0 || idx >= _config.Profiles.Count) return;

            ApplyProfileByIndex(idx);
        }

        public void ApplyProfileByIndex(int idx)
        {
            if (idx < 0 || idx >= _config.Profiles.Count) return;
            _config.ActiveProfileIndex = idx;
            _config.ActiveSettings.CopyVisualsFrom(_config.Profiles[idx]);

            PopulateProfiles();
            SyncControlsFromSettings();
            ConfigService.Save(_config);
            ShowFeedback("Loaded preset: " + _config.Profiles[idx].Name, false);
        }

        public void CycleNextPreset()
        {
            if (_config.Profiles.Count == 0) return;
            int next = (_config.ActiveProfileIndex + 1) % _config.Profiles.Count;
            ApplyProfileByIndex(next);
        }

        private void SaveOrUpdateCurrentProfile(bool saveAsNew)
        {
            string name = (_profileNameBox.Text ?? "").Trim();
            if (string.IsNullOrEmpty(name))
            {
                name = "Custom Crosshair " + (_config.Profiles.Count + 1);
            }

            _config.ActiveSettings.Name = name;
            CrosshairSettings snapshot = _config.ActiveSettings.Clone();

            if (saveAsNew || _config.ActiveProfileIndex < 0 || _config.ActiveProfileIndex >= _config.Profiles.Count)
            {
                _config.Profiles.Add(snapshot);
                _config.ActiveProfileIndex = _config.Profiles.Count - 1;
                ShowFeedback("Saved new profile: " + name, false);
            }
            else
            {
                _config.Profiles[_config.ActiveProfileIndex] = snapshot;
                ShowFeedback("Updated profile: " + name, false);
            }

            PopulateProfiles();
            ConfigService.Save(_config);
        }

        private void DeleteSelectedProfile()
        {
            if (_config.Profiles.Count <= 1)
            {
                ShowFeedback("At least one profile must remain.", true);
                return;
            }

            int idx = _config.ActiveProfileIndex;
            if (idx < 0 || idx >= _config.Profiles.Count) return;

            string removedName = _config.Profiles[idx].Name;
            _config.Profiles.RemoveAt(idx);
            int nextIdx = Math.Max(0, Math.Min(idx, _config.Profiles.Count - 1));
            ApplyProfileByIndex(nextIdx);
            ShowFeedback("Deleted profile: " + removedName, false);
        }

        private void RestoreDefaultPresets()
        {
            _config.Profiles = AppConfig.GetDefaultPresets();
            ApplyProfileByIndex(0);
            ShowFeedback("Restored built-in reticle presets.", false);
        }

        private void CopyShareCodeToClipboard()
        {
            try
            {
                string code = ConfigService.ExportProfileCode(_config.ActiveSettings);
                Clipboard.SetText(code);
                ShowFeedback("Copied crosshair share code to clipboard!", false);
            }
            catch
            {
                ShowFeedback("Unable to access clipboard.", true);
            }
        }

        private void ImportShareCodeFromClipboard()
        {
            try
            {
                if (!Clipboard.ContainsText())
                {
                    ShowFeedback("Clipboard does not contain a crosshair share code.", true);
                    return;
                }
                string raw = Clipboard.GetText();
                CrosshairSettings imported = ConfigService.ImportProfileCode(raw);
                if (imported == null)
                {
                    ShowFeedback("Invalid crosshair share code in clipboard.", true);
                    return;
                }

                _config.Profiles.Add(imported);
                ApplyProfileByIndex(_config.Profiles.Count - 1);
                ShowFeedback("Imported profile: " + imported.Name, false);
            }
            catch
            {
                ShowFeedback("Failed to import share code from clipboard.", true);
            }
        }

        private void ShowFeedback(string message, bool isError)
        {
            if (_statusFeedbackText == null) return;
            _statusFeedbackText.Text = message;
            _statusFeedbackText.Foreground = isError ? AccentRed : AccentGreen;
            _statusFeedbackText.Visibility = Visibility.Visible;
        }
    }
}
