Language: **English** | [Deutsch](CHANGELOG.de.md)

# Changelog

## 1.13.0 (2026-12-24)

Tile a whole craft in a few clicks, shields at a fifth of the weight, working lift and drag with FAR, and covers for capsules. Older crafts and saves still load and are converted automatically.

- **Auto-tile and the new tile window:**
  - **Auto-tile** finds the exposed underside of hull and wings and adds all shields in one step. Untick parts you want to keep bare; Ctrl+Z removes all new shields at once.
  - **Automatic**, **Hangar floor** and **Reverse** choose the protected side. Symmetric parts get matching shields, upright rockets are tiled along one side, and fins below the belly get tiles on both sides.
  - **Edit shields** changes one shield, its **Symmetry** group, the **Same type**, **All shields** or any selection you tick. Sliders snap to the visual box steps by default (e.g. 25 mm tile size, 5 % coverage height, 10° wrap angle, 15° pattern angle); hold **Shift** for fine steps. This replaces the old buttons that copied settings to the whole craft.
  - **Presets** can be saved, shared through the clipboard and set as the default for new shields.
  - The right-click menu is shorter: pattern, tile type, tile size, thickness, carbon edge, wrap angle and covered height. **Open heat tile window** leads to the rest.
- **Weight and ablator:**
  - Shields weigh about a fifth: 10 m² at 25 mm is 53.5 kg instead of 270 kg. The protection per m² is unchanged.
  - **Ablator capacity** (5 to 100 %) trades heat reserve for mass, per shield or for the whole craft. The default is 100 %.
  - For modders: `unitsPerCubicMeter` is now 150 (was 1000), and the new `ablatorEfficiency` (6.666667) makes up for it. Check patches that set only `unitsPerCubicMeter`.
