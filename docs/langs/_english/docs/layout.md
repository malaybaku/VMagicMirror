---
layout: page
title: Layout
lang: en
---

# Layout

Use the `Layout` tab to adjust the camera, arrange devices and customize their appearance.

<div class="row">
{% include docimg.html file="/images/docs/layout_top_1.png" customclass="col s12 m6 l6" imgclass="fit-doc-img" %}
</div>

#### Camera
{: .doc-sec2 }

`Free Camera Mode`: Check to enable camera position changing mode. Same as `Streaming` tab in control panel.

`Field of View[deg]`: Set camera field of view (FOV).

`Quick Save / Quick Load`: Save and load the viewpoint. Available in `Streaming` tab of control panel.

#### 2. Device Layout
{: .doc-sec2 }

`Free Layout Mode`: Check to custom device layouts. Available in Streaming tab of control panel.

#### 3. Visibility
{: .doc-sec2 }

`Keyboard and Touch Pad`: Check to show device. Available in `Streaming` tab of control panel.

`Gamepad`: Show or hide game controller. Available in `Streaming` tab of control panel.

`MIDI Controller`: Check to show device.

`Hide Unused Devices`: If checked, keyboard and gamepad like objects are automatially hidden during the avatar controller other devices. This option is off by default.

`Typing Effect`: Set typing effect.

When you select `Manga` under `Typing Effect`, gamepad inputs also trigger the effect, which appears in the foreground.


#### 4. Device appearance
{: #device-appearance .doc-sec2 }

<div class="note-area" markdown="1">

**NOTE**

For v5.4.0 or earlier, see [Change Device Textures](../../tips/change_textures/).

</div>

In v5.5.0 and later, you can change device images and colors while VMagicMirror is running. In the advanced settings window, open the `Layout` tab, scroll down to `Device appearance`, and expand the group for your device.

Click `Browse` next to `Image` to select a PNG file with any name. You can also enter the full path and press Enter or move to another field. If you edit the image, select the same file again to reload it.

Click `Clear` or empty the image field to restore the default image. The file stays on your computer.

Click `Edit Color` to choose a tint. VMagicMirror multiplies the image colors by this tint. Selecting an image when the field is empty sets the tint to white. Replacing or clearing the image keeps the current tint.

Click `Reset color` to restore white if an image is selected or the device's original tint if the field is empty. To restore all images and colors in this section, click the reset button next to `Device appearance`.

Each save slot stores image paths and colors. VMagicMirror does not copy the files. If an image cannot be loaded, VMagicMirror shows the default image and keeps your path and tint. If you moved the file, click `Browse` to select it again.

When you load settings from v5.4.0 or earlier, VMagicMirror automatically selects images with the expected file names in `(My Documents)\VMagicMirror_Files\Textures`. Leave those files in place to keep using them. After migration, use `Browse` to select any new images.

##### Preparing images

For the keyboard, prepare an image of a single key. VMagicMirror repeats it on every key. `Manga effects` only support image changes. We recommend landscape images with a 4:3 aspect ratio.

For the gamepad and pen, use the UV templates below to see which parts of the image appear on each surface of the 3D model. The gamepad template is on the left and the pen template is on the right.

<div class="row">
{% include docimg.html file="/images/tips_model/gamepad_template.png" customclass="col s6 m6 l6" imgclass="fit-doc-img" %}
{% include docimg.html file="/images/tips_model/pen_template.png" customclass="col s6 m6 l6" imgclass="fit-doc-img" %}
</div>

The steering wheel uses one image across all save slots. To change it, place `car_handle.png` in the `Textures` folder above before starting VMagicMirror. We recommend a solid color. To restore the default image, move the file elsewhere and restart VMagicMirror.
