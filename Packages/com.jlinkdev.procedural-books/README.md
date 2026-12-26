# jlinkdev Procedural Books

Make a shelf prop, an open display book, or a readable volume from one design. Shape the binding, print individual page faces, tool the wrap, and scrub the result on the Book Workshop bench.

[Install](#installation) · [Quick start](#quick-start) · [Run the sample](#sample)

![Atlas Nocturna with a dark green cover and gold tooling on the Book Workshop turntable](Documentation~/workshop.jpg)

## Requirements

Unity 6000.0 or newer. The generator uses Unity meshes, textures and materials. The workshop uses UI Toolkit.

## Installation

In Package Manager, choose **Install package from Git URL** and paste the package URL.

```text
https://github.com/jlinkdev/unity-utilities.git?path=/Packages/com.jlinkdev.procedural-books
```

For a local copy, choose **Install package from disk** and select `Packages/com.jlinkdev.procedural-books/package.json`. The Unity Utilities checkout already embeds the package.

## Quick start

1. Choose **GameObject → JLink → Procedural Book**. Use **Starting book** to choose a construction. Pull the Scene view handles to change trim size and paper thickness.
2. Choose **Cover tooling → Filigree**, then edit the title and layers in **Recipe → Cover**. To design on the unfolded wrap, open the workshop.
3. For a shelf, choose **Form → Shelf book** in the Workshop or **Detailed shelf book (closed)** in the component. This keeps the covers, shaped spine, page block and fittings. **Static open spread** holds a book open on a table. **Interactive** adds opening and page turns.
4. Under **Pages**, choose **Readable** to flow a manuscript from a starting page or **Decorative** to generate the impression of print. Both work on open spreads and turning leaves. The Atlas Nocturna sample has illustrated plates on pages 2–3 and a readable observing journal starting on page 4.
5. Use **Save design** for an editable copy. **Bake static prefab** captures the visible pose and its artwork as project assets. Repeated shelf copies of that prefab share the mesh and materials. **Export OBJ** writes a material library and color textures alongside the mesh.

## Sample

Import **Book Workshop** from the package’s Samples tab. Open **Scenes/Book Workshop.unity** and press Play. In this checkout the editable scene lives under `Assets/PackageSamples/com.jlinkdev.procedural-books/Book Workshop`. The sample uses the shared studio controls and presentation assets. [Workshop guide](<Samples~/Book Workshop/README.md>)

Open **Atlas Nocturna** in **Motion**. Pages 2 and 3 show the northern sky and the phases of the moon. Turn one leaf to reach the observing journal.

![The open atlas pairs a circular star chart with eight drawings of the lunar phases](Documentation~/atlas-spread.jpg)

<details>
<summary>Open the atlas and turn a page · silent loop</summary>

![The cover swings open to two illustrated plates, then a leaf turns to reveal the journal text](Documentation~/page-turn.webp)

</details>

## Limitations

Readable print supports left-to-right prose. Use page or spread images for complex script shaping, sheet music or comic panels with exact lettering. **Check text fit** reports manuscript overflow. A long animated jump represents intervening leaves with up to five moving sheets. Export captures a single pose. Editable recipes refer to their source artwork assets.

## Documentation

[Design, page numbering, motion, and export](Documentation~/manual.md) · [Readable and decorative interiors](Documentation~/page-interiors.jpg) · [Four traditional bindings](Documentation~/cover-tooling.jpg) · [Closed and turning examples from all eight families](Documentation~/book-families.jpg)

## License

[MIT License](LICENSE.md) · [Bundled letterpress type license](Runtime/Covers/Letterpress-LICENSE.txt)
