using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using TextDiffMac.Core.Models;

namespace TextDiffMac.App.Converters;

public class DiffLineTypeToBrushConverter : IValueConverter
{
    // 選択時の背景色
    private static readonly IBrush SelectedBrush = new SolidColorBrush(Color.Parse("#005a9e"));

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        string? param = parameter?.ToString();
        bool isForeground = param == "Foreground";
        bool isHighlight = param == "Highlight";
        bool isMinimap = param == "Minimap";
        bool isBackground = param == null || param == "" || param == "Background";

        // DiffLine の場合、IsSelected をチェック
        if (isBackground && value is DiffLine line && line.IsSelected)
        {
            return SelectedBrush;
        }

        // 基本的な DiffLineType の取得
        DiffLineType type = value switch
        {
            DiffLineType t => t,
            TextFragment f => f.Type,
            DiffLine l => l.Type,
            _ => DiffLineType.Unchanged
        };

        if (value is TextFragment fragment && fragment.IsSearchMatch)
        {
            return isForeground ? Brushes.Black : Brushes.Orange;
        }

        if (isForeground || isMinimap)
        {
            return type switch
            {
                DiffLineType.Added => Brushes.LightGreen,
                DiffLineType.Removed => Brushes.Salmon,
                DiffLineType.Modified => Brushes.Gold,
                _ => isMinimap ? Brushes.Transparent : Brushes.Gray
            };
        }

        if (isHighlight)
        {
            return type switch
            {
                DiffLineType.Added => new SolidColorBrush(Color.Parse("#4d7a4d")),
                DiffLineType.Removed => new SolidColorBrush(Color.Parse("#7a4d4d")),
                _ => Brushes.Transparent
            };
        }

        return type switch
        {
            DiffLineType.Added => new SolidColorBrush(Color.Parse("#314a31")),
            DiffLineType.Removed => new SolidColorBrush(Color.Parse("#4a3131")),
            DiffLineType.Modified => new SolidColorBrush(Color.Parse("#4a4a2d")),
            DiffLineType.Empty => new SolidColorBrush(Color.Parse("#252526")),
            _ => Brushes.Transparent
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
