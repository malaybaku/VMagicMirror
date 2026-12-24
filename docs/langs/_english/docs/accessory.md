---
layout: page
title: Accessory
lang: en
---

# Accessory

<div class="row">
{% include docimg.html file="./images/docs/accessory_header.png" customclass="col s12 m6 l6" imgclass="fit-doc-img" %}
</div>

*See bottom section about license of the 3D model used in this page's screenshots.

#### What are accessories?
{: .doc-sec2 }

On the `Accessory` tab, you can load images and 3D models and attach them to your avatar.

<div class="doc-ul" markdown="1">

- PNG is the only supported image format.
- For 3D models, you can use GLB or glTF files.
- You can use a numbered sequence of PNG images for an animated accessory.

</div>

VRM, the file format used for avatars, is based on glTF. GLB is the binary form of glTF.

For tips on finding 3D models in these formats, see [Get GLB Data](../../tips/get_glb_data).

<div class="note-area" markdown="1">

**NOTE**

The `Import` and `Delete` buttons described in the Usage section below are available in VMagicMirror v5.5.0 and later.

In v5.4.0 and earlier, add your accessory files (such as `.png` and `.glb` files) directly to `Documents\VMagicMirror_Files\Accessory`. Follow the folder structure described below, then click `Reload` or restart VMagicMirror to load the accessories.

</div>


#### Usage
{: .doc-sec2 }

To add an accessory, click `Import` on the `Accessory` tab and choose a format.

<div class="doc-ul" markdown="1">

- `PNG image` — Select one `.png` file.
- `PNG sequence` — Select a folder with images named in playback order, such as `000.png` and `001.png`. The top level must contain at least one `.png` file and no other file types.
- `GLB / glTF` — Select one `.glb` or `.gltf` file. VMagicMirror imports a `.glb` file on its own. For a `.gltf` file, it imports the entire folder containing the file.

</div>

Keep the following in mind when importing accessories.

<div class="doc-ul" markdown="1">

- Use a dedicated folder for each PNG sequence or glTF model. VMagicMirror copies all files and subfolders, including any unrelated files.
- For glTF, put exactly one `.gltf` file at the top level of the folder. Keep textures and `.bin` files in their original locations within that folder.
- When importing a new glTF model, check that the source folder shown in the confirmation dialog contains only files for that model before clicking `OK`.

</div>

VMagicMirror copies imported accessories to `Documents\VMagicMirror_Files\Accessory`.

To replace an accessory, click `Import` again and select the updated file or folder with the same name.

<div class="row">
{% include docimg.html file="./images/docs/accessory_folder_structure.png" customclass="col s6 m4 l4" imgclass="fit-doc-img" %}
{% include docimg.html file="./images/docs/accessory_item_edit.png" customclass="col s6 m4 l4" imgclass="fit-doc-img" %}
</div>

Use the checkbox next to each accessory to show or hide it. To delete an accessory, click the trash icon to the right of its name.

Expand an accessory to edit its properties.

<div class="doc-ul" markdown="1">

- `Display Name`: The name, which is displayed when the UI is folded.
- `Attach to `: Select where to attach the accessory.
- `2D Foreground Mode`: Keep the accessory in the foreground. See below for details.
- `Position`: Specify the local position. Also editable by `Free Layout`.
- `Rotation`: Specify the local rotation. Also editable by `Free Layout`.
- `Scale`: Specify the scale. Also editable by `Free Layout`.
- `FPS`: Available on numbered png, to decide how fast to play animation.

</div>

`2D Foreground Mode` is available only for image accessories. Turn it on to keep the image in the foreground at all times.

VMagicMirror positions the image based on where it would appear with this mode turned off.

<div class="note-area" markdown="1">

**NOTE**

It is a bit difficult to adjust accessory's position for 2D Foreground Mode. Following is one of the recommended way.

<div class="doc-ul" markdown="1">

- Turn off `2D Foreground Mode`, and adjust accessory's pose by `Free Layout`, to attach them at specific position (e.g. eyes or mouth).
- Then, turn on `2D Foreground Mode` to check the appearance is what you want.
- If further adjust needed, then edit in control panel's text, or again turn off `2D Foreground Mode` to adjust it by `Free Layout`.

</div>

</div>


#### About License of 3D Model in Screenshots
{: .doc-sec2 }

[Low poly Christmas deer horns accessory](https://sketchfab.com/3d-models/low-poly-christmas-deer-horns-accessory-5e5d4500345445cfa5dc7848ebd278ba) by 3D Bear is licensed under [Creative Commons Attribution](http://creativecommons.org/licenses/by/4.0/).
