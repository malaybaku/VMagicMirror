---
layout: page
title: アクセサリー
---

# アクセサリー

<div class="row">
{% include docimg.html file="./images/docs/accessory_header.png" customclass="col s12 m6 l6" imgclass="fit-doc-img" %}
</div>

※画像中のアクセサリのうち、3Dモデルのライセンスについては本ページ最下部をご覧下さい。

#### アクセサリー機能とは
{: .doc-sec2 }

`アクセサリー`タブでは画像または3Dモデルを読み込ませてアバターの身体に装着できます。

<div class="doc-ul" markdown="1">

- 画像はpng形式のみに対応しています。
- 3Dモデルはglb、またはglTFファイルに対応しています。
- アニメーションするアクセサリーとして、連番のpng画像も読み込めます。

</div>

3Dモデルの対応形式であるglb/glTFは、アバターのファイル形式(VRM)の基盤となっている形式です。

この形式で3Dモデルを入手する方法については[GLBデータの入手方法](../../tips/get_glb_data)を参照下さい。

<div class="note-area" markdown="1">

**NOTE**

後述する「使用方法」セクションにおいて、「インポート」ボタンや削除ボタンによるアクセサリーの追加/削除はv5.5.0以降で使用できます。

v5.4.0以前の場合、後述の説明を参照しながら `(マイドキュメント)\VMagicMirror_Files\Accessory` フォルダに直接 `.png`, `.glb` ファイル等を追加して、 `再読み込み` を実行するか、VMagicMirrorを再起動することでアクセサリーとして読み込まれます。

</div>


#### 使用方法
{: .doc-sec2 }

アクセサリーを追加するには、`アクセサリー`タブで`インポート`を選択します。

<div class="doc-ul" markdown="1">

- `PNG画像` は、`.png` ファイルを1つ選択します。
- `連番PNG` は、`000.png`、`001.png` のように再生順に名前を付けた画像のフォルダを選択します。フォルダ直下には `.png` ファイルだけを1枚以上入れてください。
- `GLB / glTF` は、`.glb` または `.gltf` ファイルを1つ選択します。`.glb` はファイル単体、`.gltf` はそのファイルが存在するフォルダ全体を取り込みます。

</div>

インポート時には下記に注意してください。

<div class="doc-ul" markdown="1">

- 連番PNGとglTFはサブフォルダや無関係なファイルもすべてコピーされるため、アクセサリーごとに専用のフォルダを用意してください。
- glTFの場合はフォルダ直下に `.gltf` ファイルを1つだけ置き、テクスチャや `.bin` ファイルも元のフォルダ構成で入れてください。
- glTFの新規インポート時は、確認画面に表示されたコピー元フォルダがglTFのデータ専用のフォルダであることを確認してから `OK` を押してください。

</div>

インポートしたアクセサリーは `(マイドキュメント)\VMagicMirror_Files\Accessory` 以下にコピーされます。

アクセサリーを差し替える場合、インポート済みのものと同名のファイルやフォルダを再度 `インポート` します。

<div class="row">
{% include docimg.html file="./images/docs/accessory_folder_structure.png" customclass="col s6 m4 l4" imgclass="fit-doc-img" %}
{% include docimg.html file="./images/docs/accessory_item_edit.png" customclass="col s6 m4 l4" imgclass="fit-doc-img" %}
</div>

各アクセサリのチェックボックスで表示/非表示を切り替えられます。また、アクセサリー名の右端にある削除アイコンからアクセサリーを削除できます。

各アイテムの編集項目は次の通りです。

<div class="doc-ul" markdown="1">

- `表示名`: アイテムを折りたたんだときに表示される名称を設定します。
- `配置先`: アイテムをアバターの身体のどの部分に固定するかを指定します。
- `2Dのまま最前面に表示`: アイテムを常に最前面に表示します。(後述)
- `Position`: アイテムの位置を指定します。`フリーレイアウト`での直接編集もできます。
- `Rotation`: アイテムの回転を指定します。`フリーレイアウト`での直接編集もできます。
- `Scale`: アイテムのスケールを指定します。`フリーレイアウト`での直接編集もできます。
- `FPS`: 連番png画像でのみ表示されます。アニメーションのFPSを5-30の範囲で指定します。

</div>

`2Dのまま最前面に表示`は画像のアクセサリー専用の機能で、オンにすると画像をつねに最前面に表示できます。

最前面表示ではアクセサリー位置の決定方法がやや特殊で、`2Dのまま最前面に表示`がオフだった場合の表示位置を基準にして位置が確定します。

<div class="note-area" markdown="1">

**NOTE**

この調整作業はアクセサリー機能を使う上で直感的に操作しづらい部分です。一例として、次の手順をお試し下さい。

<div class="doc-ul" markdown="1">

- `2Dのまま最前面に表示`を一度オフにしたあと、`フリーレイアウト`でアクセサリーを所定の配置先(目や口など)に移動する
- その後、`2Dのまま最前面に表示`をオンにし、見た目が想定通りになるか確認する
- 位置を調整したい場合、テキストで直接調整するか、または`2Dのまま最前面に表示`を再度オフにして位置を調整する

</div>

</div>

#### 本ページの画像で使用している3Dモデルのライセンスについて
{: .doc-sec2 }

[Low poly Christmas deer horns accessory](https://sketchfab.com/3d-models/low-poly-christmas-deer-horns-accessory-5e5d4500345445cfa5dc7848ebd278ba) by 3D Bear is licensed under [Creative Commons Attribution](http://creativecommons.org/licenses/by/4.0/).
