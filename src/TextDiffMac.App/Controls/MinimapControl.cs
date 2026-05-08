using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using TextDiffMac.Core.Models;

namespace TextDiffMac.App.Controls;

public class MinimapControl : Control
{
    public static readonly StyledProperty<IBrush?> BackgroundProperty =
        AvaloniaProperty.Register<MinimapControl, IBrush?>(nameof(Background));

    public IBrush? Background
    {
        get => GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    public static readonly StyledProperty<IList<DiffLine>?> LinesProperty =
        AvaloniaProperty.Register<MinimapControl, IList<DiffLine>?>(nameof(Lines));

    public IList<DiffLine>? Lines
    {
        get => GetValue(LinesProperty);
        set => SetValue(LinesProperty, value);
    }

    static MinimapControl()
    {
        AffectsRender<MinimapControl>(BackgroundProperty, LinesProperty);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == LinesProperty)
        {
            if (change.OldValue is INotifyCollectionChanged oldCollection)
            {
                oldCollection.CollectionChanged -= OnLinesCollectionChanged;
            }

            if (change.NewValue is INotifyCollectionChanged newCollection)
            {
                newCollection.CollectionChanged += OnLinesCollectionChanged;
            }
            
            InvalidateVisual();
        }
    }

    private void OnLinesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // コレクションの中身が変わったら再描画をリクエスト
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        if (Background != null)
        {
            context.DrawRectangle(Background, null, new Rect(Bounds.Size));
        }

        var lines = Lines;
        if (lines == null || lines.Count == 0) return;

        double totalHeight = Bounds.Height;
        double totalWidth = Bounds.Width;
        
        if (totalHeight <= 0 || totalWidth <= 0) return;

        double lineHeight = totalHeight / lines.Count;

        for (int i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            if (line.Type == DiffLineType.Unchanged || line.Type == DiffLineType.Empty) continue;

            int start = i;
            while (i + 1 < lines.Count && lines[i + 1].Type == line.Type)
            {
                i++;
            }
            int count = i - start + 1;

            var brush = GetBrush(line.Type);
            // 少なくとも 1px の高さを持たせる（非常に巨大なファイル対策）
            double h = Math.Max(lineHeight * count, 1.0);
            var rect = new Rect(0, start * lineHeight, totalWidth, h);
            context.DrawRectangle(brush, null, rect);
        }
    }

    private IBrush GetBrush(DiffLineType type)
    {
        return type switch
        {
            DiffLineType.Added => Brushes.LightGreen,
            DiffLineType.Removed => Brushes.Salmon,
            DiffLineType.Modified => Brushes.Gold,
            _ => Brushes.Transparent
        };
    }
}
