using System;
using System.Globalization;
using System.Windows.Data;

namespace D365LabelCreator.Views;

/// <summary>Maps a bool to an opacity so an inactive (unselected) section can be dimmed.</summary>
public sealed class BoolToOpacityConverter : IValueConverter
{
    public double TrueOpacity { get; set; } = 1.0;
    public double FalseOpacity { get; set; } = 0.4;

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is true ? TrueOpacity : FalseOpacity;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>True when the value is not null — used to detect the sorted column (SortDirection set).</summary>
public sealed class NotNullConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value != null;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
