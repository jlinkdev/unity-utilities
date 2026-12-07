# Designing and controlling eyes

## Choose a starting structure

Human, Cat, Cuttlefish and Alien use the iris-and-pupil model. They share controls for pigmentation, markings and pupil shape. Dragonfly uses the compound-eye model, with a dome of facets and a view-dependent pseudopupil.

| Preset | What to inspect |
| --- | --- |
| Human | Follow a small opening in the tissue beside the pupil as it dilates. Compare its motion with a fold near the outer edge. Orbit to see the corneal reflection move over both. |
| Cat | Close the pupil to form a narrow vertical slit, then increase dilation to open it. |
| Cuttlefish | At low dilation the bronze iris frames a W-shaped opening. Open the pupil to see the outline round out. |
| Dragonfly | Orbit the faceted dome and watch the dark pseudopupil move across it. Adjust facet scale or switch the pseudopupil off. |
| Alien | Adjust the star aperture and emission to change the luminous edge of the pupil. |

An Eye Design stores the anatomy, colors, markings, pupil range and individual seed. **Size** sets the globe diameter in local units. Width, height and depth are multipliers. **Iris Diameter** is a fraction of the globe diameter. The mesh faces local +Z and turns about its center. Parent it to a moving bone to carry its rest frame with the character.

For an iris eye, choose a constricted outline and a dilated outline independently. Both can use a circle, vertical slit, W or four-point star. The minimum and maximum pupil sizes set the two endpoints. A compound eye exposes facet size, color, highlight strength and the pseudopupil toggle.

Cat, Cuttlefish and Alien share a tissue texture that supplies fibers, folds and pigment variation. Human generates tissue from the design seed and eye index. A pair can share its palette, shape and pupil response while carrying a distinct arrangement of openings and fibers in each eye.

## Shape a human iris

In Eye Workshop, select **Human → Iris → Palette** to choose Slate Blue, Gray-Green, Deep Brown, Amber, Hazel or Chestnut. New Human designs start with Hazel. Choosing a palette sets the iris and accent colors together. Use the two color fields to mix your own.

![Six human iris colors under the same workshop light](human-eye-colors.jpg)

Each eye in the gallery uses a different individual seed. The camera, light and pupil dilation (48%) are the same across all six. In the Workshop, switching palettes keeps the current individual's tissue pattern so you can compare color on the same eye.

