using System;
using System.Collections.Generic;

namespace CrosshairStudio.Models
{
    public class CrosshairSettings
    {
        public string Name { get; set; }
        public bool OverlayVisible { get; set; }

        // Color & Master Opacity
        public string ColorHex { get; set; }
        public double MasterOpacity { get; set; }

        // High-Contrast Outline
        public bool ShowOutline { get; set; }
        public double OutlineThickness { get; set; }
        public string OutlineColorHex { get; set; }
        public double OutlineOpacity { get; set; }

        // Center Dot
        public bool ShowDot { get; set; }
        public double DotSize { get; set; }

        // Crosshair Lines
        public bool ShowLines { get; set; }
        public bool TStyle { get; set; }
        public double LineLength { get; set; }
        public double LineThickness { get; set; }
        public double LineGap { get; set; }
        public double Rotation { get; set; }

        // Outer Circle / Spread Ring
        public bool ShowCircle { get; set; }
        public double CircleRadius { get; set; }
        public double CircleThickness { get; set; }

        // Screen & Positioning
        public int MonitorIndex { get; set; }
        public int OffsetX { get; set; }
        public int OffsetY { get; set; }

        public CrosshairSettings()
        {
            Name = "Pro Cyan (AR / SMG)";
            OverlayVisible = true;

            ColorHex = "#00F0FF";
            MasterOpacity = 0.95;

            ShowOutline = true;
            OutlineThickness = 1.0;
            OutlineColorHex = "#000000";
            OutlineOpacity = 0.85;

            ShowDot = true;
            DotSize = 2.5;

            ShowLines = true;
            TStyle = false;
            LineLength = 7.0;
            LineThickness = 2.0;
            LineGap = 4.0;
            Rotation = 0.0;

            ShowCircle = false;
            CircleRadius = 18.0;
            CircleThickness = 1.5;

            MonitorIndex = 0;
            OffsetX = 0;
            OffsetY = 0;
        }

        public double CalculateRequiredOverlayDiameter()
        {
            double maxRadius = 10.0;

            if (ShowDot)
            {
                maxRadius = Math.Max(maxRadius, (DotSize / 2.0) + 2.0);
            }

            if (ShowLines)
            {
                // Account for diagonal extent if rotated
                double armExtent = LineGap + LineLength + (LineThickness / 2.0) + 2.0;
                maxRadius = Math.Max(maxRadius, armExtent);
            }

            if (ShowCircle)
            {
                double ringExtent = CircleRadius + CircleThickness + 2.0;
                maxRadius = Math.Max(maxRadius, ringExtent);
            }

            if (ShowOutline)
            {
                maxRadius += OutlineThickness + 2.0;
            }

            // Tight bounding box (min 36x36 px, max 240x240 px) so the window never resembles a full-screen viewport overlay
            double diameter = Math.Ceiling((maxRadius + 6.0) * 2.0);
            if (diameter % 2 != 0) diameter += 1.0;
            return Math.Max(36.0, Math.Min(240.0, diameter));
        }

        public CrosshairSettings Clone()
        {
            return new CrosshairSettings
            {
                Name = this.Name,
                OverlayVisible = this.OverlayVisible,
                ColorHex = this.ColorHex,
                MasterOpacity = this.MasterOpacity,
                ShowOutline = this.ShowOutline,
                OutlineThickness = this.OutlineThickness,
                OutlineColorHex = this.OutlineColorHex,
                OutlineOpacity = this.OutlineOpacity,
                ShowDot = this.ShowDot,
                DotSize = this.DotSize,
                ShowLines = this.ShowLines,
                TStyle = this.TStyle,
                LineLength = this.LineLength,
                LineThickness = this.LineThickness,
                LineGap = this.LineGap,
                Rotation = this.Rotation,
                ShowCircle = this.ShowCircle,
                CircleRadius = this.CircleRadius,
                CircleThickness = this.CircleThickness,
                MonitorIndex = this.MonitorIndex,
                OffsetX = this.OffsetX,
                OffsetY = this.OffsetY
            };
        }

        public void CopyVisualsFrom(CrosshairSettings other)
        {
            if (other == null) return;
            this.Name = other.Name;
            this.ColorHex = other.ColorHex;
            this.MasterOpacity = other.MasterOpacity;
            this.ShowOutline = other.ShowOutline;
            this.OutlineThickness = other.OutlineThickness;
            this.OutlineColorHex = other.OutlineColorHex;
            this.OutlineOpacity = other.OutlineOpacity;
            this.ShowDot = other.ShowDot;
            this.DotSize = other.DotSize;
            this.ShowLines = other.ShowLines;
            this.TStyle = other.TStyle;
            this.LineLength = other.LineLength;
            this.LineThickness = other.LineThickness;
            this.LineGap = other.LineGap;
            this.Rotation = other.Rotation;
            this.ShowCircle = other.ShowCircle;
            this.CircleRadius = other.CircleRadius;
            this.CircleThickness = other.CircleThickness;
        }
    }

