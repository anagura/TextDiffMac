using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using TextDiffMac.App.Controls;
using TextDiffMac.App.ViewModels;
using TextDiffMac.Core.Models;

namespace TextDiffMac.App.Views;

public partial class MainWindow : Window
{
    private bool _isSyncing;
    private bool _isDraggingMinimap;
    private const double FixedLineHeight = 25.0;

    public MainWindow()
    {
        InitializeComponent();

        var leftListBox = this.FindControl<ListBox>("LeftListBox");
        var rightListBox = this.FindControl<ListBox>("RightListBox");

        if (leftListBox != null && rightListBox != null)
        {
            leftListBox.AddHandler(ScrollViewer.ScrollChangedEvent, (s, e) => SyncScroll(leftListBox, rightListBox));
            rightListBox.AddHandler(ScrollViewer.ScrollChangedEvent, (s, e) => SyncScroll(rightListBox, leftListBox));
        }

        DataContextChanged += (s, e) =>
        {
            if (DataContext is MainWindowViewModel vm)
            {
                vm.PropertyChanged += OnViewModelPropertyChanged;
            }
        };
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainWindowViewModel.SelectedIndex))
        {
            if (DataContext is MainWindowViewModel vm && vm.SelectedIndex >= 0 && !_isDraggingMinimap && !_isSyncing)
            {
                var leftListBox = this.FindControl<ListBox>("LeftListBox");
                var rightListBox = this.FindControl<ListBox>("RightListBox");

                if (leftListBox != null && vm.SelectedIndex < vm.LeftLines.Count)
                {
                    leftListBox.ScrollIntoView(vm.LeftLines[vm.SelectedIndex]);
                }
                if (rightListBox != null && vm.SelectedIndex < vm.RightLines.Count)
                {
                    rightListBox.ScrollIntoView(vm.RightLines[vm.SelectedIndex]);
                }
            }
        }
    }

    private void SyncScroll(ListBox source, ListBox target)
    {
        if (_isSyncing || _isDraggingMinimap) return;

        var sourceSv = FindScrollViewer(source);
        var targetSv = FindScrollViewer(target);

        if (sourceSv != null && targetSv != null)
        {
            if (Math.Abs(sourceSv.Offset.Y - targetSv.Offset.Y) > 0.1)
            {
                _isSyncing = true;
                try
                {
                    targetSv.Offset = new Vector(targetSv.Offset.X, sourceSv.Offset.Y);
                }
                finally
                {
                    _isSyncing = false;
                }
            }
        }
    }

    private void OnMinimapPointerPressed(object sender, PointerPressedEventArgs e)
    {
        _isDraggingMinimap = true;
        e.Pointer.Capture(sender as Control);
        ScrollToMinimapPoint(sender, e.GetPosition(sender as Control));
    }

    private void OnMinimapPointerMoved(object sender, PointerEventArgs e)
    {
        if (_isDraggingMinimap)
        {
            ScrollToMinimapPoint(sender, e.GetPosition(sender as Control));
        }
    }

    private void OnMinimapPointerReleased(object sender, PointerReleasedEventArgs e)
    {
        _isDraggingMinimap = false;
        e.Pointer.Capture(null);
    }

    private void ScrollToMinimapPoint(object sender, Point point)
    {
        if (sender is MinimapControl minimap && minimap.Lines is { Count: > 0 } lines && DataContext is MainWindowViewModel vm)
        {
            double percent = Math.Clamp(point.Y / minimap.Bounds.Height, 0, 1);
            int index = (int)(percent * lines.Count);
            index = Math.Clamp(index, 0, lines.Count - 1);

            _isSyncing = true;
            try
            {
                foreach (var name in new[] { "LeftListBox", "RightListBox" })
                {
                    var listBox = this.FindControl<ListBox>(name);
                    if (listBox != null)
                    {
                        var sv = FindScrollViewer(listBox);
                        if (sv != null)
                        {
                            double targetY = (index * FixedLineHeight) - (sv.Viewport.Height / 2);
                            sv.Offset = new Vector(sv.Offset.X, Math.Max(0, targetY));
                        }
                    }
                }

                if (vm.SelectedIndex != index)
                {
                    vm.SelectedIndex = index;
                }
            }
            finally
            {
                _isSyncing = false;
            }
        }
    }

    private ScrollViewer? FindScrollViewer(Visual visual)
    {
        if (visual is ScrollViewer sv) return sv;
        foreach (var child in visual.GetVisualChildren())
        {
            var result = FindScrollViewer(child);
            if (result != null) return result;
        }
        return null;
    }
}
