---
layout: page
title: キーボードやタッチパッドの見た目を変更する
---

# キーボードやタッチパッドの見た目を変更する

<div class="note-area" markdown="1">

**NOTE**

このページはVMagicMirror v5.4.0以前をお使いの方向けです。

v5.5.0以降をお使いの場合は、[レイアウトの「デバイスの見た目」](../../docs/layout/#device-appearance) を参照してください。

</div>

## 画像の差し替え方

VMagicMirrorを起動する前に、`(マイドキュメント)\VMagicMirror_Files\Textures` フォルダにPNG画像を置きます。差し替えたい画像だけを、次のファイル名で用意してください。

<div class="doc-ul" markdown="1">

* キーボードのキー画像: `key.png`
* タッチパッド: `pad.png`
* ゲームパッド: `gamepad_body.png`
* MIDIコントローラのノート: `midi_note.png`
* MIDIコントローラのノブ: `midi_knob.png`
* ペンタブレット使用時のペン: `pen.png`
* ペンタブレット: `pen_tablet.png`
* アーケードスティック: `arcade_stick.png`
* 車のハンドル: `car_handle.png`
* マンガ風エフェクトのキー押下: `manga_keydown.png`
* マンガ風エフェクトのENTERキー押下: `manga_enter_keydown.png`
* マンガ風エフェクトのマウスクリック: `manga_click.png`
* マンガ風エフェクトのゲームパッドボタン押下: `manga_gamepad_button.png`
* マンガ風エフェクトのスティック操作: `manga_gamepad_stick.png`

</div>

VMagicMirrorを起動すると画像が反映されます。標準の画像に戻すには、該当するファイルを別の場所に移してからVMagicMirrorを再起動します。

## 画像の作り方

キーボードにはキー1個分の画像を用意します。すべてのキーに同じ画像が使われます。車のハンドルには単色の画像を推奨します。

マンガ風エフェクトには、横長でアスペクト比が4:3の画像を用意します。

下の画像は左から、キーボードとタッチパッドの差し替え例、ゲームパッドのUVテンプレート、ペンのUVテンプレートです。ゲームパッドとペンは、テンプレートに合わせて画像を作成してください。

<div class="row">

{% include docimg.html file="/images/tips/change_texture.png" customclass="col s4 m4 l4" imgclass="fit-doc-img" %}

{% include docimg.html file="/images/tips_model/gamepad_template.png" customclass="col s4 m4 l4" imgclass="fit-doc-img" %}

{% include docimg.html file="/images/tips_model/pen_template.png" customclass="col s4 m4 l4" imgclass="fit-doc-img" %}

</div>
