using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;

namespace TextDiffMac.Core.Models;

public enum DiffLineType
{
    Unchanged,
    Added,
    Removed,
    Modified, // 変更あり
    Empty // 左右の行数を合わせるための空行
}

public partial class TextFragment : ObservableObject
{
    [ObservableProperty] private string _text = string.Empty;
    [ObservableProperty] private DiffLineType _type;
    [ObservableProperty] private bool _isSearchMatch;
}

public partial class DiffLine : ObservableObject
{
    public int? LineNumber { get; set; }
    public string Text { get; set; } = string.Empty;
    public DiffLineType Type { get; set; }
    
    [ObservableProperty] private bool _isSelected;
    
    // 行内の詳細な差分
    public List<TextFragment> Fragments { get; set; } = new();
    
    // 行の状態を示す記号 (+, -, ~, " ")
    public string Symbol => Type switch
    {
        DiffLineType.Added => "+",
        DiffLineType.Removed => "-",
        DiffLineType.Modified => "~",
        DiffLineType.Unchanged => " ",
        _ => " "
    };
}

public class DiffResult
{
    public List<DiffLine> LeftLines { get; set; } = new();
    public List<DiffLine> RightLines { get; set; } = new();
}
