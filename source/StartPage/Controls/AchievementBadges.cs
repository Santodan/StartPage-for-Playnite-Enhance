using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using LandingPage.Settings;

namespace LandingPage.Controls
{
    /// <summary>
    /// Step 25.5: rarity and trophy badges, drawn like Playnite Achievements' (shapes, metal fills, rim and shine adapted from its
    /// Resources/RarityBadges.xaml and TrophyBadges.xaml, MIT License, Copyright (c) 2026 Justin Delano). Images are frozen and cached.
    /// </summary>
    public static class AchievementBadges
    {
        private static readonly Dictionary<string, ImageSource> cache = new Dictionary<string, ImageSource>();

        private const string Triangle = "M 64,12 L 116,110 12,110 Z";
        private const string Diamond = "M 64,10 L 118,64 64,118 10,64 Z";
        private const string Pentagon = "M 64,12 L 112,44 94,106 34,106 16,44 Z";
        private const string Hexagon = "M 64,10 L 110,37 110,91 64,118 18,91 18,37 Z";
        private const string Star = "M 64,6 L 76,52 122,64 76,76 64,122 52,76 6,64 52,52 Z";
        private const string Trophy = "M 82.5 54.6 c 0.18 0.01 0.37 0.03 0.55 0.03 35.3 0 45-47.5 45-47.5 h-25.6 c 0.04-0.76 0.09-1.51 0.09-2.2 h-77 c 0 0.69 0.04 1.45 0.09 2.2 H 0.03 s 9.7 47.5 45 47.5 c 0.19 0 0.37-0.01 0.56-0.03 2.0 2.24 4.13 4.23 6.35 5.79 -1.56 0.04-2.82 1.29-2.82 2.84 0 1.59 1.28 2.87 2.87 2.87 h 3.76 l-8.63 45.37 h-2.61 v 11.57 h 41.09 v-11.57 h-2.61 l-8.64-45.37 h 3.79 c 1.57 0 2.86-1.28 2.86-2.87 0-1.57-1.28-2.85-2.86-2.85 h-1.95 c 2.21-1.57 4.31-3.54 6.34-5.78 z m 19.37-42.34 h 19.47 c-3.64 11.3-13.6 34.44-34.51 36.97 7.73-10.9 13.24-25.54 15.04-36.97 z m-95.15-0 h 19.47 c 1.79 11.46 7.3 26.1 15.04 36.97 -20.93-2.53-30.89-25.69-34.51-36.97 z";

        /// <summary>The badge of a level with its style (Automatic shape/fill = the Playnite Achievements default for the level).</summary>
        public static ImageSource For(AchievementLevel level, AchievementLevelStyle style)
        {
            var shape = style?.Badge ?? AchievementBadgeShape.Automatic;
            var fill = style?.BadgeFill ?? AchievementBadgeFill.Automatic;
            if (shape == AchievementBadgeShape.Automatic) shape = AchievementLevels.DefaultShape(level);
            if (fill == AchievementBadgeFill.Automatic) fill = AchievementLevels.DefaultFill(level);
            var color = style?.Color ?? AchievementLevels.DefaultColor(level);
            var key = shape + "|" + fill + "|" + (fill == AchievementBadgeFill.LevelColor ? color : string.Empty);
            lock (cache)
            {
                if (cache.TryGetValue(key, out var cached)) return cached;
                var image = Build(shape, fill, color);
                if (cache.Count > 64) cache.Clear();
                return cache[key] = image;
            }
        }

