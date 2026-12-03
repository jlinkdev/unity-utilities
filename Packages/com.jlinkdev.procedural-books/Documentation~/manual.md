# Procedural Books

## Construction

A Book Design asset stores a Book Recipe. A Procedural Book component generates an instance and owns the temporary meshes, textures, materials and collider. Use a baked prefab for many identical shelf copies so they share a mesh and materials. Width, height, overhang and thickness are in metres in the recipe. Workshop dimensions are displayed in millimetres. The block can use a fixed total thickness or calculate it from leaf count and leaf thickness.

For a closed shelf volume, choose a family and its trim, edge treatment, tooling and fittings, then select **Form → Shelf book**. This sets the output to **Detailed closed** and the placement to **Shelf**. The model keeps the cover overhang, shaped spine, edge finish, and the family’s visible hardware, and skips printing the interior. **Shelf** previews nine copies sharing the same baked geometry. In the Editor, **Save prefab** saves the closed design for use in a scene. The six-sided **Distance proxy** remains available for very distant shelves.

![Eight detailed closed shelf volumes with different spines, fore-edges and binding hardware](shelf-books.jpg)

The Reveries Notebook preset uses 180 × 255 mm paper, an 18 mm block, 3 mm boards, and 4 mm of overhang. Music Rest placement uses local +Z towards the reader and puts the bottom of the paper at local Y = 0. Tabletop lays the binding on a surface. Shelf uses the cover bottom as the placement reference. Right-bound and top-bound books orient their content and motion around the selected hinge.

## Printing pages

Number faces in reading order, starting with 0 for the inside front cover, 1 for the first recto, and 2 for the reverse of that leaf. The last inside cover is 2 × leaf count + 1. The spread at leaf index 5 displays faces 10 and 11. A forward turn puts 11 and 12 on the moving leaf and reveals 13 underneath.

Choose a default layout, ink, font, page number and margin. Ranges override the default layout and can supply a background. A numbered page overrides its layout and has space for an image, heading, body, and positioned text or image blocks. Rectangles have normalized bottom-left origins. If ranges or numbered overrides overlap, the last matching entry wins. Individual pages can suppress the printed number, including a title page. A spread image occupies a pair of facing pages. Assign its even first page and use the actual trim proportions for seamless artwork. Inside covers can be printed with ordinary page overrides.

**Readable.** Paste the manuscript in **Pages → Readable**, set its start page, and choose a physical type size, line spacing and one or two columns. Words wrap at the chosen size. Blank lines separate paragraphs. The manuscript flows through the columns and across numbered faces, skipping inside covers, individual page overrides and illustrated spreads. Use **Preview text** to inspect the first available spread and **Check text fit** after changing trim size or leaf count. At runtime, assign `recipe.content.readingText` and call `RefreshPageContent()` on the book. `BookPagePrinter.CountUnplacedCharacters(recipe)` returns the number of trailing UTF-16 units that exceed the available faces. An individual page body or positioned text block stays within its own rectangle. The bundled Forum serif works without a font assignment. Set **Font** in the component for a custom Unity font.

**Decorative.** Choose this mode for a volume seen across a room. It fills available pages with repeatable rows of letter shapes arranged in words and paragraphs. Ink density, type size, spacing and column count control how heavily the spread prints. The pattern seed varies the design, and each numbered face has its own pattern. Page overrides can still carry readable text, illustrations or a clue, and **Omit decorative print** keeps a chosen face clear. Keep both the authored manuscript and the decorative settings in the same design and switch them in the Workshop. The mode is an authoring choice independent of camera distance.

Both modes print onto the page surface, including the two sides of a turning leaf. Readable body text increases the texture height as needed up to 2048 pixels. Procedural decorative pages with plain paper use at most 384 pixels in height and mipmaps for distant views. Cover and spine lettering are independent of the interior setting.

[Compare both print modes](page-interiors.jpg) · [Inspect a readable page](reading-close.jpg) · [See the text on a turning leaf](printed-page-turn.jpg)

