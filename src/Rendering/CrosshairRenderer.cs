using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using CrosshairStudio.Models;

namespace CrosshairStudio.Rendering
{
    public static class CrosshairRenderer
    {
        public static Color ParseHexColor(string hex, Color fallback)
        {
            if (string.IsNullOrWhiteSpace(hex)) return fallback;
            string clean = hex.Trim();
            if (!clean.StartsWith("#")) clean = "#" + clean;

            try
            {
                object parsed = ColorConverter.ConvertFromString(clean);
                if (parsed is Color)
                {
                    return (Color)parsed;
                }
            }
            catch
            {
            }
            return fallback;
        }

        public static void Render(Canvas canvas, CrosshairSettings settings)
        {
            if (canvas == null || settings == null) return;

            canvas.Children.Clear();

            double width = canvas.ActualWidth > 0 ? canvas.ActualWidth : canvas.Width;
            double height = canvas.ActualHeight > 0 ? canvas.ActualHeight : canvas.Height;
            if (double.IsNaN(width) || width <= 0) width = 260;
            if (double.IsNaN(height) || height <= 0) height = 220;

            double cx = Math.Round(width / 2.0);
            double cy = Math.Round(height / 2.0);

            Color mainColor = ParseHexColor(settings.ColorHex, Color.FromRgb(0, 240, 255));
            double masterAlpha = Clamp(settings.MasterOpacity, 0.05, 1.0);
            SolidColorBrush mainBrush = new SolidColorBrush(Color.FromArgb(
                (byte)Math.Round(masterAlpha * 255),
                mainColor.R,
                mainColor.G,
                mainColor.B));
            mainBrush.Freeze();

            Color outlineColor = ParseHexColor(settings.OutlineColorHex, Colors.Black);
            double outlineAlpha = Clamp(settings.OutlineOpacity * masterAlpha, 0.05, 1.0);
            SolidColorBrush outlineBrush = new SolidColorBrush(Color.FromArgb(
                (byte)Math.Round(outlineAlpha * 255),
                outlineColor.R,
                outlineColor.G,
                outlineColor.B));
            outlineBrush.Freeze();

            bool hasOutline = settings.ShowOutline && settings.OutlineThickness > 0.05;
            double outThick = hasOutline ? Clamp(settings.OutlineThickness, 0.5, 6.0) : 0.0;

            // 1. Outer Circle / Spread Ring
            if (settings.ShowCircle && settings.CircleRadius > 0.5 && settings.CircleThickness > 0.1)
            {
                double r = settings.CircleRadius;
                double t = settings.CircleThickness;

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
                    canvas.Children.Add(ringOutline);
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
                canvas.Children.Add(ring);
            }

            // 2. Crosshair Lines (Supports T-Style & Arbitrary Rotation)
            if (settings.ShowLines && settings.LineLength > 0.2 && settings.LineThickness > 0.2)
            {
                Canvas linesLayer = new Canvas
                {
                    Width = width,
                    Height = height,
                    IsHitTestVisible = false
                };

                if (Math.Abs(settings.Rotation) > 0.01)
                {
                    linesLayer.RenderTransform = new RotateTransform(settings.Rotation, cx, cy);
                }

                double len = settings.LineLength;
                double thick = settings.LineThickness;
                double gap = Math.Max(0.0, settings.LineGap);

                // Outline pass first so overlapping arms never draw outline over main color
                if (hasOutline)
                {
                    // Left
                    AddRect(linesLayer,
                        cx - gap - len - outThick,
                        cy - (thick / 2.0) - outThick,
                        len + (outThick * 2.0),
                        thick + (outThick * 2.0),
                        outlineBrush);

                    // Right
                    AddRect(linesLayer,
                        cx + gap - outThick,
                        cy - (thick / 2.0) - outThick,
                        len + (outThick * 2.0),
                        thick + (outThick * 2.0),
                        outlineBrush);

                    // Bottom
                    AddRect(linesLayer,
                        cx - (thick / 2.0) - outThick,
                        cy + gap - outThick,
                        thick + (outThick * 2.0),
                        len + (outThick * 2.0),
                        outlineBrush);

                    // Top (omitted when T-Style is active)
                    if (!settings.TStyle)
                    {
                        AddRect(linesLayer,
                            cx - (thick / 2.0) - outThick,
                            cy - gap - len - outThick,
                            thick + (outThick * 2.0),
                            len + (outThick * 2.0),
                            outlineBrush);
                    }
                }

                // Main color pass
                // Left
                AddRect(linesLayer, cx - gap - len, cy - (thick / 2.0), len, thick, mainBrush);
                // Right
                AddRect(linesLayer, cx + gap, cy - (thick / 2.0), len, thick, mainBrush);
                // Bottom
                AddRect(linesLayer, cx - (thick / 2.0), cy + gap, thick, len, mainBrush);
                // Top
                if (!settings.TStyle)
                {
                    AddRect(linesLayer, cx - (thick / 2.0), cy - gap - len, thick, len, mainBrush);
                }

                canvas.Children.Add(linesLayer);
            }

            // 3. Center Dot
            if (settings.ShowDot && settings.DotSize > 0.2)
            {
                double d = settings.DotSize;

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
                    canvas.Children.Add(dotOutline);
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
                canvas.Children.Add(dot);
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
                SnapsToDevicePixels = true,
                IsHitTestVisible = false
            };
            Canvas.SetLeft(rect, x);
            Canvas.SetTop(rect, y);
            layer.Children.Add(rect);
        }

        private static double Clamp(double val, double min, double max)
        {
            if (val < min) return min;
            if (val > max) return max;
            return val;
        }
    }
}