- **Aerodynamics:**
  - Fixed crafts with shields having no lift and no drag in FAR (issue #2).
  - With FAR installed, cargo bay doors are recognised as doors, so their tiles move with them.
  - In stock aerodynamics the shield part adds no drag or body lift of its own, and its tiles no longer enlarge the procedural drag cubes of covered parts.
  - **Log lift and control surfaces** in the flight menu writes the state of all lifting surfaces to KSP.log.
- **Visual-only version (automatic for RSS / RO / RP-1, optional for everyone else):**
  - With **Realism Overhaul (RO), RP-1 or Real Solar System (RSS)** installed (including via CKAN), `Patches/VisualOnly_RO.cfg` automatically switches the shields to visual-only mode (no ablator, no cost, no thermal protection — same 3D tiles, glow and weathering; `RSSROConfig = True` / `RP0conf = true`).
  - On a normal install this is **not enabled by default**, but anyone can opt in by copying `optional/AblatorDecals_VisualOnly` from the ZIP into `GameData` (needs ModuleManager). KSP counts at least 0.1 kg per part. Crafts work with both versions; delete the folder to get working shields back.
- **Cockpits and capsules:**
  - New ready-made covers for the Mk1, Mk2 and Mk1-3 pods and the Mk1 lander can, for the stock and ReStock models. The tiles run in rings around the capsule; windows and hatch stay clear.
  - These capsules also offer **Edge style** (**Shuttle RCC** or **Classic**), and their tile size, joint and thickness stay adjustable.
  - Mk1 cockpit: the whole black part of the nose is now RCC. Mk2 cockpit: bare spots ahead of the windshield and at the rear corner are closed, and the cut-outs around the RCS nozzles are round.
  - Mk3 cockpit: cleaner RCC frame around the white insert, and the round docking face at the front stays free.
- **Windows and hatches:**
  - Tiles now reach right up to the window frame and leave the whole frame clear. The white strips between neighbouring windows are gone.
  - The carbon edge runs straight below a row of windows.
  - For modders: `WindowKeepOuts.cfg` accepts window outlines (`WINDOW { outline = ... }`) and doors (`HATCH { center size }`).
- **Wings and control surfaces:**
  - RCC wraps around free wing edges and tips onto the opposite side, including the free section next to a partly attached wing.
  - Slanted fins and their rudders are both tiled on the outside. Elevons and canards are tiled on top as well if **Max wrap angle** reaches that far.
  - Fixed black triangles at wing tips and dark notches along the hinge line of the Shuttle rudder.
  - Where wing panels meet at a kink or a fin stands on a wing, RCC closes the corner completely and the tiles follow right behind it. Such corners used to show crumbled bits of both.
  - Small fins: the tip gets its RCC, and no RCC band runs across the hinge of a built-in rudder any more.
  - An airbrake with a shield placed directly on it gets a closed skin instead of crumpled tiles.
  - **Covered height** below 100 % no longer cuts a bare wedge out of tapered wings, fins and rudders: the side facing the shield is always tiled in full, only the edges and the far side are cut.
- **Carbon edge (RCC):**
  - New setting **Auto**, **On** or **Off**. Auto measures the part and uses RCC on fixed wings and fins.
  - The edge continues across stacked parts and up to parts attached at a wing edge, with clean corners on adapters.
  - Smoother highlights, and no more dark wedges or black holes beside the edge.
  - The edge along the side of a tank is no longer missing or broken into pieces when a wing or fin sits within about 25 cm of it.
- **Hull, nose cones and tanks:**
  - **Hull form** on **Auto** measures the part and picks a smooth cylinder or the exact mesh.
  - Pointed nose and tail cones have their own layout: hexagons as on Starship, squares as on the X-37B. The tiles go all the way around the tip, with or without RCC.
  - Round radial tanks (such as Stratus-V, Dumpling and Baguette) get a closed skin with the tile pattern.
  - The upper tile border sits at the same height on cones, adapters and tanks.
  - Bright gaps between fuselage parts are closed, and dark joint material fills the gaps under the tiles. Mk3 cargo bays have a continuous outer skin, with the ribs inside left bare.
- **Attached parts:**
  - Lights, batteries, RCS blocks, ladders, landing legs and similar parts are cut out of the tiles cleanly. Parts you add later sit on top of the tiles instead of sinking in.
  - Fixed solar panels are tiled and keep making power. Turn this off with **Fixed solar panels**; vessels already in flight keep their old shield.
  - Landing gear pods under wings and intakes at the end of a stack are tiled too. Intake openings stay clear, and tiles taper towards the lip of radial intakes.
- **Glow and weathering:**
  - The glow is now orange instead of lemon yellow, with softer joints, and hot tiles cast a soft halo. `glowBloom = 0` turns the halo off.
  - Large crafts now glow like small ones. KSP counts parts behind other parts as shaded, and those zeros pulled the tile temperature of long spaceplanes down until their belly stayed dark for minutes, or for the whole reentry.
  - The whole underside glows equally bright at any temperature and fades out softly over the flanks; the top stays dark. The `emissive` key of texture configs is gone, tiles need no glow texture any more. Before, single tiles and ragged darker patches on round hulls stood out, and on hot crafts the top glowed too.
  - Tiles cool four times as fast as they heat up. They no longer glow for almost a minute in vacuum or freeze mid-glow in time warp.
  - Every reentry that makes the tiles glow now leaves visible marks, even on large shields that use little ablator. The lee side stays clean.
  - With Firefly, whole rectangles of a wing no longer stay dark in the plasma glow.
  - Soot streaks and shields no longer flicker with temporal anti-aliasing (Scatterer).
- **Performance:**
  - **Editor:** much smoother, on slower PCs too. A large shield is ready about 40 % sooner and placing it no longer stutters. Auto-tile, redo and loading a tiled craft take less than half the time and no longer freeze for seconds because of the tiles. Looks, mass and protection are unchanged.
  - **Flight:** loading into flight is 2 to 3.5 times as fast: 9.4 s instead of 19.4 s for a Learstar with 16 shields, 9.5 s instead of 33.0 s for the Dynawing (one test PC). Shields rebuild in the background, so losing tiles in flight no longer freezes the game for 1 to 2 seconds.
  - **Colliders:** the tiles have far fewer of them in flight, 285 instead of 1550 on the Dynawing, and one round of KSP's collision bookkeeping takes 4 ms instead of 66 ms.
- **Other fixes:**
  - In flight, tiles are only there to be clicked; the hull below them is what is solid. Kerbals no longer stand in the air beside a swept wing, tiles no longer block a hatch, and in a crash the hull takes the hit.
  - The tiles on the closed shield of the `dockingPort1` docking port are no longer badly stretched.
  - Mirrored copies get the mirrored pattern angle.
  - The editor no longer shifts wings and control surfaces onto the tiles when you attach them.
  - Engine plumes of the Waterfall mod are no longer tiled as if they were hull (issue #4).
  - No more error when you put down the first part of a new craft with the tile window open.
  - Launching a few seconds after auto-tiling no longer sends the shields off with almost no ablator.
  - Shields thicker than about 0.27 m no longer have a negative price once their ablator is removed.
- **Known limits:**
  - A shield placed directly on an engine, landing gear or radiator does not look good. Folding solar panels, rover wheels, fixed gear and landing legs stay bare, and Auto-tile skips fairings and round radial tanks.
  - The carbon edge has a step where the Mk1 crew cabin meets the Mk1 fuselage, and where the ready-made Mk1 and Mk3 cockpit covers meet a tank.
  - Small bare spots remain on `MK1IntakeFuselage`, `mk3CargoRamp`, at the foot of `rocketNoseConeSize3` and where `mk2Fuselage` meets `dockingPort1`.
  - The shield covers the belly hatch of the Mk3 crew cabin and one belly hatch of the Mobile Processing Lab by default. **Keep hatches clear** changes that.

## 1.12.1 (2026-11-24)

- **Contour-Hugging Convex Prism Colliders (`ColliderHull.cs`, `TileBuilder.cs`, `CoverMesh.cs`, `ModuleAblativeDecal.cs`):**
  - Replaced rectangular collider boxes with contour-hugging convex `MeshCollider` prisms (`ColliderHull`) extruded from simplified 2D tile/skin outlines (`<= 24` ring vertices, PhysX-safe `<= 255` triangles) with automatic concave patch splitting across normal/depth clusters — applied to regular tile covers, `RunSkin` glued fins/elevons/airbrakes/intakes, AND pre-baked cockpit covers (`CoverMesh` v3, backwards-compatible with v1/v2).
  - Flight tile colliders are routed to each body's actual transform (`Box.Owner`), use tight prism hull bounds for landing-gear overlap checks (`OnGear`), and skip cargo-bay doors, shielded docking-port doors, and landing gear so animated doors, wing-top gear bays, and bay interiors stay 100 % unobstructed.
- **Fixed Hull Coverage, Adapter, Bicoupler, Airbrakes & Shielded Docking Port (`TileBuilder.cs`, `ModuleAblativeDecal.cs`):**
  - Added `TileBuilder.CargoBayInnerFace()` filtering for hollow `ModuleCargoBay` parts, dropping inward-facing cavity walls, door linings, door-seam thickness faces, and interior end bulkheads so raising `Max wrap` / `Cover height` never places stray tiles inside the cargo bay.
  - Fixed `adapterEngines` (Mk3 Engine Mount) via `TileBuilder.RecessedNodeCut`, `adapterSize3-Mk3` wrap-line loft spikes/disconnected beaks via iterative `TrimWrapSlivers`, `mk2_1m_Bicoupler` colliding-front barrel gaps via interior-void filling, airbrake panel coverage, landing-gear wing-top clipping (`OnFarSide`), and `dockingPort1` closed dome skin coverage.
- **Flags & Conformal Decals Lifted Cleanly onto Tiles (`ModuleAblativeDecal.cs`):**
  - Stock flags and Conformal Decals attached over tiled hulls or large cockpit RCC/ceramic caps automatically lift cleanly onto the tile tops (idempotent across thickness increases/decreases, and drop back cleanly to the hull if tiles shrink away).
- **Space Shuttle RCC & Stealth Carbon Borders, Smoothed Edges & 360° Wing Wrap (`TileBuilder.cs`, `SurfaceIndex.cs`, `TileHost.cs`, `ModuleAblativeDecal.cs`, `make-rcc-textures.ps1`):**
  - Added toggleable **RCC carbon border** (`carbonBorder`) with full PBR (`_MET`, `_NRM`, `RccGlow`): authentic Space Shuttle SiC-graphite RCC with T-seals for Square tiles (`RccSquare`) and stealth 2×2 diagonal twill carbon-composite with 60° chamfered seams for Hex tiles (`RccHex`).
  - **Full-edge 360° wing wrap & smoothed curved-hull RCC:** RCC on wings, fins, and strakes wraps seamlessly over the rounded leading-edge apex onto the upper bevel without seam steps; curved nose cones (`rocketNoseConeSize3`, `rocketNoseCone_v2`/`v3`, small cones) smooth wrap-line staircases into crisp, continuous RCC borders without protruding wedges; internal wing/fuselage/elevon seams, open windows, hatches, hinges, RCS blocks, and `mk2DockingPort` seams stay cleanly suppressed.
  - **Major editor & collider speed-ups:** Cached neighbor meshes across tile-setting changes, bounded neighbor indexing to 2.6 m around the parent hull, added coarse-to-fine edge sampling, targeted neighbor notifications, and 2D grid-bucketed collider coverage checks.
- **Cockpit Covers: Solid Mk1 RCC Nose Tip, Clean Mk3 Strip, Unstretched UVs, Exact-Mesh RCC Unlock & v3 Covers (`CockpitEdgeBuilder.cs`, `CockpitCover.cfg`, `CoverMesh.cs`, `TileHost.cs`, `ModuleAblativeDecal.cs`):**
  - Closed the `Mark1Cockpit` sharp nose tip cleanly in solid smooth RCC (`PLANE { ceramic = true }`), fixed `EmitCeramicShell` UVs on `Mark1Cockpit` and `mk2Cockpit_Standard`, and switched cockpit caps to uniform cap glow (`FlatGlow`) without mutating the shared wing `RccGlow` texture.
  - Replaced `mk3Cockpit_Shuttle`'s nosecap ceramic with a clean, handcrafted 0.14 m beveled RCC border strictly along the tile-to-white-hull edge with zero belly blobs, zero Hex nose holes, and zero dark blotches on the front strip.
  - Added **Edge style** (`Shuttle RCC` / `Classic`) PAW toggle for all three cockpits, upgraded `CoverMesh` to v3 (with convex prism colliders), re-baked all 8 pre-made cockpit `.bin` covers, and unlocked **RCC** / **Smooth hull** immediately when toggling **Cockpit shape** off (`exact mesh` mode) without PAW layout jumps.
- **Smart Auto-Predict (Including Alt-Copy) (`PartPredictor.cs`, `ModuleAblativeDecal.cs`):**
  - Automatically predicts **RCC** ON strictly for wings, fins, and strakes (OFF on tanks, fuselages, adapters, elevons, bays, and cockpits) and **Smooth cylinder** strictly for genuine uniform cylindrical hulls (automatically OFF on adapters, cones, Mk2/Mk3, and boxy/octagonal parts) — including when Alt-copying decals between parts.
- **Calibrated Reentry Weathering & Zero Leeward Weathering (`ReentryWeathering.cs`, `ModuleAblativeDecal.cs`):**
  - Reduced single-reentry weathering intensity by ~31–35 % (continuing to build naturally over 3+ reentries) and eliminated leeward/cold-side weathering: surfaces facing away from the reentry airflow or decals that never experienced ablative heating stay 100 % clean (0 % weathering) while heated neighboring panels remain seamless across seams.
- **Fine-Tuning PAW Group Open by Default (`ModuleAblativeDecal.cs`):**
  - The **Fine tuning** (`ablatorFine`) right-click menu group now starts expanded by default and remains manually collapsible.

## 1.12.0 (2026-11-23)

- **Starship-Style Curved-Hull Cross-Flow Streaks (`TileHost.cs`, `ModuleAblativeDecal.cs`):**
  - Added a second vessel-space streak layer (`AblativeDecalCrossStreaks`, `renderQueue = 3002`, zero extra textures) active strictly on curved tank/fuselage flanks (`|n · span| > 0.12`): feathery reentry plasma streaks now fan outward and backward from the belly centerline **down around the cylinder curvature** (just like real Starship reentry flow) while remaining 100 % seamless across stacked tanks and keeping flat delta wings purely nose-to-tail.
  - Also previews live on curved tanks and fuselages when dragging the **Weathering** slider in the VAB.

## 1.11.6 (2026-11-23)

- **Fixed Reentry Streak Direction & Earlier Post-Peak Emergence (`TileHost.cs`, `ModuleAblativeDecal.cs`):**
  - **Straight nose-to-tail streak direction:** Kept `VesselChar.Belly` as the true outward belly normal and projected the 3D reentry airflow tangentially onto the belly plane (`flowSurf`) in `TileHost.ProjectStreaks`. Fixes the ~30° diagonal wing skew caused by orthogonalizing `Belly` against a 40° AoA airflow vector.
  - **Earlier streak visibility:** Shifted `glowMask` from `0.08..0.45` up to `0.32..0.72` (tucking streaks away only during bright peak plasma flames, so they emerge right away as peak heating eases instead of waiting until all glow is completely gone) and tightened onset to `0.006..0.018`.
  - **No post-reentry texture flicker:** Increased `StreakLift` (`1.8 mm -> 3.5 mm`) and disabled `receiveShadows` on `AblativeDecalStreaks` to eliminate depth z-fighting and shadow-map acne flickering against the underlying tile mesh.

## 1.11.5 (2026-11-23)

- **Restored Clear Post-Reentry Weathering Visibility (`ModuleAblativeDecal.cs`, `CharStreaks.cs`):**
  - Fixed spaceplane belly attenuation where linear `0.55 + 0.55 * windward` cut 35° AoA bellies in half relative to v1.11.1 (`0.86` vs `1.50`), stacking with the streak alpha reductions to drop visibility to ~27 %. Now uses `0.65 + 0.65 * Sqrt(windward)` (continuous across seams, `~1.14` on a 35° AoA belly), restores crisp ash/soot streak contrast (`strength 0.90 / 0.96`, `Pow(u * 5.2, 0.50)`), and keeps both the delayed onset and glow-fade mask so streaks stay hidden during flames and emerge clearly and seamlessly after cool-down.

## 1.11.4 (2026-11-23)

- **Hotfix: Reentry Charring & Streaks Restored (`ModuleAblativeDecal.cs`):**
  - Fixed a Unity API trap in v1.11.3 where `Mathf.SmoothStep(0.006f, 0.025f, u)` interpolated between `0.006` and `0.025` instead of returning `[0, 1]`, multiplying all reentry charring by `~0.006` (making it invisible). Replaced with a proper `[0, 1]` `SmoothStep01(e0, e1, x)` helper for both the delayed onset and the glow-fade mask.

## 1.11.3 (2026-11-22)

- **Delayed, Glow-Aware Streak Onset & Seamless Vessel-Wide Projection (`CharStreaks.cs`, `TileHost.cs`, `ModuleAblativeDecal.cs`):**
  - **No dark lines over reentry flames:** Added a smooth delayed weathering onset (`SmoothStep(0.006, 0.025, u)`) so shields stay clean during the first seconds of reentry, AND faded the un-emissive streak overlay out while tiles are glowing hot (`glowMask = 1 - SmoothStep(0.08, 0.45, glowShownMax)`) so weathering streaks emerge naturally only as the glowing plasma cools down.
  - **100 % seamless streaks across wings & fuselage:** Replaced per-decal `maxExposure` and per-host gradients with continuous vessel-space windward facing (`95 %` unified vessel char + continuous `WorldBinNormal` dot `-flow`), replaced the 45° normal-flip UV projection with a C∞ continuous vessel-space belly-wrap projection depending purely on vertex position, increased streak scale (`4.2 m × 7.5 m`) with longer, softer flow plumes (`perV = 1`) to eliminate part-seam steps and repeating stamp rows across wide delta wings, and dialed overall weathering intensity down slightly (~18 % subtler).

## 1.11.2 (2026-11-22)

- **Tidied VAB Right-Click Menu (PAW) (`ModuleAblativeDecal.cs`):**
  - Removed the **Texture** (`textureAcross`) and **Texture scale** (`textureScale`) controls from the PAW completely (fields remain persistent so legacy saves load cleanly).
  - Hid the redundant **Ablator** readout in VAB (KSP already shows the stock Ablator resource bar) and moved **Parts covered** (flight-only), **Tiles** count, **Pattern angle**, **Joint width**, and **Hull surface** (`smoothHull`) into the collapsed **Fine tuning** group so the main **Tiles** and **Area** groups stay short and focused on everyday controls.

## 1.11.1 (2026-11-22)

- **PBR Calibration (`ModuleAblativeDecal.cs`, `make-pbr-textures.ps1`, `TileHost.cs`):**
  - Fixed `TexturesUnlimited` shader lookup to target `KSPShaderTools.TexturesUnlimitedLoader.getShader("TU/Metallic")` so `TU/Metallic` actually activates instead of falling back to Unity `Standard`.
  - Calibrated PBR base colors for **Black** (`HexBlack` / `SquareBlack`) and **Plain Ceramic** (`Ceramic`) so tiles render true deep jet-black / charcoal matching `renders/02_tile_variants.png` instead of washed-out grey-brown in KSP's Gamma PBR pipeline.
  - Made **Stainless Steel** (`HexSteel` / `SquareSteel`) clean, cohesive brushed satin steel with **uniform reflectivity across all tiles** (`Metallic = 0.84`, `Smoothness = 0.62`, zero per-tile mirror normal tilt — eliminating the disco-ball reflection look).
- **Weathering Streaks on Plain Ceramic & Refined Steel Scorch (`ModuleAblativeDecal.cs`):**
  - **Plain Ceramic** now receives the same pale ash-silver wind-aligned reentry streaks (`HexBlack`/`SquareBlack`) as Black tiles instead of invisible dark-on-dark soot.
  - **Stainless Steel** weathering now keeps its bright brushed metallic base (subtle warm matte oxidation tint + softened smoothness) with crisp dark charcoal-brown soot streaks (`Soot`) streaming across the tiles.

## 1.11.0 (2026-11-22)

- **Full PBR Materials & Mirror-Gleaming Stainless Steel (`make-pbr-textures.ps1`, `TileHost.cs`, `ModuleAblativeDecal.cs`):**
  - Switched the default tile shader to `shader = PBR`, which automatically selects **`TU/Metallic`** (TexturesUnlimited), **`Resurfaced/Standard`** (Shabby + Resurfaced), Unity built-in **`Standard`** (pure stock KSP), or falls back to `KSP/Emissive/Specular` — with full KSP ReflectionProbe cubemap reflections, Deferred Rendering compatibility, per-tile reentry glow (`_Emissive`/`_EmissionMap`), and `Mesh.RecalculateTangents()`.
  - Generated full PBR Metallic-Smoothness (`*_MET.png`, R = Metallic, A = Smoothness) and tangent-space beveled Normal maps (`*_NRM.png`) for all finishes (`Black`, `Steel`, `Ceramic`, `White`), and rebuilt `HexSteel.png` & `SquareSteel.png` into clean, gleaming brushed/polished 304L stainless-steel panels (per-tile reflectance, smoothness `0.72–0.96`, metallic `0.94–0.99`, and subtle `±3°` per-tile normal tilt for authentic mirror-mosaic shimmer).
  - Charring now also fades PBR smoothness and metalness toward matte scorch under heavy soot.
- **Multi-Reentry Weathering Curve (`CharStreaks.cs`, `ModuleAblativeDecal.cs`):**
  - Calibrated weathering so a single Kerbin reentry (`~6 %` ablator) reliably reaches **~85 %** of the v1.10.1 max look, while 2+ reentries (`12–25 %+` ablator) build up **up to ~1.75× stronger** heavy veteran scorch streaks and ash/soot patina.
- **Reentry Tile Loss Toggle — Off by Default (`ModuleAblativeDecal.cs`, `DecalWindow.cs`):**
  - `Reentry tile loss` (`tileShedding`) now defaults to **Off** across all game modes (Sandbox, Science, Career) and is placed directly in the main **Tiles** PAW group as well as in the Editor toolbar window (`DecalWindow`).
- **White Variants Disabled via Config (`Textures.cfg`, `B9PartSwitch.cfg`, `DecalWindow.cs`):**
  - Disabled `NASA White` (`HexWhite`, `SquareWhite`) and the `Shuttle White` preset everywhere without deleting any textures or code — flip `enabled = True` in `Textures/Textures.cfg` (and uncomment the `White` `SUBTYPE` in `Patches/B9PartSwitch.cfg`) to re-enable them at any time. Legacy crafts saved with White continue loading cleanly.

## 1.10.1 (2026-11-22)

- **Fixed Reentry Charring & Streak Overlay Not Appearing in Flight (`ModuleAblativeDecal.cs`, `TileHost.cs`):**
  - Fixed a Unity 2019.4 `LoadRawTextureData: not enough data provided` exception in `StreakTexture()` caused by uploading mip-0 bytes into a mip-mapped `Texture2D`, which aborted `ApplyChar()` before either base tile charring or the streak overlay could run. Now uploads via `SetPixels32()` + `Apply(true, true)` so Unity generates all mip levels cleanly, and isolates streak initialization so base charring can never be blocked.
  - Removed double alpha attenuation on streaks (`strength` `0.85` / `0.95` instead of `0.48` / `0.55`, since `CharStreaks` already caps peak pixel alpha at `0.40–0.47`), tuned the ablator response curve (`Pow(uni * grad * 4.5 * dirFactor, 0.55)`) so typical `5–15 %` Kerbin reentries show clear, tasteful Starship/Shuttle wind streaks and matte ash patina, and bumped `StreakLift` to `1.8 mm` for extra depth-buffer margin at long zoom.

## 1.10.0 (2026-11-22)

- **One-Sided Capsule Covers (`CockpitCover.cfg`):** All conical, spherical, and cupola capsule covers now shield ONLY one side (the windward belly half, no 360° bottom wrap), including a stepped side-window contour on `mk1-3pod` that runs cleanly behind the side windows straight down to the bottom rim while keeping the entire opposite half bare and white.
- **Mobile Lab (`Large_Crewed_Lab`) Hatch Covered & Straight Cylinder Ends (`crewCabin`, `Large_Crewed_Lab`):**
  - `Large_Crewed_Lab` now defaults to `keepHatches = false` (and its two hatch portholes are removed from `WindowKeepOuts.cfg`), so the heatshield cleanly covers the hatch on the tiled side while keeping all 6 side windows free.
  - Added `SurfaceIndex.ClampEndCollar` so outward end-flange flares and end-ring bumper protrusions on cylindrical cabins (`crewCabin`, `Large_Crewed_Lab`) stay flush and straight from top to bottom instead of flaring outward at the stack seams.
- **Vessel-Wide Unified Charring & Wind-Aligned Reentry Streaks (`CharStreaks.cs`, `TileHost.cs`):**
  - All heat shields on a vessel now share a unified vessel-wide char level (`80 %` area-weighted vessel mean + `20 %` local + subtle `±12 %` nose-to-tail gradient) for seamless transitions across adjacent modules.
  - Added a procedural, seamless `512×512` directional streak overlay (`AblativeDecalStreaks`, `KSP/Alpha/Translucent`) projected in vessel root space along the heat-weighted reentry airflow direction (`charFlowDir`, persisted across saves): moderate Starship-style feathery silver-ash streaks on **Hex Black**, subtle Shuttle-style smoky silver-grey flow bands on **Square Black**, and dark charcoal soot streaks on **White / Steel / Ceramic** — flowing unbroken across module seams!
- **Editor Window Cleanup (`DecalWindow.cs`):** Removed the experimental "Tile whole belly" feature and moved **Highlight all heat shields** to the very top of the Editor toolbar window.

## 1.9.1 (2026-11-22)

- **FreeIva Compatibility (`mk3CrewCabin` & `Large_Crewed_Lab`):** Unattached stack nodes now only generate stack cut planes when they are true axial end nodes (`|dir.y| > 0.7`, excluding `*airlock*`/`*hatch*` nodes via `TileBuilder.FreeNodeCuts`). Fixes FreeIva's radial hatch nodes (`node_stack_front`/`back`, `node_stack_airlockL`/`R`) slicing off both faces and the door of `mk3CrewCabin` and breaking `Large_Crewed_Lab` into a flat preview. Also added a `Reseed()` fallback when a decal attaches directly on top of a window/hatch keep-out.
- **Long 5 m Tank Axis Lock (`Size4_Tank_04`):** Added `SmoothAxisLock` so tiles on long smooth-cylinder tanks align strictly to the part's axis without tangent-frame drift across 15 m weld ripples (eliminating diagonal collision artifacts at non-zero pattern angles).
- **PAW Cleanup:** Completely removed all UI attributes and handlers from `areaLimited`, `width`, `height`, `unrolled`, and `straightBorder` (kept as plain persistent fields for legacy saves), and updated `cockpitShape_off` from `"Width and height"` to `"Whole part"`.
- **Capsule & Cockpit Refinements:** Removed `keepRcs = true` from `mk1-3pod` (RCS nozzles now tiled cleanly with no holes). Removed the bespoke `mk2Cockpit_Inline` cover and deepened its `WindowKeepOuts.cfg` panes so all 4 canopy windows stay clear under normal tiling.

## 1.9.0 (2026-11-22)

- **One-Click "Tile whole belly" in Editor Window (`DecalWindow`):** Added belly direction selector (`Auto`, `-Y`, `+Z`, `-Z`, `+X`, `-X`) and **Tile whole belly** button that automatically attaches decals to every uncovered belly-facing fuselage, tank, bay, cockpit, and capsule on the vessel (applying the active pattern, finish, and tile size with single-step Ctrl+Z undo).
- **Docking Ports & HeatShield Transitions (`Patches/SurfaceAttach.cfg`):** Enabled surface-attaching decals onto `dockingPortLarge`, `dockingPort1`, `HeatShield0/1/1p5/2/3`, `restock-heatshield-1875-1`, `InflatableHeatShield`, `InflatableAirlock`, `restock-airlock-1`, and `docking-nose-0625-1`. Lowered smooth-cylinder minimum height from `0.25 m` to `0.10 m` so thin cylindrical docking rings and heatshield rims wrap cleanly.
- **Window Audit & Protection (`WindowKeepOuts.cfg`):** Audited all 70 crewed parts across Stock, Making History, ReStock, ReStockPlus, SSPX, and Near Future Spacecraft and added **60 parts / 313 cleaned window keep-outs** (`Keep windows clear` toggle in **Fine tuning**), with automatic recessed-window depth padding (`TileBuilder.WindowKeepHalf`) so windows recessed inside smooth cylinders (`crewCabin`, `Large_Crewed_Lab`, `sspx-aquaculture-375-1`, etc.) stay crisp and unobstructed.
- **Capsule & Lander Covers Shield Only the Windward Belly (`CockpitCover.cfg`):** 26 covers across Stock, Making History, ReStock, ReStockPlus, and Near Future Spacecraft, designed like the Mk1/Mk2/Mk3 cockpits instead of wrapping the whole capsule: windows, hatches, and the leeward upper hull stay clean and white. Conical reentry pods (`mk1pod_v2`, `mk1-3pod`, `Mk2Pod`, `restock-mk2-pod`, `command-25-1`, `command-mk3-9`) get 3D tiles on the whole lower skirt plus the `+Z` belly, with a smooth line sweeping up the sides behind the windows (`REGION`), and axis-referenced smooth ceramic rims (new cover key `ceramicAxis = true`). Inline cockpits (`Mark2Cockpit`, `mk2Cockpit_Inline`) shield only the belly half (`z >= 0.05`). Spheres, landers, and the cupola get a thin smooth ceramic coat (`ceramicAll = true`) only on the lower reentry bowl (`kv1Pod`–`kv3Pod`, `restock-pod-sphere-1..3`), the collar below the glass dome (`cupola`), or the side away from the windows (`landerCabinSmall`, `mk2LanderCabin_v2`, `MEMLander`, Near Future landers and utility pod).
- **Sleek Ceramic Coat (`ceramicAll`):** The all-ceramic shell now sits 5 mm above the hull instead of 25 mm, so handrails, trims, and corners no longer balloon into blobs. It never places tiles, and flat stack bottoms stay bare.
- **No More Tiled Stack Faces & Docking Faces:** In whole-part mode every stack node now gets a cut, even when nothing is attached, so flat end bulkheads, docking-port faces (`dockingPortLarge`, `dockingPort1/2/3`, `docking-nose-0625-1`), and heat shield ends stay clean. Recessed end-face pockets (Mk2 end profiles) stay bare instead of getting jagged tiles. The smooth cylinder drops flat caps and end flanges entirely, and smooth-hull parts get the dark joint bed under their tiles, so no white shows through seams.
- **Smooth Cylinder on Station Labs:** Smooth-hull auto-detection now accepts round parts whose recessed windows or raised frames move only a few sectors (`Large_Crewed_Lab`). Mk3-like flat bellies are still rejected. The window frames and handrails get the protrusion skin, and only the window panes stay cut out.
- **Tighter Window & Hatch Cutouts:** Window keep-outs get a 5 mm in-plane frame (was 15 mm). `--scan-windows` merges panes only within 2 cm (was 15 cm), so `mk1-3pod` gets its four real panes instead of one 80 cm box (`Mk2Pod` and `mk2LanderCabin_v2` refreshed too). Hatch keep-outs reach at least 14 cm deep (`TileBuilder.HatchKeepHalf`), so recessed hatch doors are cut free, not only their frames.
- **Radial Service Bays (`ServiceBay_125_v2`, `ServiceBay_250_v2`, `service-tank-*`):** Filtered out interior hinge cylinders and inner door thickness faces (`TileBuilder.DoorOuterFace`) and wrapped all four moving bay doors in a continuous outer skin (`DoorSkin`) that animates with the doors and follows the decal's wrap and stack cuts. The bay frame gets the same closed outer skin, and skin edges flare out at the foot to close hairline seams, so no white patches or slits show between doors and frame.
- **Reentry Glow & Charring Overhaul + Sandbox Support:**
  - **Faster post-reentry cooldown & smoother onset:** Lowered `glowHeatCapacity` (`30 -> 10`), raised `glowConduction` (`0.02 -> 0.08`), reduced `glowFadeTime` (`3 -> 1.5 s`), raised glow onset to `720 K` with smoothstep color transitions (deep cherry red -> molten orange -> gold -> yellow-white), and widened directional `LocalWeight` (`0.15..1.25`) so noses and leading edges glow first.
  - **Visible finish-aware charring in ALL modes (including Sandbox):** Boosted charring response (`Pow(used * 3.0 * dirFactor, 0.65)`) with matte `_SpecColor` fade — oxidized matte ash-brown scorch on **Black** tiles and dark smoky charcoal soot on **White**, **Steel**, and **Ceramic**. Charring now works in Sandbox, Science, and Career; **EVA Repair** is hidden in Sandbox (Science & Career only).
- **UI & Alt-Copy Fixes:** Hid Width, Height, Coverage (`areaLimited`), Unroll, and Edge controls in the PAW (fields remain persistent for legacy saves). Fixed Alt-copying a decal onto `mk3CrewCabin` retaining `keepHatches = true` from another part (`initParent` resets parent defaults when switching parent part type).

## 1.8.0 (2026-11-22)

- **New Tile Finishes (`NASA White` & `Steel`):** Added **White** (NASA LRSI off-white ceramic tiles, `HexWhite` / `SquareWhite`) and **Steel** (brushed stainless steel with subtle heat-tinted edges and specular sheen, `HexSteel` / `SquareSteel`) alongside **Black** and **Plain ceramic** in the PAW, Editor toolbar window, `Textures.cfg`, and `B9PartSwitch.cfg`.
- **Automatic Smooth Cylinder & Visual Pipe Overlay for Round Parts (ReStock, ReStockPBR, SSPX, NFLV):** Cylindrical and conical tanks/station modules with molded horizontal stiffening ribs or external vertical fuel pipes/ladders/handrails now automatically fit a smooth 64-segment surface-of-revolution envelope (`Hull surface: Smooth cylinder / Exact mesh` toggle in **Area**, auto-enabled on axisymmetric hulls and auto-disabled on flat-bellied/non-round hulls like Mk2, Mk3, wings, and hubs). Horizontal ribs and weld grooves are smoothly bridged (zero white stripes), while protruding external pipes and ladders receive a purely visual, untiled, finish-matched conformal skin overlay (like landing gear & intakes — glows and chars with the shield, zero colliders/mass/cost).
- **Round-Parts & Mod Compatibility:**
  - **Service Bays & Cargo Bays (`service-tank-375` / Near Future Spacecraft, etc.):** Fixed attaching a decal directly onto a bay door showing a floating flat preview rectangle (`no usable surface`). Added automatic closed-vs-open door pose verification and support for articulated multi-segment folding doors (`DoorA..DoorE`).
  - **TweakScale & B9PartSwitch Parent Mesh Watcher:** Automatically detects parent part scale changes (`TweakScale`) and mesh variant switches (`B9PartSwitch` on NFLV, SSPX, ReStock) and rebuilds the tile surface immediately.
  - **5 m & 7.5 m Tanks (`ReStock`, `ReStockPBR`, `NFLV`):** Expanded whole-part unrolled footprint to $\pi \cdot R_{\text{far}}$ so short wide 5 m / 7.5 m tanks wrap full 180° without clipping, raised default `maxTiles` from `40,000` to `60,000`, and enabled bounded whole-part island flooding (`FloodIslands`) in Exact-mesh mode.
- **Mk3 Passenger Module (`mk3CrewCabin`) & Hatch Toggle:** Added **Keep hatches clear** (`keepHatches`) toggle in **Fine tuning** — defaults to **Tile over** on `mk3CrewCabin` (so its bottom hatch/door and windows are tiled cleanly) and **Clear** on all other parts.
- **Editor Quality of Life:** Added one-click **Presets** (*Starship*, *Shuttle*, *Shuttle White*, *Delta Steel*) and **Highlight all heat shields** toggle to the Editor toolbar window (`DecalWindow`), plus **Copy settings to all shields** right in the PAW.
- **Weathering, Directional Soot Gradient, Thermal Status & Warnings:** Added **Weathering** slider (0–100%, live re-tint without mesh rebuild), per-bin directional reentry charring (windward tiles char up to ~2× darker than leeward ones), flight **Shield status** readout (*Nominal / Marginal / Ablator low! / Depleted!*), and one-shot screen warnings at <10% and 0% Ablator.
- **Optional Reentry Tile Shedding & Engineer EVA Repair:** Added **Reentry tile shedding** toggle (defaults **Disabled** in Sandbox, **Enabled** in Science & Career) that sheds up to 25% of tiles in 5% steps under extreme heating or low Ablator. Engineers on EVA can **Repair heat tiles (EVA)** to restore shed tiles and refill Ablator (free in Sandbox & Science; consumes 1 stock `evaRepairKit` in Career).
- **Mod Compatibility Patches & Release Tooling:** Added optional ModuleManager patches for **Community Tech Tree** (`heatManagementSystems`), **Deadly Reentry**, and **FAR** (`GeometryPartModule` exclusion). Added MIT `LICENSE`, moved internal design docs into `docs/`, and added `tools/package-release.ps1` for clean CKAN/Linux-compatible release ZIPs.

## 1.7.4 (2026-11-21)

- **Smooth black untiled ceramic on Mk1 & Mk2 cockpit nose tip and sides (`ceramicSideDeg`):** Mk2 (`58°`) and Mk1 (`50°`) cockpits now render a sleek, mask-clipped smooth matte black ceramic shell over the nose tip and both sides/chines (with per-normal reentry glow bins and flush stack-seam cuts), while keeping real 3D individual Hex/Square tiles on the belly and the upper nose ahead of the windshield. Mk3 remains 100% real 3D tiles. All Mk1 and Mk2 pre-baked cockpit covers rebaked.
- **Fixed false red glow when pitching up after reentry:** Convective cooling in cold air now acts across the boundary layer even in level flight (`TileGlow.EffectiveFacing`), radiative/conductive cooling no longer gets stuck at residual hull skin temperature, and directional airflow glow weighting (`TileGlow.BinTemp`) smoothly activates only while external air is hot enough to heat tiles (`> 550 K`), so pitching up at subsonic/transonic speeds after reentry never flashes the shield red.
- **~15× faster Hex ↔ Square switching on Mk2 parts:** Removed the legacy `Fill()` pass from non-overlay Mk2 hull parts (which took 1–2.1 s per part while `AddTankJointBed` already closes the hull in < 2 ms), cutting `mk2DockingPort` rebuilds from ~2,100 ms to ~128 ms and `mk2CrewCabin` from ~1,886 ms to ~139 ms. Also immediately cancels stale in-flight editor background jobs when a new switch is requested.

## 1.7.3 (2026-11-21)

- **Cockpits (Mk1 / Mk2 / Mk3) with clean 3D individual tiles:** Replaced the old cockpit border-fill pass (which dropped curved border tiles and produced flat black patches and holes) with exact contour clipping directly in tile placement plus a recessed dark joint underlay (`AddMaskJointBed`). Restricted nose caps (`CapShell`/`CurvedShell`) to true doubly-curved nose tips so 1D chines and belly faces on Mk2/Mk3 stay tiled with real 3D tiles. Fixed asymmetric nose-panel cutout on the Mk3 cockpit (`CockpitCover.cfg`). All six pre-baked cockpit covers (`Hex` and `Square`) rebaked (~3× smaller files, 100% mask coverage, 0 protruding tiles).
- **Part-seam gaps fixed:** Fixed inward cargo-bay / service-bay stack nodes (`top2`/`bottom2`, recessed 20–100 mm inside the outer bulkhead) cutting off exterior tiles and creating 40 mm gaps between stacked bays. Prevented shallow tapers from pulling cut planes behind the seam, kept smaller seam slivers at stack cuts, and disabled bevels on tiles right beside a stack seam so adjacent parts meet flush without V-grooves.
- **Performance & stability:** Reduced default `glowBinAngle` / `glowMaxBins` from `6°` / `48` to `18°` / `12` (and capped overlays at `24°` / `8`), cutting material and draw-call counts by ~4–10× per decal. Eliminated 50 Hz `FixedUpdate` GC allocations, added early returns when packed or cool in vacuum, and switched frontal-area summation to bin level. Upgraded `SurfaceIndex.CurvedShell` from $O(V^2)$ to an $O(V)$ spatial hash. Made editor background build jobs cancellable, fixed mirrored transform normals and leaked cloned materials in `TileHost`, cached localized labels and input lock state in `DecalWindow`, prevented `Apply to all` from overwriting fixed `tileSize`/`thickness` on pre-baked cockpit covers, and added KSP-AVC metadata (`AblatorDecals.version`).

## 1.7.2 (2026-11-21)

- Cockpit polish: grids now unwrap cleanly across sharp edges (Mk2 chine) instead of starting a second flood; border fill extends slightly underneath trimmed edge tiles (~1 cm strip, eliminating bright gaps), and untextured fill pieces are dark; all cockpits rebaked. Shielded docking port hood receives border fill and a closed tip. Preview renderer: undersides shaded dark like in-game.

## 1.7.1 (2026-11-21)

Following the 1.7.0 playtest. Verified offline (0 build warnings/errors, SelfCheck passing), renders in `preview/v15/`.

- **Smooth cockpit masks** (Mk1/Mk2/Mk3): tiles protruding more than 5 mm outside the mask are dropped; border fill closes flush along the mask contour (dark, without jagged steps), including across the Mk2 chine. Mk3: fixed the dark patch underneath the cockpit (caused by a large belly face misidentified as a nose cap). All six cockpits rebaked.
- **mk2DockingPort** is treated as a regular fuselage part again (shielded docking ports now only apply to the capped port with a single stack node).
- **Winglets/Flaps**: skin wraps up to 150° (no remaining bright edge), and a winglet spanning a seam to a neighbor part is tiled on both sides of the seam (stack cuts now apply only to doors).
- **Shielded docking port (capped)**: no tiles underneath the closed hood (base and doors treat each other as obstacles).
- **Glow**: reduced contrast between individual tiles (flatter emission textures), joints glow along with tiles (`KSP/Emissive/Diffuse`), and tiles glow hotter or cooler based on airflow incidence (nose, belly, leading edges hotter; smoothstep transition). → `preview/v15/glow.png`.

## 1.7.0 (2026-11-21)

Following the 1.6.2 playtest. Verified offline (0 build warnings/errors, SelfCheck passing), renders in `preview/v14/`.

- **Real individual tiles instead of projected skin** on fuselages, Mk2 parts, cargo bays, and cockpits; continuous skin remains only for landing gear, air intakes, winglets, and control surfaces. This also eliminates gaps at part seams (where projected skin lifted along rounded part ends and pulled back from seams).
- **Squares wrap as far as Hex** across the chine of Mk2 tanks and Mk2/Mk3 cargo bays: across sharp creases, tiles unwrap onto the adjacent face (Hex already crossed via diagonal steps).
- **Cockpits rebaked** (same masks): island floods no longer place tiles between tiles of the main flood (which caused Voronoi artifacts with Squares); they now maintain one cell spacing for uniform tiles.
- Gap filling restricted to borders (at most 1.5 tiles from a real tile).
- **Shielded Docking Port** (Clamp-O-Tron Shielded) on a tiled part: real tiles on the protective doors that animate with the port; docking face stays clear, base gets skin coverage.
- VAB Organizer: Heat Shields subcategory (`Patches/VABOrganizer.cfg`). Tech tree: `supersonicFlight` alongside the Mk2 cockpit, `entryCost = 4000`.
- Preview tool: `acc=1` (include tiles from previous decals to inspect seams), `--mudump <.mu>`.

## 1.6.2 (2026-11-20)

Following the 1.6.0/1.6.1 playtest. Verified offline (0 build warnings/errors, SelfCheck passing), renders in `preview/v13/`.

- **Closed skin on all Mk2 fuselage parts** (tanks, cabin, docking port, adapters; excluding cockpits, cargo bays, lander can): Squares reach as high as Hex, no ridge along the chine, no gaps at part seams. Interior surfaces (docking port tunnel) stay clear.
- **Improved skin mapping** (also cockpit covers, gear, intakes, fins): arc-length parameterization around the hull instead of angular (no stretched/squashed side tiles, no fan distortion at intake ends); flat parts (winglets, fins, flaps) projected straight through their thin axis (no zigzag edges). All six cockpits rebaked.
- **Flush part seams**: tiles cut at a plane or mask no longer have a bevel there; upper edges of adjacent parts meet without a V-groove (including cockpit-to-fuselage).
- **Landing gear**: side faces no longer dropped in sawtooth patterns (corner-based instead of center-based check); top faces (> 95° from decal normal) stay clear; gear on the opposite side of the part is excluded from the decal.
- **Glow**: banding in 1.6.0 came from per-bin glow (6° bins grouped greedily by normal) and per-part skin temperature; since 1.6.1 one shared value per craft drives all tiles, skins, and cockpit covers. Preview: `glow=<emissiveTexture> glowK=<K>`.
- Preview: `edgeB`/`edgeT` views (tile ends at stack faces), debug modes `gearWrap`, `gearDebug`.

## 1.6.1 (2026-11-20)

- Mk3 cockpit reworked: nose cap with angular chin plus dark side panel step behind the hatch; belly tiled, upper fuselage clear. All six cockpits rebaked (100% mask coverage).
- Mk1/Mk2: stack-face cut plane shifted slightly back (removes stray strip along front rim).
- Stronger peak glow: added stops at 1700 K (white × 1.65) and 2000 K (white × 2.8).

## 1.6.0 (2026-11-20)

- Pre-baked cockpit covers for Mk1 C, Mk2 B (side line raised 12 cm), and Mk3 B. All three support Hex and Square as well as attached landing gear.
- Continuous tiled shells for landing gear and air intakes; landing light reflector face stays clear. Flaps follow the covered side.
- Gap filling at cockpit masks and Mk2 tanks, plus dark joint bed closing tank sides up to the wrap limit for both patterns.
- Updated glow textures for Square/Black, Hex/Ceramic, and Square/Ceramic. Reentry summary logs peak tile temp and peak intensity.
- Measurements and reproduction steps in [docs/CLAUDE-HANDOFF.md](docs/CLAUDE-HANDOFF.md).

## 1.5.0 (2026-11-19)

Following the 1.4.0 playtest. Verified offline (clean build, SelfCheck passing, KSP APIs and shaders checked against game files).

### Module

- **Three-state glow**: cool (no glow below 550 K), medium (800 K: orange with darker edges), peak (1300 K: white-yellow core with orange edges), smoothstepped and time-damped. Uses `KSP/Emissive/Specular` (`_Emissive`, `_EmissiveColor`, plus `_TemperatureColor`) with per-pattern emission atlases (`Textures/HexGlow.png`, `SquareGlow.png`). Plain ceramic glows flat (`glowFlatColor`), falling back to `_TemperatureColor` without emissive shader support. Preview: `preview/v11/glow-states.png`.
- **Fixed glow banding**: narrowed bin angle from 20° to 6° (`glowMaxBins` = 48), averaged skin temperature and convection coefficient by tile area across the entire decal so seams never jump, and replaced the multi-plateau 5-stop ramp with smooth three-state transitions.
- **New slider "Covered height"** (Area, 1–100%, 1% steps, default 100%): clips along the decal normal as an additional straight cut plane combined with Max wrap angle.
- **RCS nozzles** now remain uncovered only on cockpits with `keepRcs = true` in `CockpitCover.cfg` (Mk2 yes, Mk3 no); elsewhere tiles cover them. Hatches (`Airlock`) remain uncovered everywhere.
- **Mk3 cargo bay / ramp**: in the editor, flap, bay door, and ramp tiles now attach directly to their animated transforms (without mesh colliders that would hijack clicks), moving properly when opened/closed. Dark tile backsides instead of white.
- **"tile materials ... restoring"**: identified as harmless KSP material cloning (`EditorLogic.highlightSelected` and `MaterialColorUpdater.CreateRendererList`); the material guard restores custom materials and emission textures automatically.
- Updated `build` and `flight check` log formats (`glow=...`, `emissive=...`).
- `[assembly: KSPAssembly("AblatorDecals", 1, 5)]`, Version 1.5.0; en/de localization updated.

### Geometry

- **Dedicated overlays for attached parts** (control surfaces, tailfins/winglets, air intakes, cargo bay doors, Mk3 cargo ramp, retracted landing gear): main decal tiles only the host part while each attached part gets its own deterministic exterior tile shell anchored to its own transform, independent of decal position/size/angle.
- **Main decal stops at attachment bases**: attached parts act as obstacles (tiles cut flush around their footprint), except retracted landing gear underneath which hull tiles continue.
- **Air intakes**: lip and rear exterior tiled; intake opening and front 35 cm duct walls left clear; inward-facing self-occluding faces skipped.
- Pure wings/strakes (`ModuleLiftingSurface` without control surface) do not get automatic overlays and use their own decals.
- **Cargo bay doors and Mk3 ramp** inherit Max wrap angle, Covered height, and stack cuts from the main decal in closed pose.
- **Cockpit masks (`REGION` in `CockpitCover.cfg`)**: closed contours on chart planes with smooth straight-cut edges and island flooding.
- **Pre-baked cockpit covers** (`Covers/<part>_<Hex|Square>.bin`, generated via `tools/Preview --bake-cover`), disabling fixed sliders ("Pre-made cover") while keeping finish/texture choices active.
- **Mk3 and Mk2 cockpits** redesigned to match Shuttle-style masks with rounded chin/window cutouts and round RCS cutouts (`keepRcs`).
- `SurfaceIndex.Raycast` splits long rays for full cargo-bay visibility checks.

## 1.4.0 (2026-11-16)

Following the 1.3.0 playtest. Verified offline.

### Fixed

- **Attaching parts onto tiles**: disabled tile and ring colliders whenever any non-decal part is held by the cursor (including Alt-copied parts and subassemblies) so parts attach cleanly to the hull underneath and shift outward by tile thickness.
- **Missing flaps and air intakes** in Whole part mode restored.
- **Landing gear coverage**: tiles cover the full retracted exterior shell of gear (including nacelles, doors, and skinned meshes like GearSmall), omitting only hull-facing/buried/internal wheel & strut faces.

### Added

- **Keep-out zones**: hatches (`Airlock` + 5 cm) and RCS nozzles (`rcsKeepOut` = 0.12 m) left clear (`TileSettings.KeepOut`).
- **Thickness in editor toolbar window**: "Apply to all heat shields" now sets thickness as well (single undo step; Ablator and mass update accordingly).
- **Smoothed glow fade**: `glowFadeTime` = 3 s time-damped transitions with smoothstep ramp interpolation.
- Cockpit shape support for `mk3Cockpit_Shuttle`.

### Changed

- **Removed "Span parts"**: decals cover their host part plus surface-attached flaps, intakes, and landing gear. Legacy saved value is loaded and ignored.
- **Much subtler glow ramp** and `glowEmissivity` 0.95; tile renderers excluded from `Part.temperatureRenderer` resets.
- **Default joint width 0 m** (existing saves keep their stored width).
- **Removed White tiles** (`HexWhite`, `SquareWhite`); saved White decals load as Black.
- `[assembly: KSPAssembly("AblatorDecals", 1, 4)]`, Version 1.4.0.

### Geometry

- Fixed Mk2 cargo bay tiling (stack planes on inward `top2`/`bottom2` nodes oriented outward from part center).
- Cargo bay doors (`ModuleCargoBay` animated transforms) tiled in closed pose and move with the doors in flight.
- Exact wrap-angle cut line on hull faces (snaps cleanly to sharp creases within ±20° such as Mk3 chines).
- Clean cuts around keep-out boxes, intake openings, and zero-gap seam fronts.

## 1.3.0 (2026-11-16)

Following the 1.2.0 playtest. Verified offline.

### Added

- **One heat shield per part**: new default **Whole part** coverage (Max wrap angle default 100°, clean cuts at part seams). Width/height shown only under **Limit area** (pre-1.3 saves load as Limit area).
- **Area already covered**: second decal on an occupied part highlights red with a status message; only two **Limit area** decals may share a part.
- **Decal handle ring**: hovering or opening the PAW shows an orange hex ring at the attach point; open PAW highlights the whole decal.
- Detailed gear and intake diagnostic logs.

### Changed

- Exact mesh colliders on tiles in the editor for accurate clicking (box colliders retained in flight), reliably re-enabled once cursor is empty.
- Suppresses cascade rebuilds while dragging parts.
- Slower, later yellow glow ramp and `glowHeatCapacity` = 30 kJ/m²K.
- `[assembly: KSPAssembly("AblatorDecals", 1, 3)]`, Version 1.3.0.

## 1.2.0 (2026-11-16)

Following the 1.1.0 playtest. Verified offline.

### Fixed

- **Fixed 6631 `NullReferenceException`s in `Part.SetOpacity`** in the editor by immediately unparenting destroyed hosts and rebuilding part/highlighter renderer caches.
- **Reentry artifacts**: destroyed the placeholder model on live parts instead of only hiding its renderer.

### Added

- **No decal on decal** (`attachRules = 0,1,0,0,1`); overlapping newer decals yield to older ones.
- **Parts attach on tiles cleanly** without triggering decal rebuilds and with flight collision ignored.
- **Landing gear** excluded from fuselage colliders (`gearMargin` = 0.3 m) while receiving its own retracted exterior tile shell that animates with doors/struts; parts sitting on tiles share thermal protection.
- **Air intakes and small control surfaces** supported across covered parts.
- **Cockpit shape** for Mk1 and Mk2 cockpits (`CockpitCover.cfg`).
- Editor toolbar button window for bulk editing Pattern, Tile type, and Tile size (`tools/make-app-icon.ps1`).

### Changed

- Custom yellower glow ramp (`glowRamp`); removed any ReStock dependency.
- `[assembly: KSPAssembly("AblatorDecals", 1, 2)]`, Version 1.2.0.

## 1.1.0 (2026-11-15)

Following the first 1.0 playtest. Verified offline.

### Added

- Parts attach on top of tiles without colliding in flight.
- **Control surfaces**: movable flaps split into their own body and deflect with `ModuleControlSurface` in flight.
- Wing/flap span support, **Tile type** (`Black`, `White`, `Plain ceramic`), **Unroll** ("Along the hull" vs "Seen from the front"), optional **B9PartSwitch** color swatches, and **Shuffle tiles**.

### Changed

- Reorganized PAW groups (**Tiles**, **Area**, **Fine tuning**), smaller default tile size (0.1 m), mitered crease edges (< 5 mm gap), straight cuts in unrolled mode, removed staggered squares from new choices, `[assembly: KSPAssembly("AblatorDecals", 1, 1)]`.

## 1.0.0 (2026-11-13)

Initial rewrite replacing prototype versions v1–v5. Verified offline.

### Added

- Rewritten planar rigid tile geometry (`TilePattern`, `TileBuilder`) with neighbor-clipped adaptive tiles, dark joint sheet, and beveled tops.
- Hexagons (Starship), Squares, and Staggered Squares (Shuttle) patterns with ±90° rotation, straight or whole-tile borders, and cosmetic missing tiles (0–20%).
- Position deduplication fixing runaway 180° wrap flooding.
- Multi-part stack coverage, cell atlases (`HexBlack`, `SquareBlack`, `SquareWhite`) and plain `Ceramic` texture, non-blocking worker-thread editor builds, visual thermal glow (`TileGlow`), charring, flight hosts attached to target parts, EN/DE localization, custom `placeholder.mu` icon, area-based mass/cost, and diagnostic logging.