`InsertLeaf(index)` and `MoveLeaf(from,to)` on the recipe keep authored faces and their artwork together. Indices are zero-based. Call `Rebuild()` after changing construction or content structure. For a content-only edit on a live instance use `RefreshPageContent()`. To supply a temporary image use `SetPageImage(face,texture)` and pass null to restore the authored page. The caller owns this input texture. The book lazily prints visible pages and maintains a bounded cache.

## Covers and spines

Start with Gilt Scroll, Blind Panel, Filigree or Ornamental Cloth to examine linked rules, corner tooling, plaque layers and spine ornamentation. Add or edit the layers independently. Choose Front, Back, Spine or a combination of targets. Layer order determines overprinting. Distances in layer fields are millimetres and anchors are relative to the target face.

A wrap image runs back–spine–front across the open outer cover. Front, back and spine images can override those regions. A stamp accepts custom artwork. Cloth, leather and paper grain, foil, ink and relief affect the generated artwork and material response. View shallow impressions under a grazing light. Increase texture height for hero objects with very fine rules. A design asset retains the layer settings and references to source textures and fonts.

After assigning a wrap, adjust its left, bottom, width and height crop in the tooling panel. The spine shares the cropped coordinate system with both boards, so a line crossing the folds stays continuous. Choose **Use entire wrap** to reset the crop. [Traditional cover studies](cover-tooling.jpg)

## Runtime motion

Create a book through the GameObject menu or call `Apply(BookRecipe.Preset(BookFamily.ReveriesNotebook))` on a Procedural Book. Subscribe to `Completed` or the inspector events. Actions return whether the request was accepted. An open, idle interactive book accepts page turns. A completed action installs its final pose before notifying listeners.

```csharp
using JLink.Books;
using UnityEngine;

public sealed class ScoreBookmark : MonoBehaviour
{
    public ProceduralBook score;

    public void ShowOverture()
    {
        score.TurnToBookmark("Overture");
    }
}
```

Set a page's bookmark string to name a destination. Use `TurnToPage(24)` for a numbered destination or `TurnTo(.75f, 5)` to thumb to a normalized reading position. `Open()`, `Close()`, `TurnForward()`, and `TurnBackward()` match the original notebook actions. For a manually driven clock, set `AutomaticPlayback = false` and supply elapsed seconds through `Tick`. Use `PreviewPose` to cancel motion and `RestorePose` to return to the starting pose. The Reveries notebook's own room interaction, song storage and placement belong in the consuming project.

## Delivering a finished book

Save a Book Design for an editable recipe and stable project asset references. Bake a static prefab for a display copy. The prefab refers to a combined mesh, print materials, and textures saved as project assets, and can include a box collider. A Unity mesh bake retains per-surface print UVs and a second unwrapped UV set. The OBJ captures visible generated surfaces in book-local space, with named material groups, right-handed coordinates and diffuse artwork sidecars. Keep the MTL and PNG files with the OBJ.

For texture painting, choose **Export paintable OBJ** in the component inspector. The exporter unwraps the visible pose, transfers its printed colors into a 2048 × 2048 atlas with padded islands, and writes one material group. Use the regular prefab bake to preserve the separate foil and tooling normal maps in Unity. [Printed page turning in the workshop](page-turn.jpg)

## Verification

The package was exercised in isolated Unity 6000.0.58f1 projects on Windows. Edit Mode checks cover binding geometry, material slots, word wrapping, manuscript continuation past illustrations, seeded print patterns, and page identity during turns. The imported Workshop passed six Play Mode cases, including the detailed shelf workflow, both print modes, pointer-driven placement, and undo. Native Windows players rendered the Workshop with the Built-in Render Pipeline and URP 17.0.4.

The notebook compatibility check compared 23,868 cover, page-stack and turning-sheet vertex samples with the original Reveries implementation. The maximum positional difference was 0.0191 mm. The comparison uses the source notebook settings and book-local coordinates. The consuming project's piano placement, hover target, and menu integration are separate migration checks.
