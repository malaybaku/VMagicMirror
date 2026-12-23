---
layout: page
title: Change Device Textures
lang: en
---

# Tips: Change Device Textures

Open the advanced settings window, select **Layout**, and scroll down to **Device appearance** to change device images and colors.

## Change an image or color

1. Expand the device group and click **Browse** to select a PNG file. You can also type the full path in the image field and press Enter or move to another field.
2. If you edit the image, select the same file again with **Browse** to reload it.
3. Click **Clear** or empty the image field to restore the default image. Your image file stays in place.

Each save slot stores its own image paths and colors. Keep your images in their original locations because settings files only contain paths to the images.

If an image cannot be loaded, VMagicMirror uses the default image and keeps your path and tint. Restore the file to its original location and reload the settings, or select the image in its new location.

Click **Edit Color** to choose a tint. VMagicMirror multiplies the image colors by this tint. Setting a path in an empty field changes the tint to white. Replacing or clearing a path keeps the current tint.

**Reset color** keeps the path and resets the tint to white if a path is set or to the device's original tint if the field is empty. The reset button next to **Device appearance** restores all images and colors in this section to their defaults.

Manga effects only support image changes.

## Using settings from older versions

When you load settings from a version that did not store image paths, VMagicMirror automatically selects the following files if it finds them in `(My Documents)\VMagicMirror_Files\Textures`. Leave these files in place if you want to keep using them.

Once you save settings in the new format, adding files to this folder will no longer select them automatically. Use **Browse** to select a file with any name.

* Keyboard key image: `key.png`
* Touch pad: `pad.png`
* Gamepad body: `gamepad_body.png`
* MIDI controller note area: `midi_note.png`
* MIDI controller knob area: `midi_knob.png`
* Pen, when pen tablet motion enabled: `pen.png`
* Pen tablet, when pen tablet motion enabled: `pen_tablet.png`
* Arcade stick parts: `arcade_stick.png`
* Manga effect key down: `manga_keydown.png`
* Manga effect enter key down: `manga_enter_keydown.png`
* Manga effect mouse click: `manga_click.png`
* Manga effect gamepad button: `manga_gamepad_button.png`
* Manga effect gamepad stick: `manga_gamepad_stick.png`

## Steering wheel

The steering wheel still uses one image across all slots. Place `car_handle.png` in the folder above before starting VMagicMirror. To restore the default image, move that file elsewhere and restart VMagicMirror.

## Prepare your images

Use the UV templates below for the gamepad and pen. We recommend a solid color for the steering wheel.

Other devices use the images directly. The first example below shows a custom keyboard and touchpad.

For manga effects, use a landscape image with a 4:3 aspect ratio.

<div class="row">

{% include docimg.html file="/images/tips/change_texture.png" customclass="col s4 m4 l4" imgclass="fit-doc-img" %}

{% include docimg.html file="/images/tips_model/gamepad_template.png" customclass="col s4 m4 l4" imgclass="fit-doc-img" %}

{% include docimg.html file="/images/tips_model/pen_template.png" customclass="col s4 m4 l4" imgclass="fit-doc-img" %}

</div>
