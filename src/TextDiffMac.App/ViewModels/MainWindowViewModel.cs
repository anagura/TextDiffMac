using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TextDiffMac.App.Models;
using TextDiffMac.Core.Models;
using TextDiffMac.Core.Services;

namespace TextDiffMac.App.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    private readonly TextDiffService _diffService = new();
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "TextDiffMac", "settings.json");

    [ObservableProperty] private string? _leftFilePath;
    [ObservableProperty] private string? _rightFilePath;
    [ObservableProperty] private string _statusMessage = "比較するテキストファイルを選択してください";
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private int _selectedIndex = -1;

    public ObservableCollection<DiffLine> LeftLines { get; } = new();
    public ObservableCollection<DiffLine> RightLines { get; } = new();

    public MainWindowViewModel()
    {
        LoadSettings();
    }

    partial void OnLeftFilePathChanged(string? value) => SaveSettings();
    partial void OnRightFilePathChanged(string? value) => SaveSettings();

    partial void OnSelectedIndexChanged(int oldValue, int newValue)
    {
        // 前の選択を解除
        if (oldValue >= 0)
        {
            if (oldValue < LeftLines.Count) LeftLines[oldValue].IsSelected = false;
            if (oldValue < RightLines.Count) RightLines[oldValue].IsSelected = false;
        }
        // 新しい選択を設定
        if (newValue >= 0)
        {
            if (newValue < LeftLines.Count) LeftLines[newValue].IsSelected = true;
            if (newValue < RightLines.Count) RightLines[newValue].IsSelected = true;
        }
    }

    private void LoadSettings()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var json = File.ReadAllText(SettingsPath);
                var settings = JsonSerializer.Deserialize<AppSettings>(json);
                if (settings != null)
                {
                    LeftFilePath = settings.LeftFilePath;
                    RightFilePath = settings.RightFilePath;
                }
            }
        }
        catch { /* 読み込み失敗は無視 */ }
    }

    private void SaveSettings()
    {
        try
        {
            var directory = Path.GetDirectoryName(SettingsPath);
            if (directory != null && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var settings = new AppSettings
            {
                LeftFilePath = LeftFilePath,
                RightFilePath = RightFilePath
            };

            var json = JsonSerializer.Serialize(settings);
            File.WriteAllText(SettingsPath, json);
        }
        catch { /* 保存失敗は無視 */ }
    }

    partial void OnSearchTextChanged(string value)
    {
        ApplySearch();
    }

    private void ApplySearch()
    {
        var query = SearchText;
        bool hasQuery = !string.IsNullOrWhiteSpace(query);

        foreach (var line in LeftLines.Concat(RightLines))
        {
            foreach (var fragment in line.Fragments)
            {
                fragment.IsSearchMatch = hasQuery && fragment.Text.Contains(query, StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    [RelayCommand]
    private async Task SelectLeftFileAsync()
    {
        var path = await SelectFileAsync("左側のファイルを選択");
        if (path != null) LeftFilePath = path;
    }

    [RelayCommand]
    private async Task SelectRightFileAsync()
    {
        var path = await SelectFileAsync("右側のファイルを選択");
        if (path != null) RightFilePath = path;
    }

    private async Task<string?> SelectFileAsync(string title)
    {
        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop ||
            desktop.MainWindow == null) return null;

        var topLevel = TopLevel.GetTopLevel(desktop.MainWindow);
        if (topLevel == null) return null;

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = false
        });

        return files.Count > 0 ? files[0].Path.LocalPath : null;
    }

    [RelayCommand]
    private async Task CompareAsync()
    {
        if (string.IsNullOrEmpty(LeftFilePath) || string.IsNullOrEmpty(RightFilePath))
        {
            StatusMessage = "両方のファイルを選択してください";
            return;
        }

        IsBusy = true;
        StatusMessage = "比較中...";

        try
        {
            var leftText = await File.ReadAllTextAsync(LeftFilePath);
            var rightText = await File.ReadAllTextAsync(RightFilePath);

            var result = await Task.Run(() => _diffService.Compare(leftText, rightText));

            LeftLines.Clear();
            RightLines.Clear();

            foreach (var line in result.LeftLines) LeftLines.Add(line);
            foreach (var line in result.RightLines) RightLines.Add(line);

            if (!string.IsNullOrEmpty(SearchText))
            {
                ApplySearch();
            }

            SelectedIndex = -1;
            StatusMessage = $"比較完了: {LeftLines.Count} 行";
        }
        catch (Exception ex)
        {
            StatusMessage = $"エラー: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void GoToNextDiff()
    {
        if (LeftLines.Count == 0) return;

        int start = Math.Max(0, SelectedIndex);
        bool inDiffBlock = LeftLines[start].Type != DiffLineType.Unchanged;

        for (int i = start + 1; i < LeftLines.Count; i++)
        {
            bool isDiff = LeftLines[i].Type != DiffLineType.Unchanged && LeftLines[i].Type != DiffLineType.Empty;
            
            if (inDiffBlock)
            {
                // 現在が差分中の場合、一旦差分が終わるのを待ってから次の差分を探す
                if (!isDiff) inDiffBlock = false;
            }
            else
            {
                // 差分を見つけたらそこへジャンプ
                if (isDiff)
                {
                    SelectedIndex = i;
                    return;
                }
            }
        }
        
        // 見つからなかった場合、最初の差分へループ（任意）
        for (int i = 0; i < start; i++)
        {
             if (LeftLines[i].Type != DiffLineType.Unchanged && LeftLines[i].Type != DiffLineType.Empty)
             {
                 SelectedIndex = i;
                 return;
             }
        }
    }

    [RelayCommand]
    private void GoToPreviousDiff()
    {
        if (LeftLines.Count == 0) return;

        int start = SelectedIndex < 0 ? LeftLines.Count - 1 : SelectedIndex;
        bool inDiffBlock = LeftLines[start].Type != DiffLineType.Unchanged;

        for (int i = start - 1; i >= 0; i--)
        {
            bool isDiff = LeftLines[i].Type != DiffLineType.Unchanged && LeftLines[i].Type != DiffLineType.Empty;

            if (inDiffBlock)
            {
                if (!isDiff) inDiffBlock = false;
            }
            else
            {
                if (isDiff)
                {
                    // 差分ブロックの先頭を見つけるためにさらに遡る
                    while (i > 0 && LeftLines[i - 1].Type != DiffLineType.Unchanged && LeftLines[i - 1].Type != DiffLineType.Empty)
                    {
                        i--;
                    }
                    SelectedIndex = i;
                    return;
                }
            }
        }
    }

    /// <summary>
    /// 左の内容を右に上書き (CMD+ALT+→)
    /// </summary>
    [RelayCommand]
    private async Task CopyLeftToRightAsync()
    {
        await MergeLineAsync(isLeftToRight: true);
    }

    /// <summary>
    /// 右の内容を左に上書き (CMD+ALT+←)
    /// </summary>
    [RelayCommand]
    private async Task CopyRightToLeftAsync()
    {
        await MergeLineAsync(isLeftToRight: false);
    }

    private async Task MergeLineAsync(bool isLeftToRight)
    {
        if (SelectedIndex < 0 || SelectedIndex >= LeftLines.Count || SelectedIndex >= RightLines.Count)
            return;

        var leftLine = LeftLines[SelectedIndex];
        var rightLine = RightLines[SelectedIndex];

        // 差分行でなければ何もしない
        if (leftLine.Type == DiffLineType.Unchanged && rightLine.Type == DiffLineType.Unchanged)
            return;

        string? targetPath = isLeftToRight ? RightFilePath : LeftFilePath;
        if (string.IsNullOrEmpty(targetPath)) return;

        // ターゲット側のファイルを DiffLines から再構築
        var sourceLines = isLeftToRight ? LeftLines : RightLines;
        var targetLines = isLeftToRight ? RightLines : LeftLines;
        var sourceLine = isLeftToRight ? leftLine : rightLine;

        var newFileLines = new List<string>();
        for (int i = 0; i < targetLines.Count; i++)
        {
            if (i == SelectedIndex)
            {
                // ソース側の内容で置き換え（Empty でなければ追加）
                if (sourceLine.Type != DiffLineType.Empty)
                    newFileLines.Add(sourceLine.Text);
                // Empty の場合は行を削除（追加しない）
            }
            else
            {
                // Empty 以外の行はそのまま残す
                if (targetLines[i].Type != DiffLineType.Empty)
                    newFileLines.Add(targetLines[i].Text);
            }
        }

        try
        {
            // ファイルを保存
            await File.WriteAllTextAsync(targetPath, string.Join("\n", newFileLines));

            // 現在位置を保存して再比較
            int savedIndex = SelectedIndex;
            await CompareAsync();

            // 位置を復元（行数が変わっている可能性があるので範囲チェック）
            if (savedIndex < LeftLines.Count)
                SelectedIndex = savedIndex;

            StatusMessage = isLeftToRight
                ? $"左→右にマージしました (行 {savedIndex + 1})"
                : $"右→左にマージしました (行 {savedIndex + 1})";
        }
        catch (Exception ex)
        {
            StatusMessage = $"マージエラー: {ex.Message}";
        }
    }
}

