---
layout: page
title: Change Device Textures
lang: en
---

# Tips: Change Device Textures

Open the advanced settings window, select **Layout**, and scroll down to **Device appearance** to change device images and colors.

## Change an image or color

1. Expand the device group and click **Choose PNG**.
2. VMagicMirror copies the selected image to the folder below and applies it immediately. If you edit the original image, select it again to update the copy.
3. Click **Restore** to return to the default image. This deletes the file shown in the confirmation dialog.

All save slots share the same images. Files you placed manually can also be overwritten or deleted. Back up any files you want to keep in a separate folder first.

Click the color swatch to choose a tint. VMagicMirror multiplies the image colors by this tint and saves it per slot. Choosing a PNG sets the tint to white. Restoring the default image restores the device's original tint. The color reset button keeps the current image and resets the tint to white for a custom image or the original tint for a default image.

Manga effects only support image changes. To change the steering wheel image, use the manual method below.

## Place images manually

Before starting `VMagicMirror.exe`, open `(My Documents)\VMagicMirror_Files\Textures`. Create the folder if it does not exist.

Use the following file names for your PNG images.

* Keyboard key image: `key.png`
* Touch pad: `pad.png`
* Gamepad body: `gamepad_body.png`
* MIDI controller note area: `midi_note.png`
* MIDI controller knob area: `midi_knob.png`
* Pen, when pen tablet motion enabled: `pen.png`
* Pen tablet, when pen tablet motion enabled: `pen_tablet.png`
* Arcade stick parts: `arcade_stick.png`
* Car steering: `car_handle.png`
* Manga effect key down: `manga_keydown.png`
* Manga effect enter key down: `manga_enter_keydown.png`
* Manga effect mouse click: `manga_click.png`
* Manga effect gamepad button: `manga_gamepad_button.png`
* Manga effect gamepad stick: `manga_gamepad_stick.png`

Only add files for the images you want to change. Remove a file to restore its default image. Restart VMagicMirror to apply manual changes.

## Prepare your images

Use the UV templates below for the gamepad and pen. We recommend a solid color for the steering wheel.

Other devices use the images directly. The first example below shows a custom keyboard and touchpad.

For files starting with `manga_`, use a landscape image with a 4:3 aspect ratio.

<div class="row">

{% include docimg.html file="/images/tips/change_texture.png" customclass="col s4 m4 l4" imgclass="fit-doc-img" %}

{% include docimg.html file="/images/tips_model/gamepad_template.png" customclass="col s4 m4 l4" imgclass="fit-doc-img" %}

{% include docimg.html file="/images/tips_model/pen_template.png" customclass="col s4 m4 l4" imgclass="fit-doc-img" %}

</div>
