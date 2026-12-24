# WPF の Material Design 5 移行調査

2026-12-24 時点、調査対象は `1fb981b2`。以下のファイルパスは原則として [VMagicMirrorConfig](VMagicMirrorConfig/) からの相対パス。検証は一時コピーで実施した。

## 判断

**MaterialDesignThemes と MaterialDesignColors の更新に着手してよい。** 初回は Material Design 2（MD2）、ライトテーマ、現在のタブ構成と配色を維持する。Dragablz の更新、MD3 の採用、詳細設定の再配置、ダークテーマの提供はそれぞれ別に判断できる。

4.2.1 にも Dark 辞書があり、配置の整理にも 5 系は必須ではない。先に上げる利点は、新しいブラシ名とテンプレートの寸法を前提に今後の設定画面を設計でき、UI 再配置の前に見た目の差を切り分けられること。パッケージの版だけを変えるリリースは不可。

| 依存 | 現行 | 初回の推奨 | 根拠 |
|---|---|---|---|
| MaterialDesignThemes | 4.2.1 | 5.4.0 | [安定版](https://www.nuget.org/packages/MaterialDesignThemes)の実パッケージに `net10.0-windows7.0` 向け DLL あり |
| MaterialDesignColors | 2.0.3 | 5.4.0 | Themes 5.4.0 は Colors 5.4.0 以上に依存。明示参照を合わせる |
| Dragablz | [0.0.3.223](https://www.nuget.org/packages/Dragablz/0.0.3.223) | 据え置き | [0.0.3.234](https://www.nuget.org/packages/Dragablz) でも選択線の旧キー依存は同じ |
| MahApps.Metro / Microsoft.Xaml.Behaviors.Wpf | 2.4.11 / 1.1.161 | 据え置き | 現行の MetroWindow、ダイアログ、Slider を維持。Themes の Behaviors 要件は 1.1.142 以上 |

[プロジェクト](VMagicMirrorConfig/VMagicMirrorConfig.csproj) は `net10.0-windows`、`win-x86`、自己完結型。配布先の変更は想定しない。パッケージの依存条件は NuGet 配布物の nuspec と復元結果で確認した。

## 検証結果とその範囲

- 版だけ上げると影の指定で MC4005 / MC3072。影と辞書を修正し旧ブラシ互換辞書を読み込むとビルドは通るが、詳細設定を読み込むと数字アイコンと変換リソースでそれぞれ例外を再現した。
- 下記の対処を入れた 5.4.0 ＋ Dragablz 0.0.3.223 の一時コピーで通常の Debug/x86 ビルドが成功。警告 0、エラー 0。[既存テスト](VMagicMirrorTest/) は 176 件全件合格。比較用のコードやデザイン時の回避処理は、このビルド・テストには含めていない。
- 別の描画検証では、現行、5.4.0 ＋ .223、5.4.0 ＋ .234 を比較。各構成で実際の App 辞書と両ウィンドウの XAML を読み込み、メインのタブ領域を 580 × 54 px、96 DPI で描画した。ホーム選択時の日本語・英語・韓国語・簡体字・繁体字・スペイン語 × VMCP 表示／非表示の **12 条件すべてで PNG が現行と一致**。手のタブ選択中の VMCP 非表示／再表示では選択位置が 6 → 5 → 6、VMCP 選択中に隠すと 3 → 2（0 始まり）。この 3 画像も一致した。詳細設定は 10 ヘッダーの生成と青い選択線を確認した。
- 描画には WPF のデザインモードと `RenderTargetBitmap` を使用。通常起動処理を止め、未初期化モデルを参照する HandTrackingPanel と LayoutSettingPanel の DataContext を両側で省略。デザイン時には Behavior が自動で付かないため、実装済みの `TabVisibilityBehavior` を手動で接続し、VM のフラグと合わせて切り替えた。タイトルバー、実入力、アニメーション、実行時の自動接続、Unity 連携、高 DPI、配布ビルドはこの結果に含まない。

## 移行時に直す箇所

[公式の 5.0 移行ガイド](https://github.com/MaterialDesignInXAML/MaterialDesignInXamlToolkit/discussions/3466) は **4.9.0 → 5.0.0** が対象。今回は [4.6 の Card・影・ComboBox の変更](https://github.com/MaterialDesignInXAML/MaterialDesignInXamlToolkit/releases/tag/v4.6.0) も通過し、さらに [5.2 のグローバル変換リソース削除](https://github.com/MaterialDesignInXAML/MaterialDesignInXamlToolkit/releases/tag/v5.2.0) が影響する。[5.4 までのリリース履歴](https://github.com/MaterialDesignInXAML/MaterialDesignInXamlToolkit/releases) と併せて確認する。

1. [App.xaml](VMagicMirrorConfig/App.xaml) のマージ順を保つ。先頭の言語辞書は [LanguageSelector](VMagicMirrorConfig/Model/Localization/LanguageSelector.cs) と [LocalizedString](VMagicMirrorConfig/Model/Localization/LocalizedStringGetter.cs) が `MergedDictionaries[0]` で交換・参照する。次に MahApps の Controls、Fonts、Light.Blue、MD の Light、**MaterialDesign2.Defaults.xaml**、Recommended の Primary/Blue と **Secondary/Yellow**、Dragablz の materialdesign.xaml。従来の `MaterialDesignTheme.Defaults.xaml` と `Recommended/Accent/` を置換する。
2. `ShadowAssist.ShadowDepth="Depth1"` を `ElevationAssist.Elevation="Dp2"` に置換する。App の Card、[StreamingPanel](VMagicMirrorConfig/View/ControlPanel/StreamingPanel.xaml) の ToggleButton、[EffectSettingPanel](VMagicMirrorConfig/View/SettingWindowTabs/EffectSettingPanel.xaml) の Card の 3 箇所。前二者は Setter の Property と Value を変更する。
3. [WordToMotionSettingPanel.xaml 223–232 行](VMagicMirrorConfig/View/SettingWindowTabs/WordToMotionSettingPanel.xaml#L223) の `Number0BoxOutline` ～ `Number9BoxOutline` を `Number_0BoxOutline` ～ `Number_9BoxOutline` に変更する。旧名は XAML 読み込み時に失敗する。`ABC` は `Abc` として解決した。メインの 7 アイコンは図形データも一致した。
4. [EffectSettingPanel.xaml 368 行](VMagicMirrorConfig/View/SettingWindowTabs/EffectSettingPanel.xaml#L368) の `InvertBooleanConverter` を、パネルの Resources に登録した既存の [BooleanReverseConverter](VMagicMirrorConfig/View/Code/Converter/BooleanReverseConverter.cs) へ変更する。固定影を「常に」使う場合にもう一方のチェック欄が無効になることも見る。
5. アプリから直接参照する主要な旧ブラシ 8 種は、コメントを除き 24 XAML・55 参照。試作ではアイコンなども含め計 26 XAML と csproj に差分が出た。参照中の MD2 ボタン、見出し、ComboBox 等の名前付きスタイルは 5.4.0 の辞書で解決でき、`ObsoleteStyles` は不要だった。

### 色を保つための置換表

| 4.2.1 のキー | 移行先または対応 | 実測したライト配色 |
|---|---|---|
| `PrimaryHueMidBrush` / `PrimaryHueLightBrush` | `MaterialDesign.Brush.Primary` / `.Primary.Light` | 青 `#2196F3` と薄青 `#90CAF9` を維持 |
| `MaterialDesignBody` / `MaterialDesignBodyLight` | `MaterialDesign.Brush.Foreground` / `.ForegroundLight` | 黒のアルファが DD → E5、89 → 7F。薄い説明文を確認 |
| `MaterialDesignBackground` | `MaterialDesign.Brush.Card.Background` | 白を維持。`MaterialDesign.Brush.Background` は `#F1F1F1` |
| `MaterialDesignToolForeground` / `MaterialDesignValidationErrorBrush` | `MaterialDesign.Brush.ToolBar.Item.Foreground` / `.ValidationError` | `#616161` / `#B00020` |
| `SecondaryHueMidBrush` | 従来の警告背景を保つなら `Secondary700` から専用ブラシを作る | 配信と顔設定の警告は従来 `#FFD600`。新しい既定の Secondary は `#FFEA00` |
| `Accent400` / `Accent400Foreground`（Color） | `Secondary400` / `Secondary400Foreground` | Buddy 等の `SecondaryAccentBrush` は `#FFEA00`、文字は `#DD000000` |

同じ Blue/Yellow でも 5.4.0 の `BundledTheme` に単純に替えると、実測で主色上の前景が白から黒、薄青が `#6EC6FF` に変わり、`Primary400` や `Primary500` も引けなかった。初回は Recommended 辞書を維持する理由がある。アプリ独自のタブ背景とセクション背景は `#F3F3F3`、本文領域は `#E3E3E3` のままにする。

### Dragablz との境界

[作者の導入記事](https://dragablz.net/2015/02/09/how-to-use-the-material-design-theme-with-dragablz-tab-controlgithub/) は旧配色キーを前提に通常スタイルを説明している。VMagicMirror が使うのは [Alternate スタイル](https://github.com/ButchersBoy/Dragablz/blob/master/Dragablz/Themes/MaterialDesign.xaml#L3228-L3305)。公開ソースと配布 DLL の両方を確認した。

- .223 と .234 の Alternate はいずれも選択線に `PrimaryHueMidBrush`、通常前景に `MaterialDesignColumnHeader`、枠に `MaterialDesignPaper` を参照する。新キーだけの単体検証で .223 の `IndicatorBrush` は未設定、互換キーを足すと `#2196F3`。独自ヘッダーだけ青くなって選択線が消える問題をビルドでは検出できない。
- 初動の切り分けには `MaterialDesignTheme.ObsoleteBrushes.xaml` が使える。公式は暫定扱い。試作ではこの辞書を外し、上の 3 キーを順に `MaterialDesign.Brush.Primary`、`.Header.Foreground`、`.Background` へ対応付けた。基底スタイル等に備え `MaterialDesignBody`、`PrimaryHueMidForegroundBrush`、`PrimaryHueLightBrush`、`PrimaryHueLightForegroundBrush` も補い、既存の `SecondaryAccentBrush` を維持した。7 キーすべてがメインタブに必須という意味ではない。アプリ内は新キーを使い、旧名を提供する範囲を明示する。
- .234 は通常スタイルの線色参照が `SecondaryAccentBrush` から `SecondaryHueMidBrush` に変わり、同梱の `DragablzItem.cs` にはドラッグ開始距離の判定が加わる。両版とも NuGet 上で MD への版依存はない。今回の目的では同時更新の利点が小さい。
- [MainWindow](VMagicMirrorConfig/View/Windows/MainWindow.xaml#L90) の `ControlPanelTabControl`、高さ 50、余白 8,6、16 のアイコン、10 の太字、直下の高さ 4 の矩形を残す。前景は独自の選択 index 変換で青 `#2196F3` と灰 `#7F7F7F` に分かれる。メインは 6～7 タブで `FixedHeaderCount=6`、[詳細設定](VMagicMirrorConfig/View/Windows/SettingWindow.xaml#L39) は左 10 タブで同 5。固定数をタブ総数に合わせる変更は別判断にする。
- [VMCP の表示制御](VMagicMirrorConfig/View/Code/TabVisibilityBehavior.cs) は Items を全再構築する。[初回ガイド](VMagicMirrorConfig/View/Guide/GuideOverlay.xaml.cs#L313) は選択イベント後のコンテンツ生成と祖先の `DragablzItem` の領域に依存。タブ部品の交換やテンプレート変更にはこの検証も必要になる。

## 後続の改修に備える範囲

- **配置** — 詳細設定 10 パネルに `SectionBorder` 系の参照が 35 箇所、横方向指定が 52 箇所ある。同じ枠はメインでも使う。今回は全体の暗黙スタイルと寸法を維持し、次回は詳細設定の範囲で見出し、設定行、補足、操作ボタンの余白を揃える。[LayoutSettingPanel](VMagicMirrorConfig/View/SettingWindowTabs/LayoutSettingPanel.xaml#L90) に実幅 310 未満で操作を下段に送る実例がある。最小幅 430・通常幅 600、長い翻訳で折り返せるかを先に試す。
- **テーマ** — [MD のテーマ切替](https://github.com/MaterialDesignInXAML/MaterialDesignInXamlToolkit/wiki/Advanced-Theming) と [MahApps 側の ControlzEx](https://github.com/ControlzEx/ControlzEx/blob/develop/src/ControlzEx/Theming/ThemeManager.cs)、アプリ独自色を分けて管理する。辞書単体では `PaletteHelper` で背景が `#F1F1F1` から `#323232` に変わっても MahApps の Gray2 は不変だった。ガイドの白背景、[固定の白黒系変換](VMagicMirrorConfig/View/Code/Converter/BooleanToForegroundConverter.cs)、Buddy ログ色も別途確認する。ユーザーが設定する色のプレビューは UI 配色から除外する。
- **切替方式** — 今回触る色は用途を区別し、将来辞書ごと差し替える参照には `DynamicResource` を検討する。タブの変換クラスが返す Brush や、試作で `StaticResource` を元に色をバインドした互換ブラシは、辞書の交換だけでは古いオブジェクトを保持し得る。ライブ切替を採る場合は、選択を変えずに開いたままの画面まで追従するか確認する。

## マージ前の確認項目

1. 通常起動と配布構成で、メイン、詳細設定全タブ、色編集、キー割当、保存・読込、MahApps ダイアログ、Snackbar を開く。XAML 例外と未解決リソースを確認する。
2. 100 / 125 / 150% 表示でメインの選択線、文字切れ、ホバー、クリック、ドラッグ、キーボード移動、VMCP 切替、初回ガイドの穴とフォーカスを現行と比較する。VMCP 自身と後続タブを選択した状態を含める。
3. 言語切替後もタイトル、本文、タブが更新されるか確認する。詳細設定では影、ComboBox の候補・選択、入力欄のヒント、チェック欄の連動、警告色、狭幅時のスクロールを確認する。

メインタブの見た目や選択動作が崩れる、詳細設定が開けない、言語切替が壊れる場合はマージを見送る。細かな文字濃度や影の差は、可読性と操作性を確認して個別に判断できる。
