---
layout: page
title: キーボードやタッチパッドの見た目を変更する
---

# キーボードやタッチパッドの見た目を変更する

詳細設定ウィンドウの「レイアウト」最下部にある「デバイスの見た目」で、キーボードやタッチパッドなどの画像と色を変更できます。

## 画面から変更する

1. 変更したいデバイスのグループを開き、「画像を選択」でPNG画像を選びます。
2. 画像が下記のフォルダにコピーされ、その場で反映されます。選択した元画像を編集した場合は、もう一度選択してください。
3. 標準の画像に戻すには「元に戻す」を押します。確認画面に表示されたファイルが削除されます。

画像は全セーブスロットで共通です。以前に手動で配置した画像も上書き・削除の対象になります。必要な画像はあらかじめ別の場所にバックアップしてください。

色のボタンを押すと、画像に乗算する色を選べます。色は設定ごとに保存されます。画像を選ぶと色は白になり、標準の画像に戻すとデバイスごとの初期色になります。

色のリセットボタンを押すと、画像はそのままで、差し替え中なら白、標準の画像ならデバイスの初期色に戻ります。

マンガ風エフェクトは画像のみ変更できます。車のハンドルは下記の手動での差し替えのみ対応しています。

## 手動で画像を配置する

`VMagicMirror.exe`を起動する前に`(マイドキュメント)\VMagicMirror_Files\Textures`フォルダを開きます。フォルダがない場合は作成してください。

このフォルダへ差し替えたい画像を追加します。ファイル名は次のようにしてください。

* キーボードのキー画像: `key.png`
* タッチパッド: `pad.png`
* ゲームパッド: `gamepad_body.png`
* MIDIコントローラのノート: `midi_note.png`
* MIDIコントローラのノブ: `midi_knob.png`
* ペンタブレット使用時のペン: `pen.png`
* ペンタブレット使用時のペンタブレット: `pen_tablet.png`
* アーケードスティック: `arcade_stick.png`
* 車のハンドル: `car_handle.png`
* マンガ風エフェクトのキー押下: `manga_keydown.png`
* マンガ風エフェクトのENTERキー押下: `manga_enter_keydown.png`
* マンガ風エフェクトのマウスクリック: `manga_click.png`
* マンガ風エフェクトのゲームパッドボタン押下: `manga_gamepad_button.png`
* マンガ風エフェクトのスティック操作: `manga_gamepad_stick.png`

デフォルトのままでよいものについては、ファイルが無い状態のままにします。手動で画像を追加・削除した場合は、VMagicMirrorを再起動すると反映されます。

## 画像の作り方

ゲームパッドとペンについては以下のUVテンプレートを参考にしてください。車のハンドルにはUVテンプレートがないため、単色画像による差し替えを推奨しています。

それ以外については画像がほぼそのまま使用されるため、UVテンプレートはありません。下記の1枚目の画像では例として、キーボードとタッチパッドの画像が差し替わっています。

ファイル名が `manga_` から始まるエフェクト用の画像は、横長でアスペクト比が4:3の画像として用意します。

<div class="row">

{% include docimg.html file="/images/tips/change_texture.png" customclass="col s4 m4 l4" imgclass="fit-doc-img" %}

{% include docimg.html file="/images/tips_model/gamepad_template.png" customclass="col s4 m4 l4" imgclass="fit-doc-img" %}

{% include docimg.html file="/images/tips_model/pen_template.png" customclass="col s4 m4 l4" imgclass="fit-doc-img" %}

</div>
