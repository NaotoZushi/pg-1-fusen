# PG Fusen

Windows 標準の付箋アプリを参考にした、C# / WPF 製のデスクトップ付箋アプリケーションです。

## 開発環境
- Windows 10 / 11
- Visual Studio 2022（.NET デスクトップ開発）
- .NET 10 SDK

## ビルド
```powershell
dotnet restore PG-Fusen.sln
dotnet build PG-Fusen.sln --configuration Release
dotnet test PG-Fusen.sln --configuration Release
```

## 現在の実装状況
- [x] WPF ソリューションと MVVM の基礎構成
- [x] 付箋一覧画面の初期 UI
- [x] 付箋モデルと新規作成コマンド
- [x] 付箋一覧画面から独立付箋ウィンドウを開く（ハイブリッド表示の基礎）
- [ ] 色変更・削除・サイズ変更
- [ ] 自動保存・起動時復元
- [ ] 手動バックアップ・復元
- [ ] 自動バックアップ
- [ ] GitHub Actions の初回実行確認

## 方針
実装ルールは [rules.md](rules.md) を参照してください。
