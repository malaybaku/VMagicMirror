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

#### 1. Camera
{: .doc-sec2 }

<div class="doc-ul" markdown="1">

- Enable `Free Camera Mode` to change the angle from which you view your avatar. You can also do this on the `Streaming` tab.
- Adjust `FOV [deg]` to set the camera's field of view.
- Use `Quick Save` to save the current view and `Quick Load` to restore it. Both options are also available on the `Streaming` tab.
- Click `Reset Position` to reset the camera view. You can also do this on the `Streaming` tab.

</div>

#### 2. Devices
{: .doc-sec2 }

Enable `Free Layout` to move and rotate devices such as the keyboard and touchpad. You can also do this on the `Streaming` tab.

#### 3. Device Visibility
{: .doc-sec2 }

<div class="doc-ul" markdown="1">

- Enable `Keyboard and Pad` to show the keyboard and touchpad. This option is also available on the `Streaming` tab.
- Enable `Gamepad` to show the gamepad. This option is also available on the `Streaming` tab.
- Enable `MIDI Controller` to show a MIDI controller with a fixed layout of 8 × 8 pads and four knobs.
- Enable `Hide Unused Devices` to automatically hide the keyboard, touchpad and gamepad when they are not in use, even if you have enabled them above. This option is off by default.
- Use `Typing Effect` to choose the effect that appears as you type when the keyboard is visible. You can also choose the effect on the `Streaming` tab.
- When you select `Manga` under `Typing Effect`, gamepad inputs also trigger the effect, which appears in the foreground.

</div>

#### 4. Device appearance
{: #device-appearance .doc-sec2 }

<div class="note-area" markdown="1">

**NOTE**

This feature is available in v5.5.0 and later. For v5.4.0 and earlier, see [Change Device Textures](../../tips/change_textures/).

</div>

Use the `Device appearance` section to replace device images and adjust their colors.

<div class="doc-ul" markdown="1">

- Click `Browse` next to `Image` to select a custom image (`.png`). To restore the default image, click `Clear` or empty the file path field.
- Click `Edit Color` to choose a tint for the image.
- Click `Reset color` to reset the tint to white if a custom image is selected, or to the device's original color if the field is empty.

</div>

If VMagicMirror cannot load an image, it displays the default image and keeps your file path and tint settings. If you moved the file, click `Browse` to select it again.

Keep the following in mind when creating custom images.

<div class="doc-ul" markdown="1">

- For the keyboard, use `Apply texture to` to choose how to display a custom image. The default image always appears on each key. Clearing the image keeps your selection.
  - `Each key` (default) stretches the same image to cover each key. We recommend a square image.
  - `Entire keyboard` displays one image across the keyboard, upright from the avatar's perspective. VMagicMirror crops the image around its center to fill the keyboard while preserving the aspect ratio. We recommend a wide image (about 21:9). Parts of the image that fall in the gaps between keys are hidden.
- For `Manga effects`, you can only change the images. We recommend landscape images with a 4:3 aspect ratio.
- For the gamepad and pen, use the UV maps below to position your artwork.

</div>

The gamepad UV map is on the left and the pen UV map is on the right.

<div class="row">
{% include docimg.html file="/images/tips_model/gamepad_template.png" customclass="col s6 m6 l6" imgclass="fit-doc-img" %}
{% include docimg.html file="/images/tips_model/pen_template.png" customclass="col s6 m6 l6" imgclass="fit-doc-img" %}
</div>

<div class="note-area" markdown="1">

**NOTE**

The steering wheel is an exception. In v5.5.0 and later, you still need to place its custom image in the folder used by earlier versions. See [Change Device Textures](../../tips/change_textures/).

</div>
