using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using TextDiffMac.Core.Models;

namespace TextDiffMac.App.Converters;

/// <summary>
/// MultiValueConverter: Type と IsSelected を受け取り、行の背景色を返す。
/// Values[0] = DiffLineType, Values[1] = bool (IsSelected)
/// </summary>
public class DiffLineBackgroundConverter : IMultiValueConverter
{
    private static readonly IBrush SelectedBrush = new SolidColorBrush(Color.Parse("#005a9e"));
    private static readonly IBrush AddedBrush = new SolidColorBrush(Color.Parse("#314a31"));
    private static readonly IBrush RemovedBrush = new SolidColorBrush(Color.Parse("#4a3131"));
    private static readonly IBrush ModifiedBrush = new SolidColorBrush(Color.Parse("#4a4a2d"));
    private static readonly IBrush EmptyBrush = new SolidColorBrush(Color.Parse("#252526"));

    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values.Count < 2) return Brushes.Transparent;

        bool isSelected = values[1] is true;
        if (isSelected)
            return SelectedBrush;

        var type = values[0] is DiffLineType t ? t : DiffLineType.Unchanged;
        return type switch
        {
            DiffLineType.Added => AddedBrush,
            DiffLineType.Removed => RemovedBrush,
            DiffLineType.Modified => ModifiedBrush,
            DiffLineType.Empty => EmptyBrush,
            _ => Brushes.Transparent
        };
    }
}
