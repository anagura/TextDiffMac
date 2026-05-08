using System.Collections.Generic;
using DiffPlex;
using DiffPlex.DiffBuilder;
using DiffPlex.DiffBuilder.Model;
using TextDiffMac.Core.Models;

namespace TextDiffMac.Core.Services;

public class TextDiffService
{
    private readonly ISideBySideDiffBuilder _builder;

    public TextDiffService()
    {
        _builder = new SideBySideDiffBuilder(new Differ());
    }

    public DiffResult Compare(string leftText, string rightText)
    {
        var result = _builder.BuildDiffModel(leftText, rightText);
        var diffResult = new DiffResult();

        // 左側の行を構築
        foreach (var line in result.OldText.Lines)
        {
            diffResult.LeftLines.Add(CreateDiffLine(line));
        }

        // 右側の行を構築
        foreach (var line in result.NewText.Lines)
        {
            diffResult.RightLines.Add(CreateDiffLine(line));
        }

        return diffResult;
    }

    private DiffLine CreateDiffLine(DiffPiece line)
    {
        var diffLine = new DiffLine
        {
            LineNumber = line.Position,
            Text = line.Text,
            Type = MapType(line.Type)
        };

        if (line.SubPieces != null && line.SubPieces.Count > 0)
        {
            foreach (var subPiece in line.SubPieces)
            {
                diffLine.Fragments.Add(new TextFragment
                {
                    Text = subPiece.Text,
                    Type = MapType(subPiece.Type)
                });
            }
        }
        else
        {
            // サブピースがない場合は行全体を1つのフラグメントとして扱う
            diffLine.Fragments.Add(new TextFragment
            {
                Text = line.Text,
                Type = MapType(line.Type)
            });
        }

        return diffLine;
    }

    private DiffLineType MapType(ChangeType type)
    {
        return type switch
        {
            ChangeType.Inserted => DiffLineType.Added,
            ChangeType.Deleted => DiffLineType.Removed,
            ChangeType.Modified => DiffLineType.Modified,
            ChangeType.Unchanged => DiffLineType.Unchanged,
            ChangeType.Imaginary => DiffLineType.Empty,
            _ => DiffLineType.Unchanged
        };
    }
}
