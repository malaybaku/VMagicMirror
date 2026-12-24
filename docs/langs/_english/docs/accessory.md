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

#### What is Accessory Feature?
{: .doc-sec2 }

Accessory feature supports loading images and 3D models to attach to avatar's body.

<div class="doc-ul" markdown="1">

- Supported image format is png.
- Supported 3D model format is glb and glTF.
- You can use a numbered sequence of PNG images for an animated accessory.

</div>

Glb and glTF are the file format which is the base of avatar's format (VRM).

Please see [Get GLB Data](../../tips/get_glb_data) tips about how to get those 3D model files.


#### Usage
{: .doc-sec2 }

**Add an accessory**

On the `Accessory` tab of the control panel, click `Import` and choose the accessory type.

<div class="doc-ul" markdown="1">

- `PNG image` — Select one `.png` file.
- `PNG sequence` — Select a folder with images named in playback order, such as `000.png` and `001.png`. The top level must contain at least one `.png` file and no other file types.
- `GLB / glTF` — Select one `.glb` or `.gltf` file. VMagicMirror imports a `.glb` file on its own. For a `.gltf` file, it imports **the entire folder containing the file**.

</div>

Use a dedicated folder for each PNG sequence or glTF model. VMagicMirror copies all subfolders and files, including unrelated files.
For glTF, put exactly one `.gltf` file at the top level and keep textures and `.bin` files in their original locations within the folder.
When importing a new glTF model, check that the source folder shown in the confirmation dialog contains only files for that model before clicking `OK`.

VMagicMirror imports accessories into `Documents\VMagicMirror_Files\Accessory` and refreshes the list automatically. If the accessory is already at its destination, VMagicMirror simply reloads the list without copying anything or asking for confirmation.

**Replace an accessory**

Import the edited accessory again. Keep the same file name for a PNG image or GLB model, or the same folder name for a PNG sequence or glTF model. Check the destination path and click `OK` to keep the accessory's display name, placement, and visibility.
For glTF models, the confirmation dialog shows the source folder first and the destination folder second. Check both paths before continuing.

**Replacing a folder removes all of its previous contents.** Any old frames or other files missing from the new folder will be removed.
You can only replace a folder that VMagicMirror recognizes as an accessory of the same type.

If you use `Open Folder` to add or edit files directly in the `Accessory` folder, click `Reload` afterward.

**Delete an accessory**

Click the trash icon at the right end of the accessory row, check the path, and click `OK`.
For PNG images and GLB models, this deletes the file in the `Accessory` folder.
For PNG sequences and glTF models, it deletes the entire accessory folder, including all subfolders and other files.

**Deletion cannot be undone.** All saves share the same accessory files, so replacing or deleting a file affects other saves too.
If a hotkey toggled the deleted accessory, its action changes to `(Do Nothing)`. Importing an accessory with the same name again does not restore the assignment.
To hide an accessory temporarily, clear the checkbox next to its name.

**Rename an accessory**

Click `Open Folder`, rename the file or folder, then click `Reload`.

<div class="note-area" markdown="1">

**NOTE**

Renaming a file or folder resets the accessory's placement unless you only change the capitalization.
To change only the name shown in the list, edit `Display Name` instead.

</div>

<div class="row">
{% include docimg.html file="./images/docs/accessory_folder_structure.png" customclass="col s6 m4 l4" imgclass="fit-doc-img" %}
{% include docimg.html file="./images/docs/accessory_item_edit.png" customclass="col s6 m4 l4" imgclass="fit-doc-img" %}
</div>

Use the checkbox next to each accessory to show or hide it.

Expand an accessory to edit its properties.

<div class="doc-ul" markdown="1">

- `Display Name`: The name, which is displayed when the UI is folded.
- `Attach to `: Select where to attach the accessory.
- `2D Foreground Mode`: Show the accessory always foreground. (Detail is in later)
- `Position`: Specify the local position. Also editable by `Free Layout`.
- `Rotation`: Specify the local rotation. Also editable by `Free Layout`.
- `Scale`: Specify the scale. Also editable by `Free Layout`.
- `FPS`: Available on numbered png, to decide how fast to play animation.

</div>

`2D Foreground Mode` is available for image file based accessory.

During this mode is enabled, the position of the accessory is calculated by the position if the mode is disabled.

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
