# SPECTRE

Simulated Projection Environment for Calibrated Tactical Range Exercises

[macOS preview for Apple silicon and Intel](mac/README.md) | [Download on GitHub](https://github.com/kuanrz/sofun-village/releases/tag/v0.12.0-mac.1)

## v0.12.0 · KUA-119

All eleven scenes have new morning, day and night backgrounds. The outdoor surface and heritage paving use photogrammetry. Indoor lighting reflects off textured concrete. Urban and garden scenes use instanced foliage. The waterfront uses different real Singapore skyline photographs for daylight and night. These are composites with illustrative architecture and lighting. The camera, placement, output sizing, weather and single-background cache are unchanged. Integrated graphics laptops and physical projector calibration require separate field checks.

The Windows package runs offline without Blender or the source materials. For artwork development, run `py -3.11 -B fetch_photos.py --download` to populate the additional Blender inputs in build/textures. Omit --download for an offline SHA-256 and extracted-map check. The script refuses to replace changed files. The existing render workspace still supplies the earlier Poly Haven maps, Belfast Open Field environment and tree artwork. See SOURCES.txt for attribution and redistribution terms. Pass `5376 waterfront:morning waterfront:day waterfront:night` to render_uhd.py through the Blender batch wrapper for an example. Outputs go to build/v12-*.jpg. Day assets use the -uhd suffix in the packaged sources.

## v0.11.0 · KUA-118

With Auto display, F5 opens a preview or applies edits. F11 takes a preview fullscreen or starts fullscreen directly, including on one display. The external grid check still applies. Auto fill crops the scenery around the vanishing point when the measured field of view extends outside the render. Select **Eye aligned** in Advanced > Scene to retain optical alignment with the background and accept borders. Neither mode changes calibrated figures or the grid.

All eleven scenes have new morning, day and night renders. Changes include bank contours, indoor services, shopfronts, paving, timber, foliage, water and architectural lighting. Cycles renders these offline. The app caches one scene variant. At 3840 × 2160 a 16:9 render can decode at 3840 pixels wide with 192 MiB available under the new estimate. Low memory and allocation failures can reduce detail. The fullscreen output follows the Windows display mode. Crops beyond the 5376 × 3024 source cannot recover extra detail.

Run build.ps1 -Test and verify_camera.py locally. Recheck scale, projected focus, Windows Extend routing and weather performance on the deployment hardware. The models are visual approximations.

## v0.10.0 · KUA-117

Open **Scenes**, select Morning, Day or Night and choose a tile. Each of the eleven modeled environments has three 5376 × 3024 renders. Changing time in the same environment keeps weather settings. Changing environments clears weather. Apply to the output with F5.

The lighting is baked in Blender Cycles. The three rigs vary sunlight, sky illumination, material reflections, practical fixtures and distance haze. Indoor modes use different electric lighting. The outdoor ground has additional texture variation. The camera and physical placement model are unchanged. These are artistic lighting conditions, with no solar ephemeris, measured lux or facility survey. Photo and custom background modes retain their existing treatment. Gallery thumbnails depict bundled scenes.

The app keeps one decoded scene background, keyed by period and scene, plus the existing output surfaces. The larger package trades storage for a fixed rendering workload on laptops. Recovery accepts the verified v0.9.0 release ZIP. The self-test checks all embedded dimensions, switches back to day after night in every environment, and exports comparison captures under build.

## v0.9.0 · KUA-116

Use Scenes to browse eleven new 5376 × 3024 Cycles renders. F1 opens setup help, diagnostics, automatic backup recovery (up to 12 versions per existing setup), optional private release checks and a separate-folder rollback to the verified v0.8.0 archive. The environment panel measures software weather cost at up to 4K. Automatic effects reduction can be disabled. Large fog layers are cached when memory allows.

Auto uses a fixed camera and places the row at the chosen depth. The screen dimensions, eye position and scene lens determine the crop. A fitted row or limited coverage is indicated in the controls. Manual cropping and replacement art can break alignment. This is a simulation with assumed figure dimensions and modeled environments. Check the physical projection at the intended viewing position.

Local validation runs build.ps1 -Test and then verify_camera.py in Blender. The latter compares 132 exported cases with Blender camera projections across 11 scenes, four distances and three eye positions. It checks the geometry independently of the physical projector. Preview and runtime timing on deployment hardware still need field verification.

## v0.8 local preview · KUA-115

Quick Start detects extended displays and offers a laptop rehearsal. Check alignment compares both measured sides with a 2% tolerance and asks for edges and seams. Starting a real check invalidates the old confirmation.

Presets > Preset library offers a selected preview, favourites, rename, duplication and portable .spectre files. SV9 adds volume, outdoor light variation and favourite status. Older profiles open with those options off. Transport includes a custom picture or the displayed reference crop. Local background replacements stay on the source PC.

Advanced > Scene > Sound, lighting and performance offers optional offline ambience and a repeatable CPU weather test. The first run caches advice without changing motion settings. Full motion can use Windows WPF composition on eligible outputs. Software rendering uses a two-size fog cache. No additional installer is required.

Run build.ps1 -Test for local checks including migration, picture transfer between isolated profiles, renderer motion and audio generation. See build/checks.txt, build/cost.txt and build/benchmark.txt. Physical projection, playback and low-end hardware still need field checks. No GitHub release was published for this checkpoint.

## Independent weather levels · KUA-114

Advanced > Scene shows both sliders for Rain + fog. Single effects retain the other setting privately. SV8 appends fog to SV7 and keeps rain in the former intensity field. Older setups apply the shared value to both. Eco pauses the timer when only fog remains. See build/mix.png and build/checks.txt for the local preview and restart tests. Physical output remains unverified.

## v0.7 local preview · KUA-113

Use the arrows under the preview to browse eleven scenes. The seven new settings use original geometry inspired by Singapore architecture and landscapes. The indoor hall takes visual cues from public MMRC photography. Its extended floor is fictional.

Auto uses a level camera. Height above the horizon, horizontal separation and apparent size follow the same inverse-distance projection. For a centred 4 × 2.25 m image viewed from 5 m, a 3840 × 2160 frame has a focal length of 4800 pixels. In the outdoor reference, a 1.145 m board 100 m away is 54.96 pixels tall. Its base lies 75.84 pixels below the horizon. The 100, 200 and 300 m beams are in the Blender model. Lane labels appear only at the corresponding distance when they fit.

Run render_uhd.py with 3840 reference100 to render the independent four-board comparison. For the eleven backgrounds use 5376 outdoor indoor urban atrium rainforest waterfront heritage garden courtyard civic coastal. Cache the Poly Haven Belfast Open Field environment as build/belfast_open_field.jpg. Material instructions follow below. Run build.ps1 -Test locally. Use Windows PowerShell in STA mode to run review-scenes.ps1 and save the 44 projected 4K frames and four desk views under build/preview7.

The source frame limits zoom. Other room proportions, manual framing, custom images and placements may differ from the reference perspective. A projector grid check verifies physical image scale separately.

## v0.6 local preview · KUA-110

Quick Start opens privately. Calibrate, verify the external grid, then start. Advanced retains the full editor. Import and export transfer only the three room measurements. Screen changes stop projection. Recheck after any physical move even when the display name and resolution stay the same.

Fullscreen checks the borderless window and drawing surface against the active Windows display mode. It does not switch modes. Check the per-screen dimensions and alternating one-pixel stripes on the grid for downstream scaling. Hidden-window tests cannot verify HDMI, projector optics or hardware scaling.

Indoor and urban layouts narrow with distance and align to the hall floor and street. To supply higher resolution imagery, see START HERE.txt. All four backgrounds were rendered in Blender at 5376 × 3024. Bay Atrium is an original indoor setting inspired by The Shoppes. JPEG decode resolution follows viewport, crop and available memory. The projector laptop needs no 3D engine.

Cache the five Poly Haven materials in SOURCES.txt as 2K JPEGs under build/textures using the naming convention below. Run render_uhd.py via the Blender batch wrapper with arguments 5376 indoor urban outdoor atrium. Copy each reviewed build/NAME-5376.jpg to assets/NAME-uhd.jpg before rebuilding the app.

## Local review · KUA-109

The original three range cards use generated scenes. Outdoor maps 25 and 100 m to the first beam, 200 m to the second and 300 m to the third. Midpoints of 150 and 250 m select the farther row. Automatic height and lane separation follow depth. Manual settings override either axis independently. The four Singapore location photographs are scenery only. Five retired views have no preset migration. The redraws follow the supplied reference and use editable estimated dimensions.

## v0.4.0 · KUA-108

The operator desk uses a dark theme. The outdoor scene uses a generated backdrop with one support per visible figure and lane numbers on the overhead timber. See the operator guide for framing controls. SV7 saves scene framing. Earlier profiles open in Auto. The extracted Windows package passed 203 checks without the private reference. Physical projector and laptop testing remains.

## v0.3.0 · KUA-107

Build with `./build.ps1 -Test`. Start with [the operator guide](START%20HERE.txt). The current build uses WinForms, offline scene images, separate calibrated overlays and the supplied figure sheet. Older milestone notes below describe previous versions.

The UI review covered startup, output routing, Scene, Figures, Layout, Screen, calibration, error states, saved setups and keyboard controls. A single private preview opens. F11 shows the automatic destination, F5 applies edits, and F8 keeps blank and restore within reach. The new Figures tab separates sizing and imports from weather. SV6 adds animation mode. Older profiles start in Eco. See build/figures.png, compact.png, line.png and review.png after self-test.

The one-line method uses half the first output width rounded down in pixels. Recheck the grid after zoom, keystone, resolution or display changes. The outdoor view follows the visible baffles, white numbering and earth banks around [13:27](https://www.youtube.com/watch?v=npfi0QVHBlw&t=807s). All four sets are approximations. See [sources and limitations](SOURCES.txt).

Weather timing in build/cost.txt compares 15 warmed 1080p DrawToBitmap frames per mode. It excludes setup, monitor presentation and frame pacing. Check the physical projector and integrated graphics on site.

To reproduce the legacy Blender renders in a separate checkout, place the Poly Haven 2K JPEG Diffuse and nor_gl maps for the four credited materials in build/textures as material-Diffuse.jpg and material-nor_gl.jpg. Run render_scenes.py in Blender via the local batch wrapper with arguments `3840 outdoor indoor urban` on an OptiX workstation. Runtime requires neither Blender nor a dedicated GPU.

## Laptop update · KUA-106

Run `./build.ps1 -Test` to build SPECTRE.exe. The original SOFUN Village data folder is retained for compatibility. F11 uses the leftmost extended monitor by default or the primary screen when alone. Screen selects a particular monitor or span. The local scene presets change the view, time and weather privately while preserving calibration, layout, figure and distance. UK Figures 11 and 12 are embedded. SAF equivalence and Figure 15 remain unverified.


Windows 3D range projection simulator · Projection prototype · [Linear](https://linear.app/kuanrz/project/sofun-village-da5d42c7cb52)

One continuous scene, independent of the number of displays. The operator edits a private preview on the laptop and presses **Show** to publish it to the wall. **Blank** immediately blacks out every connected output. The first release covers visual simulation only. No scoring, weapon interfaces or shot detection.

## Moving weather and saved setups · KUA-89

Select outdoor weather and adjust intensity from 0 to 100%. A shared clock drives the rain and drifting fog across the wall. Each active surface caches its fixed scene and figures. The timer skips hidden or minimized views, stops when idle and slows down for four or fewer logical processors, larger canvases and expensive frames. The operator previews changes before pressing Show.

Save as… creates a named local preset. Presets recalls it privately. SV5 adds intensity and the preset name. SV1–SV4 still load. The app saves valid edits separately after 700 ms or on close and restores them on startup in laptop preview. Imported pictures remain local. See [operator instructions](START%20HERE.txt) for transfers.

Hidden checks cover motion, cache reuse, figure bounds, throttling, private preset recall and restart recovery. See build/motion.png and build/checks.txt. Physical projector seams and performance on lower-end hardware still need field verification.

## Fixed photography, weather and figure measurements · KUA-88

The four shortcuts now open photographs. All views have a fixed camera. The View menu retains earlier scenes and adds Bishan Park by night. See [credits and licence links](SOURCES.txt) and [instructions](START%20HERE.txt). The UK chart supplies working defaults only. Saved SV1 to SV3 rooms retain their measured dimensions. SV4 adds weather and a local picture identifier. Imported images stay on the PC.

Windows Imaging Component selects a JPEG decode width from the combined render area and free physical memory. The five new photographs use 1024, 2048, 4096 or original width. Native calibration and figure geometry remain independent of this choice. The fixed frames have no surveyed depth or automatic alignment to buildings. Urban windows remains available for adjustable openings. The indoor photo has targets in the original scene.

147 hidden checks cover the desk, profiles, artwork and alpha, weather, adaptive decode tiers, simulated tiles and 4K/8K drawing. On this PC the 7680 × 4320 test decoded the full 8160-pixel Tyneham source. See build/photo-output.txt, build/desk.png and build/weather.png. Next check projected scale, brightness, memory and seam alignment on the intended laptop and displays.

## Operator desk and calibration · KUA-87

Start with **Calibrate**. Enter dimensions, viewing distance and spacing, then review before applying. Use Scene, Layout and Screen for individual changes. SV3 stores room units and lighting. SV1 and SV2 load in metric and day mode. See [START HERE](START%20HERE.txt).

The indoor range, tropical outdoor range and urban street are generated, fictional fixed views. Public references include [PIONEER](https://defencepioneer.sg/pioneer-articles/27feb26_news1) and [TODAY](https://www.todayonline.com/singapore/new-saf-indoor-firing-range-goes-live). Urban windows now have fixed positions independent of the overlay. Morning and night apply colour gradients to the scenery. These views do not model depth, real illumination or visibility. The figure reference limitations below still apply.

Review covered the desk at 940 × 650 and 814 × 608, the guide, the output and individual tabs. Controls for infrequent adjustments moved into their own tabs. Compact panels scroll independently so Blank remains accessible. Position rings make small figures legible during review. Run `./build.ps1 -Test` to regenerate the offscreen images in build. 125 checks cover geometry, all three lighting presets across the three new scenes, conversions, profile migration and private edits. Physical scale, display seams and mixed DPI still need a hardware check.

### Large screens

For a measured 1:1 pixel path, use **Local photo** with a matching opaque image in `local-packs/scene.png` or `local-packs/scene.jpg`. PNG takes priority. Restart to reload. Use the combined output dimensions for a span. Mismatched aspect ratios crop from the centre. The four range images are 5376 × 3024. Auto adjusts the crop for distance and row extent, then aligns the floor to the highest base. Wide and Close override the crop factor. Numbers are hidden when too small or outside the visible beam. Extreme heights or aspect ratios may crop the beam. Other photo modes keep fixed framing. These views use bicubic scaling. Bukit Panjang is 4080 × 3060. The phone reference crop contains only 89 × 230 source pixels. None gains new detail from a larger display.

Hidden tests render 3840 × 2160 and 7680 × 4320 and verify the calibrated square width to within one pixel. A synthetic 7680 × 4320 PNG preserves single-pixel stripes at the centre of one large output and across two 3840 × 4320 virtual tiles. See build/detail7680.png for the outdoor crop. This does not verify physical output resolution or projector optics.

## Figure layout · KUA-86

The projection desk now supports even lanes, physical centre intervals and clear shoulder gaps. See [START HERE](START%20HERE.txt) for units, per-person input and vertical anchors. The layout uses the entire calibrated wall before splitting across displays. All figures share the selected artwork and range. SV2 room files retain layout settings and SV1 files load as one figure. Offscreen checks cover spacing, asymmetric widths, floor and top positions, changes of range, invalid draft isolation, rendering and room migration. Next verify the physical distance between projected centres on the intended wall.

## Run the projection prototype · KUA-85

See [START HERE](START%20HERE.txt). Run `./build.ps1 -Test` from Windows PowerShell to compile the x64 GUI and run hidden checks. The single EXE embeds all landscapes. This milestone uses the Windows .NET Framework 4.8 toolchain already on the host. No Godot SDK, external runtime download, network service or installation was needed. The optional local screenshot stays out of Git.

**Verified on the development PC** — 46 hidden checks passed both with and without the optional reference. Coverage includes diagonal conversion, rendered sizes, custom range, invalid inputs, private changes, blank/restore, saved-room backup, hidden fullscreen transitions, disconnect reset and simulated adjacent panorama regions. Inspected offscreen panel, grid and reference renders. The real desktop was left untouched. Visible interaction, optical scale, hardware hotplug, projector sync, mixed DPI and edge blending remain unverified. No automatic clone detection. Choose Extend before connecting. Spanning supports equal-size, equal-resolution horizontal tiles with no overlap. Next check the actual hardware against the ruler and seam pattern.

**Scene sources** — [Park in Bukit Panjang](https://commons.wikimedia.org/wiki/File:Park_in_Bukit_Panjang,_Singapore.jpg) by Teojincheng, CC0, is a fixed photograph. [Lythwood Field](https://polyhaven.com/a/lythwood_field), [Rainforest Trail](https://polyhaven.com/a/rainforest_trail) and [Overcast Industrial Courtyard](https://polyhaven.com/a/overcast_industrial_courtyard) are [CC0 Poly Haven assets](https://polyhaven.com/license), embedded as 8192 × 4096 JPEGs. The latter three use fixed-eye spherical rendering. They are illustrative environments with no claim of Singapore provenance or depth accuracy.

**Measurements** — [UK Ministry of Defence, JSP 403, chapter 29, page 13](https://assets.publishing.service.gov.uk/media/5a7ac5c1ed915d670dd7e781/JSP403_Vol2_Chap29_DLRSC.pdf#page=13) shows 455 × 1145 mm for Figure 11 and 455 × 560 mm for Figure 12. The earlier secondary source gave 570 mm for Figure 12. Existing profiles keep that value until reset. Singapore equivalence remains unverified.

## Original design and remaining scope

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

### Release checks for KUA-107

On 23 December 2026 the source build and isolated portable ZIP each passed 198 hidden checks. Clean extraction found no private phone reference. The 1080p mixed weather test measured 148.81 ms per frame in Full and 7.59 ms in Eco on the development PC. ZIP SHA-256 is `ADB96F49EDDF3919AE9A7D86B3582C4E2343155A8F2315F388541F160EA00B1C`. Verify physical scale and performance with the intended projector and deployment laptop. The UK comparison sizes do not establish SAF specifications. Figure 15 remains unverified.
