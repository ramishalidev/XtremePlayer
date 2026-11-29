using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace XtremePlayer.Converters
{
    public class BoolToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool bValue = value is bool b && b;
            if (parameter?.ToString() == "Inverse")
                bValue = !bValue;
            return bValue ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value is Visibility v && v == Visibility.Visible;
        }
    }

    public class InverseBoolConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value is bool b && !b;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value is bool b && !b;
        }
    }

    public class NullToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool isNull = value == null ||
                          (value is string s && string.IsNullOrEmpty(s)) ||
                          (value is int count && count == 0);
            if (parameter?.ToString() == "Inverse")
                isNull = !isNull;
            return isNull ? Visibility.Collapsed : Visibility.Visible;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class ImageUrlConverter : IValueConverter
    {
        public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string url &&
                !string.IsNullOrWhiteSpace(url) &&
                Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
                (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            {
                try
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = uri;
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.DecodePixelWidth = parameter is string pw && int.TryParse(pw, out var w) ? w : 200;
                    bitmap.EndInit();
                    if (bitmap.CanFreeze) bitmap.Freeze();
                    return bitmap;
                }
                catch
                {
                    return null;
                }
            }
            return null;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class RatingToStarsConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is double rating)
            {
                int stars = Math.Clamp((int)Math.Round(rating), 0, 5);
                return new string('★', stars) + new string('☆', 5 - stars);
            }
            return "☆☆☆☆☆";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class FavoriteIconConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value is bool b && b ? "★" : "☆";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class FavoriteColorConverter : IValueConverter
    {
        private static readonly SolidColorBrush FavoriteBrush = CreateFrozenBrush(Color.FromRgb(0xF5, 0x9E, 0x0B));
        private static readonly SolidColorBrush DefaultBrush = CreateFrozenBrush(Color.FromRgb(0x94, 0xA3, 0xB8));

        private static SolidColorBrush CreateFrozenBrush(Color color)
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value is bool b && b ? FavoriteBrush : DefaultBrush;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class TimeSpanFormatConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is TimeSpan ts)
            {
                return ts.Hours > 0
                    ? $"{ts.Hours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}"
                    : $"{ts.Minutes:D2}:{ts.Seconds:D2}";
            }
            return "00:00";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class StatusToBrushConverter : IValueConverter
    {
        private static readonly SolidColorBrush ActiveBrush = CreateFrozenBrush(Color.FromRgb(0x22, 0xC5, 0x5E));
        private static readonly SolidColorBrush ErrorStatusBrush = CreateFrozenBrush(Color.FromRgb(0xEF, 0x44, 0x44));
        private static readonly SolidColorBrush WarningStatusBrush = CreateFrozenBrush(Color.FromRgb(0xF5, 0x9E, 0x0B));

        private static SolidColorBrush CreateFrozenBrush(Color color)
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var status = (value as string)?.Trim();
            if (string.IsNullOrEmpty(status)) return WarningStatusBrush;

            if (status.Equals("Active", StringComparison.OrdinalIgnoreCase))
                return ActiveBrush;

            if (status.Equals("Expired", StringComparison.OrdinalIgnoreCase) ||
                status.Equals("Banned", StringComparison.OrdinalIgnoreCase) ||
                status.Equals("Disabled", StringComparison.OrdinalIgnoreCase))
                return ErrorStatusBrush;

            return WarningStatusBrush;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class RatingVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var str = (value as string)?.Trim();
            if (string.IsNullOrEmpty(str) || str == "0" || str == "0.0" || str == "N/A")
                return Visibility.Collapsed;
            return Visibility.Visible;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class RoundedClipConverter : IMultiValueConverter
    {
        public object? Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values.Length < 2 ||
                values[0] is not double w ||
                values[1] is not double h ||
                w <= 0 || h <= 0 ||
                double.IsNaN(w) || double.IsNaN(h))
            {
                return null;
            }

            double tl = 10, tr = 10, br = 0, bl = 0;
            if (parameter is string p)
            {
                var parts = p.Split(',');
                if (parts.Length == 1 && double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var uniform))
                {
                    tl = tr = br = bl = uniform;
                }
                else if (parts.Length == 4)
                {
                    _ = double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out tl);
                    _ = double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out tr);
                    _ = double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out br);
                    _ = double.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out bl);
                }
            }

            if (tl == tr && tr == br && br == bl)
            {
                double ur = Math.Clamp(tl, 0, Math.Min(w, h) / 2);
                var rect = new RectangleGeometry(new Rect(0, 0, w, h), ur, ur);
                rect.Freeze();
                return rect;
            }

            double maxR = Math.Min(w, h) / 2;
            tl = Math.Clamp(tl, 0, maxR);
            tr = Math.Clamp(tr, 0, maxR);
            br = Math.Clamp(br, 0, maxR);
            bl = Math.Clamp(bl, 0, maxR);

            var geom = new StreamGeometry();
            using (var ctx = geom.Open())
            {
                ctx.BeginFigure(new Point(tl, 0), true, true);
                ctx.LineTo(new Point(w - tr, 0), true, false);
                if (tr > 0) ctx.ArcTo(new Point(w, tr), new Size(tr, tr), 0, false, SweepDirection.Clockwise, true, false);
                ctx.LineTo(new Point(w, h - br), true, false);
                if (br > 0) ctx.ArcTo(new Point(w - br, h), new Size(br, br), 0, false, SweepDirection.Clockwise, true, false);
                ctx.LineTo(new Point(bl, h), true, false);
                if (bl > 0) ctx.ArcTo(new Point(0, h - bl), new Size(bl, bl), 0, false, SweepDirection.Clockwise, true, false);
                ctx.LineTo(new Point(0, tl), true, false);
                if (tl > 0) ctx.ArcTo(new Point(tl, 0), new Size(tl, tl), 0, false, SweepDirection.Clockwise, true, false);
            }
            geom.Freeze();
            return geom;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
