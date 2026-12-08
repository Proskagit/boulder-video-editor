using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;

namespace AiVideoEditor.UI.Rendering;

/// <summary>D088 §4: an encoded picture's bytes as a bitmap (the export dialog's cover).</summary>
public sealed class JpegBitmapConverter : IValueConverter
{
    public static readonly JpegBitmapConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not byte[] bytes) return null;
        using var stream = new MemoryStream(bytes);
        return new Bitmap(stream);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