The iris color sets the main tissue color. The accent supplies localized pigment, with **Central pigmentation** controlling how strongly it extends around the pupil. Exposed fibers scatter light, while areas with denser pigment show warmer shadows and less visible fiber contrast. The six palettes were judged against photographs taken with fixed lighting and white balance. They are editable artistic interpretations. [Franssen and colleagues, photographic iris reference set, figure 3](https://pmc.ncbi.nlm.nih.gov/articles/PMC3972695/#fig3)

From a script, call `settings.ApplyHumanColorway(HumanIrisColorway.Hazel)` on a human design and call `Refresh()` on eyes that already use it. The seed and tissue settings stay available for separate edits.

![The same procedurally generated human iris at three pupil sizes](human-iris.jpg)

The dark pupillary ruff borders the aperture. Farther out, an irregular ridge called the collarette separates the compact inner tissue from the looser outer stroma. Crypts are openings between bundles of tissue. Contraction furrows follow broken arcs near the outer edge. Different individuals express these features to different degrees. [Edwards and colleagues, iris photographs and feature descriptions](https://pmc.ncbi.nlm.nih.gov/articles/PMC4736923/figure/RSOS150424F1/)

| Human iris control | What it changes |
| --- | --- |
| Crypt relief | The shading of localized openings in the stroma. Each individual's seed determines their positions. |
| Contraction furrows | The visibility of peripheral folds as the pupil opens. |
| Collarette prominence | The relief at the boundary between the inner and outer zones. |
| Central pigmentation | The contribution of the accent color to the tissue around the pupil. Use similar iris and accent colors for a quieter transition. |

The **Person seed** controls the features you can recognize across a pair. It sets how strongly fibers form radial spokes, the size and frequency of openings, the shape of the collarette, and whether pigment spreads evenly or gathers in sectors. The **Eye Index** places the individual landmarks. Give the same design to both eyes, using index 0 on one and 1 on the other. Changing the palette recolors the existing pattern.

For example, real irises can show few visible crypts, small openings concentrated near the collarette, or large openings in several regions. Peripheral folds also vary in how far they extend around the iris. Figures 5 and 7 show photographic examples used to guide the range in the generator. During dilation the generated markings closest to the pupil travel farther than those near the rim. [Edwards and colleagues, iris surface photographs](https://pmc.ncbi.nlm.nih.gov/articles/PMC4736923/) · [Strauch and Naber, iris deformation during pupil responses](https://pmc.ncbi.nlm.nih.gov/articles/PMC8842542/)

![Sixteen hazel irises arranged as eight left and right pairs](human-hazel-pairs.jpg)

All 16 eyes here use the Hazel palette, the default anatomical sliders and 48% pupil dilation. Each adjacent left and right eye shares a person seed. To see the difference at Workshop scale, enter **8099** and look for broad openings around the pupil. Then enter **28573** and follow the narrow fibers radiating toward the outer folds. The lighting, exposure and camera are the same throughout the gallery.

The GPU bakes a linear RGBA tissue map once for each active seed and eye index. At 2048 × 512 with mipmaps it occupies approximately 5.3 MiB. Renderers displaying the same eye share the map. The package releases it when the last renderer stops using that eye. If a render target is unavailable, the surface shader can evaluate the same pattern directly. Human designs saved with the earlier four-pattern generator retain their settings and receive new landmarks when opened with this version.

New Human designs start with a visible iris half the width of the globe. This proportion approximates two adult measurements, a mean horizontal white-to-white span of 11.8 mm and an approximate transverse globe diameter of 24.2 mm. A design's size is still specified in local Unity units. The pupil range and brightness curve remain artist-controlled. [Horizontal corneal measurements](https://pmc.ncbi.nlm.nih.gov/articles/PMC4877715/) · [Globe measurements](https://pmc.ncbi.nlm.nih.gov/articles/PMC4238270/)

The human shader traces the view through the two boundaries of a thin corneal shell to a recessed iris. Surface reflections and iris markings therefore shift relative to one another as the camera moves. At the crypts, a second sample of the deeper tissue shifts slightly behind the opening when viewed obliquely. Pigmentation uses editable RGB colors, and deformation uses an analytic approximation. Measured geometry across dilation states would be needed to reproduce a particular eye. [Bérard and colleagues, multi-view capture of human eyes](https://studios.disneyresearch.com/2014/11/19/high-quality-capture-of-eyes/)

## Reproduce an individual

Start from the same settings and pass the same integer seed to `NewIndividual` to reproduce a variation. Palette, pupil and facet locks preserve those features while the seed changes fine markings. Use the same design for the pair with stable, different eye indices. The controller can change direction and dilation every frame without regenerating either eye's markings.

```csharp
using JLink.Eyes;
using UnityEngine;

public class LookAtVisitor : MonoBehaviour
{
    [SerializeField] ProceduralEye leftEye;
    [SerializeField] ProceduralEye rightEye;
    [SerializeField] EyeController group;
    [SerializeField] Transform visitor;

    void Start()
    {
        var animal = EyeSettings.Preset(EyeSpecies.Cat);
        animal.NewIndividual(2718);
        leftEye.Apply(animal, 0);
        rightEye.Apply(animal, 1);
        group.SetEyes(leftEye, rightEye);
        group.SetTarget(visitor);
    }
}
```

For an existing design asset, use `eye.AssignDesign(design, eyeIndex)`. Clone settings before making edits that should belong to a single individual. After directly changing settings from a script, call `eye.Refresh()` on each affected eye.

## Aim and pupil response

- Supply a moving Transform with `SetTarget(transform)` or a fixed world position with `SetTarget(position)`. The controller aims from the center of the linked eyes and turns them together. Parallel mounts stay parallel. Outward-facing mounts keep the angle you set between them. `ClearTarget()` lets the group settle toward its rest pose.
- Set horizontal and vertical travel in degrees relative to the group's resting direction. Tracking speed limits angular speed in degrees per second. Smoothing sets a time constant in seconds.
- In **Manual** mode, `manualDilation` ranges from 0 (constricted) to 1 (open). The eye design maps that range to its own pupil outlines.
- In **Distance** mode, edit `distanceResponse` to map the target's distance from the group's center, in world units, to dilation. In **Brightness** mode, supply `brightness` in the range 0–1 and edit `brightnessResponse`. The default brightness curve closes the pupil as brightness rises.
- `pupilResponseSpeed` controls how quickly the normalized response changes. Read `Dilation` on the controller for the current shared value. Each design interprets that input according to its structure.

## Verification

The package was tested on Windows with Unity 6000.0.58f1 and URP 17.0.4, and with Unity 6000.3.21f1 and URP 17.3.0. Checks covered seeded markings, shared mesh and material use, group targeting on a moving parent, gaze limits, rest-pose recovery and pupil response. The Direct3D 11 shader was compiled with additional lights and main-light shadows.

The baseline project imported Eye Workshop through Package Manager and built a 64-bit Windows player. At 1600 × 900 and 960 × 600, player checks exercised all five presets, a four-eye group, undo and redo, individual variations, recalling a copy, saving and reopening a design, and independent target-distance and brightness controls. The opening pair stayed within 0.1° of parallel throughout a 90-frame roaming capture and when the bead was moved to its minimum depth. Pointer checks placed the bead and orbited the eyes, then restored the front view.

An independent Unity 6000.3.21f1 project opened the sample without the optional Sample Framework. All five thumbnail buttons switched the live pair, and a saved Eye Design retained its seed and color after an asset reimport.

Windows player checks covered all three inspector tabs at six window sizes from 1600 × 900 to 390 × 844, both with and without the Sample Framework. The checks exercised dropdown selection by pointer and keyboard, switching between named and custom colors, entering a full signed person seed, scrolling to the last inspector control, and expanding the portrait preview with Focus.

Fixed-camera captures checked the human iris at seven dilation settings and at a 33° viewing angle. Each of the four anatomical controls changed the rendered image both at Workshop scale and in close-up. Restoring the original seed reproduced its macro image pixel for pixel. Legacy asset and JSON checks covered saved proportions and defaults for the four new controls.

The human palette revision was checked in a Windows player built from an imported copy of Eye Workshop. All six palette selections applied to both eyes. Editing both hex fields, saving the design and reopening it restored the exact custom colors. The six color comparison renders used each original individual's seed, anatomy and pupil size under the original camera and lighting.

For the eight-pair Hazel grid, each of the 16 eyes was recreated from a saved design and rendered pixel-for-pixel identically on the verification GPU. Rotating the images through 360° and comparing the iris texture distinguished all 120 possible pairs of images. Checks on the generated tissue maps confirmed that eyes belonging to the same person shared overall structural traits while their individual landmarks differed. Cached and directly evaluated eyes aligned at the same rotation.
