---
layout: page
title: Change Device Textures
lang: en
---

# Tips: Change Device Textures

<div class="note-area" markdown="1">

**NOTE**

This guide applies to VMagicMirror v5.4.0 and earlier.

For v5.5.0 and later, see [Device appearance on the Layout tab](../../docs/layout/#device-appearance).

</div>

## Replace an image

Before starting VMagicMirror, place your PNG files in `(My Documents)\VMagicMirror_Files\Textures`. Use the file names below for the images you want to replace. You can leave out any images you want to keep at their defaults.

<div class="doc-ul" markdown="1">

* Keyboard key image: `key.png`
* Touchpad: `pad.png`
* Gamepad body: `gamepad_body.png`
* MIDI controller note area: `midi_note.png`
* MIDI controller knob area: `midi_knob.png`
* Pen: `pen.png`
* Pen tablet: `pen_tablet.png`
* Arcade stick parts: `arcade_stick.png`
* Steering wheel: `car_handle.png`
* Manga effect key down: `manga_keydown.png`
* Manga effect enter key down: `manga_enter_keydown.png`
* Manga effect mouse click: `manga_click.png`
* Manga effect gamepad button: `manga_gamepad_button.png`
* Manga effect gamepad stick: `manga_gamepad_stick.png`

</div>

Start VMagicMirror to apply the images. To restore a default image, move the corresponding file out of the folder and restart VMagicMirror.

## Prepare your images

For the keyboard, prepare an image of a single key. VMagicMirror repeats it on every key. We recommend a solid color for the steering wheel.

For manga effects, use a landscape image with a 4:3 aspect ratio.

The first image below shows a custom keyboard and touchpad. Use the UV templates in the second and third images to prepare your gamepad and pen textures, respectively.

<div class="row">

{% include docimg.html file="/images/tips/change_texture.png" customclass="col s4 m4 l4" imgclass="fit-doc-img" %}

{% include docimg.html file="/images/tips_model/gamepad_template.png" customclass="col s4 m4 l4" imgclass="fit-doc-img" %}

{% include docimg.html file="/images/tips_model/pen_template.png" customclass="col s4 m4 l4" imgclass="fit-doc-img" %}

</div>
