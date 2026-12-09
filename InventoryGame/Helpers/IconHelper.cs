using System.Collections.Generic;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace InventoryGame.Helpers
{
    /// <summary>
    /// Безпечне завантаження PNG-іконок із диска/ресурсів (за IconPath) та запасні
    /// векторні/стандартні іконки, щоб ніколи не було битих або порожніх рамок.
    /// </summary>
    public static class IconHelper
    {
        private static readonly Dictionary<string, ImageSource> Cache = new();
        private static readonly Color DefaultItemColor = Color.FromRgb(188, 168, 142);
        private static readonly Color EmptySlotColor = Color.FromRgb(110, 84, 57);

        /// <summary>Безпечно перетворює HEX-рядок (напр. "#3b82f6") на Color.</summary>
        public static Color ParseColor(string? hex, Color fallback)
        {
            if (string.IsNullOrWhiteSpace(hex))
                return fallback;

            try
            {
                if (ColorConverter.ConvertFromString(hex.Trim()) is Color color)
                    return color;
            }
            catch
            {
                // Некоректний HEX — повертаємо запасний колір
            }

            return fallback;
        }

        /// <summary>Повертає заморожений SolidColorBrush із HEX-рядка.</summary>
        public static SolidColorBrush ParseBrush(string? hex, Color fallback)
        {
            var brush = new SolidColorBrush(ParseColor(hex, fallback));
            brush.Freeze();
            return brush;
        }

        /// <summary>
        /// Пробує завантажити зображення за відносним шляхом (від папки з exe),
        /// абсолютним шляхом або pack://. Якщо файл відсутній чи пошкоджений — повертає null.
        /// </summary>
        public static ImageSource? LoadImageSafe(string? iconPath)
        {
            if (string.IsNullOrWhiteSpace(iconPath))
                return null;

            string trimmed = iconPath.Trim();
            string key = $"img:{trimmed}";
            if (Cache.TryGetValue(key, out var cached))
                return cached;

            try
            {
                Uri? uri = ResolveImageUri(trimmed);
                if (uri == null)
                    return null;

                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.UriSource = uri;
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.EndInit();
                bmp.Freeze();

                Cache[key] = bmp;
                return bmp;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>Іконка предмета: файл із IconPath → default_item.png → векторний малюнок.</summary>
        public static ImageSource GetItemIcon(string? iconPath, int slotId, string? rarityColorHex = null)
        {
            var loaded = LoadImageSafe(iconPath) ?? LoadImageSafe("Images/Items/default_item.png");
            if (loaded != null)
                return loaded;

            Color accent = ParseColor(rarityColorHex, DefaultItemColor);
            string key = $"item:{slotId}:{accent}";
            if (Cache.TryGetValue(key, out var cached))
                return cached;

            var image = BuildVectorIcon(GetSlotGeometryData(slotId), accent, Color.FromArgb(50, accent.R, accent.G, accent.B));
            Cache[key] = image;
            return image;
        }

        /// <summary>Іконка порожнього слота екіпірування.</summary>
        public static ImageSource GetSlotIcon(int slotId)
        {
            var loaded = LoadImageSafe($"Images/Slots/slot_{slotId}.png");
            if (loaded != null)
                return loaded;

            string key = $"slot:{slotId}";
            if (Cache.TryGetValue(key, out var cached))
                return cached;

            var image = BuildVectorIcon(GetSlotGeometryData(slotId), EmptySlotColor, Colors.Transparent);
            Cache[key] = image;
            return image;
        }

        /// <summary>Іконка кристала рідкісності.</summary>
        public static ImageSource GetRarityIcon(string? colorHex)
        {
            Color color = ParseColor(colorHex, DefaultItemColor);
            string key = $"rarity:{color}";
            if (Cache.TryGetValue(key, out var cached))
                return cached;

            const string gemData = "M16,3 L27,14 L16,29 L5,14 Z M16,3 L16,29 M5,14 L27,14";
            var image = BuildVectorIcon(gemData, color, Color.FromArgb(95, color.R, color.G, color.B));
            Cache[key] = image;
            return image;
        }

        /// <summary>Іконка підземелля: IconPath → dungeon_N.png → default_dungeon.png → вектор.</summary>
        public static ImageSource GetDungeonIcon(string? iconPath, int dungeonId, int requiredGearScore)
        {
            var loaded = LoadImageSafe(iconPath)
                      ?? LoadImageSafe($"Images/Dungeons/dungeon_{dungeonId}.png")
                      ?? LoadImageSafe("Images/Dungeons/default_dungeon.png");
            if (loaded != null)
                return loaded;

            Color color = requiredGearScore switch
            {
                < 50 => Color.FromRgb(78, 140, 87),
                < 250 => Color.FromRgb(61, 107, 153),
                < 800 => Color.FromRgb(168, 85, 247),
                _ => Color.FromRgb(185, 48, 48)
            };

            int variant = Math.Abs(dungeonId) % 5;
            string key = $"dungeon:{variant}:{color}";
            if (Cache.TryGetValue(key, out var cached))
                return cached;

            string data = variant switch
            {
                0 => "M6,28 L6,15 A10,10 0 0 1 26,15 L26,28 M12,28 L12,18 A4,4 0 0 1 20,18 L20,28",
                1 => "M8,14 A8,8 0 1 1 24,14 L24,20 L21,22 L21,27 L11,27 L11,22 L8,20 Z",
                2 => "M6,26 L24,8 M21,5 L27,11 M6,8 L24,26 M5,11 L11,5",
                3 => "M9,28 L11,10 L8,10 L8,5 L12,5 L12,8 L15,8 L15,5 L17,5 L17,8 L20,8 L20,5 L24,5 L24,10 L21,10 L23,28 Z",
                _ => "M16,3 C21,9 26,14 25,21 A9,9 0 0 1 7,21 C6,15 11,11 13,8 C13,13 17,12 16,3 Z"
            };

            var image = BuildVectorIcon(data, color, Color.FromArgb(45, color.R, color.G, color.B));
            Cache[key] = image;
            return image;
        }

        /// <summary>Іконка монети для поточного рівня валюти (мідь/залізо/срібло/золото).</summary>
        public static ImageSource GetCurrencyIcon(decimal? amount)
        {
            string tier = CurrencyHelper.GetPrimaryTier(amount);
            var loaded = LoadImageSafe($"Images/Currency/coin_{tier}.png");
            if (loaded != null)
                return loaded;

            Color color = tier switch
            {
                "dragonite" => Color.FromRgb(249, 115, 22),
                "adamant" => Color.FromRgb(168, 85, 247),
                "mithril" => Color.FromRgb(56, 189, 248),
                "platinum" => Color.FromRgb(229, 231, 235),
                "gold" => Color.FromRgb(234, 179, 8),
                "silver" => Color.FromRgb(203, 213, 225),
                "iron" => Color.FromRgb(148, 163, 184),
                _ => Color.FromRgb(205, 127, 50)
            };

            string key = $"coin:{tier}";
            if (Cache.TryGetValue(key, out var cached))
                return cached;

            const string coinData = "M16,4 A12,12 0 1 0 16.1,4 Z M16,9 A7,7 0 1 0 16.1,9 Z";
            var image = BuildVectorIcon(coinData, color, Color.FromArgb(80, color.R, color.G, color.B));
            Cache[key] = image;
            return image;
        }

        private static Uri? ResolveImageUri(string path)
        {
            if (path.StartsWith("pack://", StringComparison.OrdinalIgnoreCase))
                return new Uri(path, UriKind.Absolute);

            if (Path.IsPathRooted(path))
                return File.Exists(path) ? new Uri(path, UriKind.Absolute) : null;

            string normalized = path.Replace('/', Path.DirectorySeparatorChar).TrimStart(Path.DirectorySeparatorChar);
            string localPath = Path.Combine(AppContext.BaseDirectory, normalized);
            if (File.Exists(localPath))
                return new Uri(localPath, UriKind.Absolute);

            return null;
        }

        private static string GetSlotGeometryData(int slotId) => slotId switch
        {
            1 => "M7,18 A9,10 0 0 1 25,18 L27,24 L21,24 L20,19 L12,19 L11,24 L5,24 Z M16,6 L16,13",
            2 => "M9,6 L13,8 L19,8 L23,6 L27,11 L24,15 L23,27 L9,27 L8,15 L5,11 Z",
            3 => "M25,5 L27,7 L14,20 L17,23 L15,25 L12,22 L7,27 L5,25 L10,20 L7,17 L9,15 L12,18 Z",
            4 => "M7,6 L25,6 L25,16 C25,22 16,27 16,27 C16,27 7,22 7,16 Z M16,9 L16,23 M10,14 L22,14",
            5 => "M16,4 L20,9 L16,12 L12,9 Z M16,12 A7,7 0 1 0 16.1,12",
            6 => "M9,5 L17,5 L17,19 L25,21 L25,27 L8,27 L8,20 L9,19 Z",
            _ => "M5,11 L27,11 L27,26 L5,26 Z M5,11 L9,6 L23,6 L27,11 M14,15 L18,15 L18,19 L14,19 Z"
        };

        private static ImageSource BuildVectorIcon(string pathData, Color strokeColor, Color fillColor)
        {
            var group = new DrawingGroup();

            group.Children.Add(new GeometryDrawing(
                Brushes.Transparent,
                null,
                new RectangleGeometry(new System.Windows.Rect(0, 0, 32, 32))));

            var fillBrush = new SolidColorBrush(fillColor);
            fillBrush.Freeze();

            var strokeBrush = new SolidColorBrush(strokeColor);
            strokeBrush.Freeze();

            var pen = new Pen(strokeBrush, 2.0)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round
            };
            pen.Freeze();

            var geometry = Geometry.Parse(pathData);
            group.Children.Add(new GeometryDrawing(fillBrush, pen, geometry));
            group.Freeze();

            var drawingImage = new DrawingImage(group);
            drawingImage.Freeze();
            return drawingImage;
        }
    }
}
