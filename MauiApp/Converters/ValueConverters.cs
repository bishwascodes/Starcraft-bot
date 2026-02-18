using System.Globalization;

namespace MauiApp.Converters;

// NOTE: InvertedBoolConverter, IsNotNullConverter, and StringNotEmptyConverter
// are now using built-in CommunityToolkit.Maui converters.
// Only custom converters specific to this app are kept here.

public class StatusToColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string status)
        {
            return status switch
            {
                "In Game" => Colors.Green,
                "Connected" => Colors.Blue,
                "Disconnected" => Colors.Orange,
                _ => Colors.Gray
            };
        }
        return Colors.Gray;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class ResultToColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string result)
        {
            return result switch
            {
                "Win" => Color.FromArgb("#4CAF50"),
                "Loss" => Color.FromArgb("#F44336"),
                _ => Color.FromArgb("#FF9800")
            };
        }
        return Colors.Gray;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class ResultToEmojiConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        // Return empty - no emojis
        return string.Empty;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class BoolToOnlineConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is bool isOnline && isOnline ? "●" : "○";
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
