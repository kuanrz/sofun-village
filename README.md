# SOFUN Village

Windows 3D range projection simulator · Planning checkpoint · [Linear](https://linear.app/kuanrz/project/sofun-village-da5d42c7cb52)

One continuous scene, independent of the number of displays. The operator edits a private preview on the laptop and presses **Show** to publish it to the wall. **Blank** immediately blacks out every connected output. The first release covers visual simulation only. No scoring, weapon interfaces or shot detection.

## Operator workflow

1. **Displays** — Identify screens with numbered cards. Reserve the laptop for controls. Select one or more outputs and arrange their physical order. With no external display, use a separate resizable output window on the same desktop, marked as preview in the controls.
2. **Calibrate** — Measure the lit image on the wall, excluding borders. Enter width, height, viewing distance perpendicular to the wall and the eye position relative to the image centre. Default to centred viewing. Check grid, seam and ruler before saving a room profile.
3. **Scene** — Start with open range, jungle or urban. Duplicate any scene, place and rotate props, adjust terrain appearance, lighting, sky and fog, then save under a new name. Undo edits and restore originals. Offer a simple top-down layout and a 3D preview. Custom scenes are reusable local data, with no scripts required.
4. **Figures** — Choose a verified figure independently of scene. Select 100, 200, 300 m or a positive custom distance. Position it in the preview. Warn about occlusion, clipping or insufficient pixels. Show predicted wall size and pixel size to the operator. Swapping environments must preserve the selected distance and scale.
5. **Present** — Apply a complete snapshot to all views together. Keep the current scene visible during edits. Offer previous/next approved figure, hide figure, blank and restore. On display changes suspend presentation, blank reachable outputs and require re-identification. Never automatically move a fullscreen output onto the controls.

## One wall, several ways to connect it

| Installation | Output strategy |
| --- | --- |
| Laptop only | Two windows on one screen for authoring. No physical scale claim. |
| One TV, projector or large screen | One fullscreen output at the measured aspect ratio. |
| One HDMI cable to a video wall processor or projectors with tiling | Send one wide frame. Hardware selects each region. Verify supported input resolution, cropping and overlap. |
| Multiple independent Windows displays | Use one borderless window per region, each viewing its portion of the same camera projection. |
| Ordinary splitter alone | Both devices repeat the same feed. Only use for identical views unless the projectors themselves support region selection. |

Use [Windows Extend](https://support.microsoft.com/en-us/windows/hardware/display-graphics/how-to-use-multiple-monitors-in-windows) for private controls. Reject duplicate-desktop presentation. Compare a [splitter](https://www.startech.com/en-us/products/st122hd4ku) with a [wall processor](https://www.datapath.co.uk/datapath-fx4-display-wall-controller/). Confirm the actual laptop, hub and projector models before promising a panorama through one HDMI cable. Test a left/right labelled image spanning the seam before building detailed scenes.

For a flat wall, register each output as a rectangle in physical wall coordinates. Count overlapping areas once. Align hardware geometry first. Apply [edge blending](https://epson.com/projector-guide-how-to-buy-a-projector-installation-projector-advanced-features) in one place only. If needed, add complementary blend masks for independent feeds. Curved walls and arbitrary warped surfaces need separate calibration work.

## True apparent size

Use metres internally. For a front-facing reference of width W and height H at simulated depth R, viewed from distance D to a flat wall, the wall image measures **W × D/R** by **H × D/R**. Measure the same artwork bounds as the reference, excluding page margins. Convert each axis using active framebuffer pixels divided by measured active metres for that region. Windows UI scaling must never enter the calculation.

Render the 3D scene with an off-axis perspective derived from the viewer and wall edges. Each tile uses the same eye position and its own edges. Place the figure at depth R in world units. Use the formula as a check, never apply scaling twice. Lock the presentation camera. Preview zoom affects controls only. Perspective is exact for one designated eye position.

**Test fixture** — A 1 m square at 100 m viewed from 5 m should measure 50 mm on the wall. At 200 m and 300 m it should measure 25 mm and 16.67 mm. On a 4 m wide 3840 px canvas those widths are 48, 24 and 16 px. A custom 125 m gives 40 mm. This square is a calibration aid, never a figure. Reject zero, infinite or negative values. Report rounding and avoid silently enlarging small figures.

## Reference register

| Figure | Evidence | Decision |
| --- | --- | --- |
| 11 | User supplied a screenshot with several full-length variants, including a [commercial print](https://www.snappytargets.co.uk/product-category/a3-size-targets). | Accepted visual direction. Obtain clean approved artwork and actual dimensions. Paper size cannot establish the original size. |
| 12 and 15 | A [Singapore participant account](https://shaunchng.com/blog/army/marksman/) names all three. A [second discussion](https://sgforums.com/forums/1390/topics/171403/) mentions 12 and 15. | Historical leads only. Exact designs, sizes and current applicability remain unverified. |

[MINDEF describes programmable environments at the MMRC](https://www.mindef.gov.sg/news-and-events/latest-releases/2013oct04-news-releases-02473/). This supports the scene concept. It does not authenticate any figure artwork. No invented silhouettes, extrapolated numbering or substitutions from overseas catalogues.

Keep reference packs local by default. Record identifier, revision, source, approved use, visible bounds, physical dimensions and file hash. Require matching artwork and dimension evidence for calibrated presentation. Separate permission for local use from permission to distribute. Keep private material out of GitHub and Linear.

## Proposed implementation and gates

Use Godot 4 for a portable offline Windows build, pending a native [multi-window](https://docs.godotengine.org/en/stable/classes/class_window.html) prototype on the host laptop. Keep room profiles, figure metadata and scene layouts separate. Use versioned local files with recoverable saves. Load validated data and assets only.

1. **Display proof** — Test laptop-only, one screen, tiled wide input and independent outputs. Confirm private controls, correct ordering, blank/restore and disconnect recovery at mixed DPI. Record actual refresh rate and resolution. Hardware acceptance remains open until tested on site.
2. **Calibration proof** — Run the square fixture at all four distances. Check horizontal and vertical rulers at centre, edges and seam. Proposed tolerance is one pixel in software and 2% on a measured 1 m wall ruler. Recheck after zoom, resolution, mapping or projector movement changes.
3. **3D proof** — Build a simple open scene first. Move a grid object through the seam without a jump, duplicate or gap. Test approved Figure 11 when available. Verify scale across scene swaps and reject incomplete packs.
4. **Scene authoring** — Deliver jungle and urban presets, duplicate, edit, undo, save and reload. Confirm private edits never leak before Show. Load a saved scene on a different screen layout without changing its world geometry.
5. **Windows acceptance** — Run offline on the actual laptop. Measure performance with the widest intended output, test reconnect and corrupted profiles, and record physical measurements before release.

Next checkpoint is the display and calibration proof. No application code or validated hardware results are included in this planning commit.