    public class AppConfig
    {
        public CrosshairSettings ActiveSettings { get; set; }
        public List<CrosshairSettings> Profiles { get; set; }
        public int ActiveProfileIndex { get; set; }

        public AppConfig()
        {
            Profiles = GetDefaultPresets();
            ActiveProfileIndex = 0;
            ActiveSettings = Profiles[0].Clone();
        }

        public static List<CrosshairSettings> GetDefaultPresets()
        {
            return new List<CrosshairSettings>
            {
                new CrosshairSettings
                {
                    Name = "Pro Cyan (AR / SMG)",
                    ColorHex = "#00F0FF",
                    MasterOpacity = 0.95,
                    ShowOutline = true,
                    OutlineThickness = 1.0,
                    OutlineColorHex = "#000000",
                    OutlineOpacity = 0.85,
                    ShowDot = true,
                    DotSize = 2.5,
                    ShowLines = true,
                    TStyle = false,
                    LineLength = 7.0,
                    LineThickness = 2.0,
                    LineGap = 4.0,
                    Rotation = 0.0,
                    ShowCircle = false
                },
                new CrosshairSettings
                {
                    Name = "Precision Dot (Marksman / Pistol)",
                    ColorHex = "#00FF66",
                    MasterOpacity = 1.0,
                    ShowOutline = true,
                    OutlineThickness = 1.2,
                    OutlineColorHex = "#000000",
                    OutlineOpacity = 0.90,
                    ShowDot = true,
                    DotSize = 4.0,
                    ShowLines = false,
                    TStyle = false,
                    LineLength = 6.0,
                    LineThickness = 2.0,
                    LineGap = 4.0,
                    Rotation = 0.0,
                    ShowCircle = false
                },
                new CrosshairSettings
                {
                    Name = "Headshot T-Cross",
                    ColorHex = "#FF3355",
                    MasterOpacity = 0.95,
                    ShowOutline = true,
                    OutlineThickness = 1.0,
                    OutlineColorHex = "#000000",
                    OutlineOpacity = 0.85,
                    ShowDot = false,
                    DotSize = 2.0,
                    ShowLines = true,
                    TStyle = true,
                    LineLength = 8.0,
                    LineThickness = 2.0,
                    LineGap = 3.5,
                    Rotation = 0.0,
                    ShowCircle = false
                },
                new CrosshairSettings
                {
                    Name = "Shotgun Hipfire Ring",
                    ColorHex = "#FFEE00",
                    MasterOpacity = 0.90,
                    ShowOutline = true,
                    OutlineThickness = 1.0,
                    OutlineColorHex = "#000000",
                    OutlineOpacity = 0.80,
                    ShowDot = true,
                    DotSize = 3.0,
                    ShowLines = true,
                    TStyle = false,
                    LineLength = 4.0,
                    LineThickness = 2.0,
                    LineGap = 16.0,
                    Rotation = 0.0,
                    ShowCircle = true,
                    CircleRadius = 18.0,
                    CircleThickness = 1.5
                },
                new CrosshairSettings
                {
                    Name = "Hitmarker X-Cross",
                    ColorHex = "#FF00FF",
                    MasterOpacity = 0.95,
                    ShowOutline = true,
                    OutlineThickness = 1.0,
                    OutlineColorHex = "#000000",
                    OutlineOpacity = 0.85,
                    ShowDot = false,
                    DotSize = 2.0,
                    ShowLines = true,
                    TStyle = false,
                    LineLength = 6.5,
                    LineThickness = 2.0,
                    LineGap = 4.0,
                    Rotation = 45.0,
                    ShowCircle = false
                },
                new CrosshairSettings
                {
                    Name = "Micro Tight Plus",
                    ColorHex = "#FFFFFF",
                    MasterOpacity = 0.95,
                    ShowOutline = true,
                    OutlineThickness = 1.0,
                    OutlineColorHex = "#000000",
                    OutlineOpacity = 0.90,
                    ShowDot = false,
                    DotSize = 2.0,
                    ShowLines = true,
                    TStyle = false,
                    LineLength = 4.5,
                    LineThickness = 2.0,
                    LineGap = 0.0,
                    Rotation = 0.0,
                    ShowCircle = false
                }
            };
        }
    }
}
