# TextDiffMac

.NET 10 と Avalonia UI で構築された、macOS に最適化された高性能テキスト比較ツールです。

![Main Window](https://raw.githubusercontent.com/username/TextDiffMac/main/screenshots/main.png) <!-- 実際のリポジトリ作成後に画像を差し替えられます -->

## 特徴

- **サイドバイサイド比較**: DiffPlex エンジンによる正確な差分検出。
- **インライン・マージ**: `Cmd + Alt + ←/→` で行単位の同期が可能。
- **同期スクロール**: 左右のビューを完璧に同期。
- **サマリミニマップ**: 大規模ファイルでも差分位置を一目で把握。ドラッグによるクイックスクロール対応。
- **高速ナビゲーション**: `Alt + ↑/↓` で次の差分、前の差分へ瞬時にジャンプ。
- **検索機能**: ファイル内のキーワード検索とハイライト表示。
- **ダークモード最適化**: macOS に馴染むダークテーマ設計。

## 使い方

### 基本操作
- **ファイル選択**: ツールバーのボタンから左右のファイルを選択し、「比較開始」をクリックします。
- **差分移動**: `Alt + Up` / `Alt + Down`
- **マージ (左→右)**: `Cmd + Alt + Right`
- **マージ (右→左)**: `Cmd + Alt + Left`
- **スクロール**: マウスホイール、または右端のミニマップをドラッグします。

## ビルド・実行方法

### 必須環境
- .NET 10 SDK

### 実行
```bash
dotnet run --project src/TextDiffMac.App/TextDiffMac.App.csproj
```

### ビルド
```bash
dotnet publish src/TextDiffMac.App/TextDiffMac.App.csproj -c Release -r osx-arm64 --self-contained
```

## ライセンス
MIT License
