# Procedural Eyes and Eye Workshop

Procedural Eyes builds detailed eyes and gives a character one controller for gaze and pupil response. The playable Eye Workshop demonstrates the same components on a floating pair of eyes. [View the running workshop](../Packages/com.jlinkdev.procedural-eyes/Documentation~/workshop.png)

## Procedural Eyes package

### Eye design and variation

- **Editable eye designs.** Start from a species preset, customize it, and save a reusable design. Set the globe size and proportions, visible iris diameter, and surface curvature. Use a single eye, a matched pair, or a larger arrangement with individually placed pivots.
- **Close-up iris and surface detail.** Adjust the iris palette, radial fibers, flecks, and dark outer rim. Control the sclera tint and vein density. A curved, glossy corneal surface catches light as the eye or camera moves, keeping reflections distinct from the underlying iris markings.
- **Pupil shapes and dilation.** Each applicable design defines its constricted and dilated outlines. A single dilation value moves between them, allowing a slit to widen or a W-shaped aperture to open toward a circle. Artists can set the usable range for each design.
- **Compound eyes.** Shape the dome, set facet size and color, and tune how highlights break across the facets. An optional pseudopupil is a dark area that shifts with the viewing angle. A compound design can track a target by turning its mount and can omit iris and dilation controls.
- **Species and individuals.** Lock the palette, pupil or facet controls when generating a new individual. Human eyes share a person's overall fiber density and tendency to form openings and folds. Each eye index generates a distinct arrangement of branching bundles, crypts and pigment that follows the tissue through dilation. [Eight hazel pairs](../Packages/com.jlinkdev.procedural-eyes/Documentation~/human-hazel-pairs.jpg)

| Starting preset | Distinguishing features |
| --- | --- |
| Human | Six editable iris palettes, a round pupil with a dark ruff, an irregular collarette, crypts, peripheral contraction furrows and editable central pigmentation. Inner markings move more than outer markings during dilation. |
| Cat | Large colored iris and vertical pupil that opens from a narrow slit. |
| Cuttlefish | Bronze-toned iris with an aperture that moves between a constricted W and a rounded opening. |
| Dragonfly | Faceted compound dome with adjustable facet scale and a view-dependent pseudopupil. |
| Alien | An editable luminous aperture with an unusual outline and artist-defined dilation. |

### Shared eye controller

- **One target for the whole group.** Assign the eye pivots once, then supply a target Transform or a world-space position. The controller aims from the center of the linked eyes and applies the same turn to their resting orientations. A parallel pair stays aligned even when the target is close. The same setup supports one eye or a many-eyed creature with uneven spacing.
- **Gaze motion.** Set tracking speed, smoothing, and horizontal and vertical travel limits. Returning to the resting direction gives the group a predictable pose when its target is cleared.
- **Pupil response.** Set a normalized dilation value directly or drive it with a response curve using target distance or a supplied brightness value. Adjust response speed for gradual transitions. Gaze and dilation can be driven separately, so a stationary target can brighten while the eyes hold their direction.
- **Scene and script use.** Assign the design and group in the Inspector, or change the target and dilation from gameplay code. Multiple characters can share a design while tracking different targets and keeping their own individual markings.

## Eye Workshop sample

| Feature | What the user can do |
| --- | --- |
| Opening view | Press Play to see two floating human eyes already following one roaming amber bead. Both irises are visible close up, with the bead above and to one side against an uninterrupted blue-gray background. |
| Workshop layout | Use the Frames and Pots layout with the shared package heading, amber controls, full-height left inspector, compact viewport tools, and illustrated preset shelf below the viewport. |
| Form tab | Change eye size and proportions. Preview a single eye, a pair with adjustable spacing, or a group with additional eyes. |
| Iris tab | Edit the selected design's iris, sclera, and aperture, or its facets and pseudopupil for compound eyes. Lock traits and use **New individual** to compare seeded variations. |
| Gaze tab | See how many eyes are linked to the controller. Set the shared target, toggle **Auto roam**, and adjust turn speed, travel limits, and pupil dilation. |
| Target interaction | Let the bead roam or drag it across the view to see the eyes turn together. Change its depth in distance-response mode, or hold it still and change its brightness to inspect the active preset's pupil response. |
| Preset comparisons | Select Human, Cat, Cuttlefish, Dragonfly, or Alien from the shelf. Keep the camera and target in place when switching so differences in shape, material, and response are easy to see. |
| Inspection | Orbit and zoom for iris and facet detail. Use **Fit** and **Front** to recover the framing, toggle target guides, and change the studio light to inspect corneal and facet highlights. |
| Save and reuse | Undo and redo edits, use **Keep a copy** to compare variations during the session, and **Save design** to reopen the result or assign it to eyes in another scene. |