        private static ImageSource Build(AchievementBadgeShape shape, AchievementBadgeFill fill, string color)
        {
            Geometry geometry = shape == AchievementBadgeShape.Circle ? new EllipseGeometry(new Point(64, 64), 54, 54)
                : Geometry.Parse(shape == AchievementBadgeShape.Triangle ? Triangle : shape == AchievementBadgeShape.Diamond ? Diamond
                    : shape == AchievementBadgeShape.Pentagon ? Pentagon : shape == AchievementBadgeShape.Star ? Star
                    : shape == AchievementBadgeShape.Trophy ? Trophy : Hexagon);
            geometry.Freeze();
            var group = new DrawingGroup();
            // A fixed 128 x 128 frame so every shape lines up at the same size (the trophy path is a little smaller).
            group.Children.Add(new GeometryDrawing(Brushes.Transparent, null, new RectangleGeometry(new Rect(0, 0, 128, 128))));
            var rim = new Pen(RimBrush(fill), shape == AchievementBadgeShape.Trophy ? 2.5 : 3) { LineJoin = PenLineJoin.Round };
            rim.Freeze();
            group.Children.Add(new GeometryDrawing(FillBrush(fill, color), rim, geometry));
            group.Children.Add(new GeometryDrawing(Shine(), null, geometry));
            group.Freeze();
            var image = new DrawingImage(group);
            image.Freeze();
            return image;
        }

        private static Brush Metal(string dark, string mid, string light, string end)
        {
            var brush = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) };
            foreach (var stop in new[] { Tuple.Create(0.0, dark), Tuple.Create(0.35, mid), Tuple.Create(0.55, light), Tuple.Create(1.0, end) })
                brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(stop.Item2), stop.Item1));
            brush.Freeze();
            return brush;
        }

        private static Brush FillBrush(AchievementBadgeFill fill, string color)
        {
            switch (fill)
            {
                case AchievementBadgeFill.Bronze: return Metal("#3B231A", "#B56A37", "#F2C08C", "#6A3A25");
                case AchievementBadgeFill.Silver: return Metal("#222831", "#A6B1BF", "#F7F9FF", "#46505C");
                case AchievementBadgeFill.Gold: return Metal("#2F2106", "#CF9B1F", "#FFF2A8", "#6F4C06");
                case AchievementBadgeFill.Platinum: return Metal("#1B2632", "#86C8FF", "#FFFFFF", "#56697A");
                case AchievementBadgeFill.Slate: return Metal("#2C3138", "#3B414A", "#59626E", "#2C3138");
                case AchievementBadgeFill.Rainbow:
                    var rainbow = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) };
                    var stops = new[] { "#E91E63", "#9C27B0", "#3F51B5", "#2196F3", "#00BCD4", "#4CAF50" };
                    for (var i = 0; i < stops.Length; i++) rainbow.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(stops[i]), i / 5.0));
                    rainbow.Freeze();
                    return rainbow;
                default:
                    Color baseColor;
                    try { baseColor = (Color)ColorConverter.ConvertFromString(color); } catch { baseColor = Colors.SteelBlue; }
                    Color Shade(double factor) => Color.FromArgb(baseColor.A, (byte)Math.Max(0, Math.Min(255, baseColor.R * factor)), (byte)Math.Max(0, Math.Min(255, baseColor.G * factor)), (byte)Math.Max(0, Math.Min(255, baseColor.B * factor)));
                    return Metal(Shade(0.35).ToString(), baseColor.ToString(), Shade(1.45).ToString(), Shade(0.55).ToString());
            }
        }

        private static Brush RimBrush(AchievementBadgeFill fill)
        {
            var color = fill == AchievementBadgeFill.Bronze ? "#B3FFEBDC" : fill == AchievementBadgeFill.Gold ? "#B3FFFAD2" : fill == AchievementBadgeFill.Platinum ? "#B3EBFAFF"
                : fill == AchievementBadgeFill.Slate ? "#FF8A939F" : "#B3FFFFFF";
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
            brush.Freeze();
            return brush;
        }

        private static Brush Shine()
        {
            var brush = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) };
            foreach (var stop in new[] { Tuple.Create(0.0, "#00FFFFFF"), Tuple.Create(0.45, "#00FFFFFF"), Tuple.Create(0.55, "#66FFFFFF"), Tuple.Create(0.70, "#00FFFFFF"), Tuple.Create(1.0, "#00FFFFFF") })
                brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(stop.Item2), stop.Item1));
            brush.Freeze();
            return brush;
        }
    }
}
