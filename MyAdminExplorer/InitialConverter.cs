using System;
using System.Globalization;
using System.Windows.Data;

namespace SentinelPath.Wpf;

public sealed class InitialConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is string { Length: > 0 } login ? StringInfo.GetNextTextElement(login).ToUpperInvariant() : "";

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}
