# AblatorDecals – Architecture (as of 1.13)

Target: KSP 1.12.5, Unity 2019.4.18f1, .NET Framework 4.8.
Reference assembly: `KSP_x64_Data\Managed\Assembly-CSharp.dll` (build 03190), decompiled with ilspycmd 11.2. All KSP APIs were checked against the decompiled sources, not guessed. The specification of the first versions is in `DESIGN*.md` (German); where it differs, the code counts. How to use the mod is described in `README.md`, menus and config fields in `REFERENCE.md`.

Sections 1 to 3 are background (Conformal Decals, KSP APIs, stock occlusion). The current state starts at section 4.

---

## 1. Conformal Decals: how it works

Sources: the GitHub repo `drewcassidy/KSP-Conformal-Decals` no longer exists. Read were the fork `Mecripp/KSP-Conformal-Decals` (as of 2020, with shader sources) and the decompiled `ConformalDecals.dll` v0.2.14.

- **Projection.** The decal part has a projector transform whose local scale `(width, height, depth)` spans a box. For each parent mesh the matrix `Ortho * (target.worldToLocal * projector.localToWorld)^-1` is computed and passed to a custom shader in a `MaterialPropertyBlock`.
- **Rendering.** CD creates no geometry. In `Camera.onPreCull` it draws the parent meshes once more with the decal material through `Graphics.DrawMesh`; the vertex shader computes `uv = _ProjectionMatrix * vertex`.
- **Clipping** in the fragment shader: `clip(uv.xyz)`, `clip(1 - uv.xyz)` and `clip(dot(_DecalNormal, normal))`. The decal ends at the part's edge by itself, because only parent geometry is drawn.
- **Part integration.** Surface attachment, editor events (`onEditorPartEvent`, `onVariantApplied`, `onEditorUndo`); in flight the decal dies with its parent; symmetry by hand through `symmetryCounterparts`; persistence through `[KSPField(isPersistant = true)]`.
- **Consequence.** CD's shaders are precompiled in a Unity asset bundle. KSP cannot compile shaders at run time, and a bundle of our own would need the Unity 2019.4.18f1 editor. AblatorDecals therefore creates real geometry and uses stock shaders.
- **Licence.** No CD code and no CD shader was taken over. The approach (own tile geometry on the hull) is independent. If CD code or shaders were ever adopted, AblatorDecals would have to become GPL v3. The choice of licence is the author's.

---

## 2. Verified KSP APIs (extract, against Assembly-CSharp.dll)

| API | Finding |
|---|---|
| `Part.thermalConvectionFlux` (double, kW) | `= ptd.convectionFlux * thermalConvergenceFactor`; `skinTemperature` is integrated with it afterwards. |
| `PartThermalData.convectionFlux`, `.finalCoeff`, `.convectionArea`, `.postShockExtTemp` | `convectionFlux = (postShockExtTemp - skinTemperature) * finalCoeff`; `finalCoeff` is proportional to `convectionArea`. At low Mach numbers the whole surface counts, at high ones only the frontal area. |
| `Part.exposedArea` (double, m²) | Frontal area in the flow direction after node occlusion (`DragCubes.ExposedArea`). |
| `Part.AddExposedThermalFlux(double kW)` | Acts on the exposed skin in the next thermal step. This is the call the stock `ModuleAblator` uses (with a negative value). |
| `Part.skinTemperature`, `skinMaxTemp`, `Part.ptd`, `Vessel.srf_velocity`, `Part.attachMode` (`AttachModes.STACK`), `Part.symMethod` (`SymmetryMethod.Mirror`) | public. |
| Physicsless parts (`PhysicsSignificance = 1`) | Stay in the thermal graph (`thermalMass = max(..., 0.1)`). |
| Ablator resource | `density = 0.001` t/unit, `hsp = 400`, `flowMode = NO_FLOW`. |
| Stock `ModuleAblator` | Flux removed `= pyrolysisLossFactor * hsp * units/s * density`; 2400 kJ per unit with stock values. |
| Events | `onEditorPartEvent`, `onVariantApplied`, `onEditorUndo/Redo`, `onEditorShipModified`, `onPartWillDie`, `onVesselWasModified`, `OnCollisionIgnoreUpdate`. |
| Textures | `GameDatabase.Instance.GetConfigNodes(string)`, `GetAllTexturesInFolder`, `GetTexture(url, asNormalMap)`. |
| Part menu | `BaseField.guiInteractable` only works for `UIPartActionToggle`; `UI_Control.controlEnabled` is stored but never read. `MonoUtilities.RefreshPartContextWindow` rebuilds all rows and so breaks off a slider drag in progress. |
| Mass, cost | `IPartMassModifier`, `IPartCostModifier` with `ModifierChangeWhen.FIXED`. |
| UI | `KSPField.groupName/groupDisplayName`, `UI_FloatEdit`, `UI_ChooseOption`, `UI_Toggle`, `MonoUtilities.RefreshPartContextWindow`, `KSP.Localization.Localizer.Format`. |
| `PartModule.OnWasCopied(PartModule, bool)` | Called on the original with the copy's module as argument. |
| `PartModule.OnCopy(PartModule)` | Called on the copy with the original's module as argument. |

Only the game itself can show which shader is found at run time (the log lines `tile shader` and `build` tell) and the order of `PartModule.FixedUpdate` and `FlightIntegrator.FixedUpdate` (irrelevant for the function: the module reads the flux of the last step, one tick late).

---

## 3. Stock occlusion

`FlightIntegrator.UpdateOcclusionConvection()` (only above Mach 1) forms a box per part from `DragCubes.WeightedCenter/WeightedSize`, projects it onto the plane across the flow and sorts the parts by `maximumDot`. The foremost part creates a shock cone; blunt parts (`invFineness >= 1`) have a detached shock with `occludeConvectionAreaMult = 0`. Every part further back gets `convectionAreaMultiplier *= 1 - overlap + overlap * occludeMult`.

So a stock heat shield does not protect because it is called one, but because it is a flat, wide part with a drag cube right at the front; it takes the full convection itself and works it off through `ModuleAblator`. AblatorDecals does not use this: the decal has no drag cube (`DRAG_CUBE { none = True }`, `maximum_drag = 0`) and shades no other parts. It only takes convection heat off the parts it lies on (section 5.1).

---

## 4. Files and responsibilities

```
src/AblatorDecals/
  AblatorDecals.csproj         net48, references the KSP DLLs (property KSPDir); the build copies the DLL to GameData and GameData into the KSP installation
  ModuleAblativeDecal.cs       PartModule: fields, target parts, hull triangles, build control, hosts, colliders, heat, glow, weathering, mass/cost, logs
  TileEditing.cs               the module's editing side: apply a setting, locks (CanEdit), the short right-click menu
  ModuleAblativeDecalFinish.cs tile type as a module of its own (B9PartSwitch allows one switcher per module)
  BellyPlan.cs                 Auto-tile: which parts get a shield, where and facing which way
  PartPredictor.cs             what "Auto" means per host part: hull form, RCC border; recognises wings, control surfaces, cargo bays, round tanks
  TileHost.cs                  GameObject with mesh and materials on one body, streak overlays; AblativeDecalTilesMarker
  SurfaceIndex.cs              spatial index of hull triangles (Closest, Raycast, smoothed normals), smooth revolved hull, wrap limit
  CellMap.cs                   flat hash table from grid cells to entries, used by SurfaceIndex and the fill check of TileBuilder
  TilePattern.cs               tile lattice (Hex, Square, Brick): basis vectors, neighbour steps, edges
  TileBuilder.cs               flood fill, adaptive cells, mesh, UVs, bins, RCC border, windows, accessories, capsule rings, collider prisms; API (TileSettings, PartTiles, TileResult)
  WingEdges.cs                 TileBuilder: edges of wings, tiled from the hull's own triangles
  Noses.cs                     TileBuilder: pointed ends of whole parts
  CockpitEdgeBuilder.cs        helpers for the RCC strips and shells of the cockpits
  CoverMesh.cs                 read, write and place pre-made cockpit covers, check that one fits the hull
  ColliderHull.cs              convex prisms from tile outlines
  CharStreaks.cs               procedural streak textures
  ReentryWeathering.cs         weathering curves (ablator used, time spent hot)
  ShieldMath.cs                coverage share, ablator capacity, use and unit conversion
  TileGlow.cs                  tile surface temperature and how the glow depends on direction
  GlowSheet.cs                 direction the shield faces at every vertex, for the smooth fade of the glow
  GlowBloom.cs                 halo of the hot tiles on the flight camera
  FireflyEnvelope.cs           envelope meshes for the reentry effects of the mod Firefly
  DecalWindow.cs               tile window: frame, shield selection, scope, undo
  AutoTilePanel.cs, TilePanel.cs, PresetPanel.cs   its three tabs
  Presets.cs                   ranges and defaults of all settings (TileOption), presets (TilePreset) and their files (PresetStore)
  UiSkin.cs                    styles and drawing helpers of the window
GameData/AblatorDecals/
  AblatorDecals.version        version for KSP-AVC and CKAN
  Plugins/AblatorDecals.dll
  Parts/ablativeDecal.cfg      part (modules, ablator resource, drag cube none, placeholder model)
  Assets/placeholder.mu        icon model of our own with a small box collider, made by tools/make-placeholder-mu.ps1
  CockpitCover.cfg             planes, regions and rings per cockpit or capsule (ABLATORDECAL_COVER)
  Covers/                      pre-made covers <part or ReStock model>_<Hex|Square>[_Classic].bin: three cockpits, four capsules
  WindowKeepOuts.cfg           windows and hatches per part (ABLATORDECAL_WINDOWS)
  Textures/                    atlases with _MET/_NRM, Rcc* (RCC border, RccGlow: its glow), Textures.cfg
  Patches/                     optional ModuleManager patches (B9PartSwitch, CTT, Deadly Reentry, FAR, SurfaceAttach, VAB Organizer)
  Icons/, Localization/        button icon; en-us.cfg, de-de.cfg (same keys)
GameData/AblatorDecalsTest/    TestTweaks.cfg, for testing only, not part of the mod
optional/AblatorDecals_VisualOnly/   patch for the visual-only variant, not active until copied into GameData
tests/SelfCheck/               console self-test of the pure code
tools/                         Preview/ (offline preview: Program.cs, Matrix.cs, Addon.cs, Decide.cs, MuReader.cs), make-*.ps1 (textures, icon, placeholder), package-release.ps1
```

`TilePattern`, `TileBuilder` (with `WingEdges.cs` and `Noses.cs`), `SurfaceIndex`, `CockpitEdgeBuilder`, `CoverMesh`, `ColliderHull`, `CharStreaks`, `ReentryWeathering`, `ShieldMath`, `TileGlow` and `Presets.cs` are pure code. They use managed Unity types only, so that they run outside Unity (self-test, preview): nothing with a native side such as `Mesh`, `Debug.Log` or `Time`. `PartPredictor`, `BellyPlan.cs` and `ColliderHull` keep their KSP-bound parts behind `#if !ABLATORDECALS_PURE`.

## 5. Data flow

```
Target parts  ->  hull triangles  ->  SurfaceIndex  ->  TileBuilder  ->  TileHost per body  ->  heat / glow
(main thread)     (main thread)       (worker)          (worker)         (main thread)          (FixedUpdate)
```

1. **Target parts** (`TargetParts`): the parent plus the control surfaces and intakes glued to it, also flaps on flaps, a stacked shielded docking port or an intake that ends the stack (`Capping`), and fixed solar panels (`FixedPanel`). Only parts without a decal of their own. What counts is the hull a glued part really touches (`Seat`), not only the part tree: landing gear moved with the offset tool can be a child of the fuselage and hang under the wing. `FindSeat` keeps the parent if it lies within 25 cm and otherwise takes the nearest hull within 1 m along the attach direction, so exactly one shield tiles each glued part. Landing gear is added separately (`GearInFootprint`, retracted pose). The old field `spanParts` only remains for old saves.
2. **Hull triangles** (`Collect`): all visible `MeshFilter`s of the target parts with a readable mesh, without shaders named `DepthMask`, `Particles`, `Transparent`, `Translucent`, `Waterfall`, `FX`, and without engine nozzles. Positions are in the decal part's space. Every triangle belongs to a **body** (`Body`): the fixed part, a rudder flap (neutral position), a cargo bay door (closed) or a piece of landing gear. The result is cached as long as target parts and position stay the same.
3. **Cockpit shape.** If the parent is listed in `CockpitCover.cfg` and not rescaled (`Rescaled`), the planes and regions there trim the cover. If a matching `.bin` exists, no tile is missing and the file fits the loaded hull (`Premade`, `CoverMesh.Fits`), the finished mesh is used instead of a build. The covers of the three cockpits ignore tile size, angle, joint, thickness and height, so `CanEdit` locks these settings (`FixedSizes`). Capsule covers are only used at the default sizes (`BakedSizes`); otherwise the same rings are built in place (section 6.6).
4. **`SurfaceIndex`** is built anew for every build (its internal state is not thread-safe). Its grid of cells (`CellMap`) is only made at the first query. On straight round hulls `BuildSmoothHull` replaces the mesh by a smooth revolved hull. With hull form Auto, `PartPredictor.Shape` measures the hull to decide this, never by part name.
5. **`TileBuilder.Build`**:
   - *Flood fill*: breadth-first over the tile lattice from the point under the decal. It ends where there is no surface, at too sharp a bend, at the wrap limit and at keep-outs (windows, hatches, RCS). A candidate tile is dropped if one lies too close on the same side already; this prevents running round closed hulls forever. It stops at `MaxTiles`.
   - *Adaptive cells*: every tile stays flat and rigid, its outline is cut from the actual neighbour positions.
   - *Mesh per tile*: top, bevel, side walls where needed, dark joint sheet, underside. Submesh order: bins, joint, back, carbon bins, in flight then the glow (bins and joint once more, see 5.2).
   - *Bins*: tiles are grouped per body by normal (`BinAngleDeg`, `MaxBins`), then every tile goes to the nearest group, or the soot would have ragged borders on round hulls. A bin is a submesh with its own material. Heat intake, soot and the glow of the RCC depend on how a bin faces the flow. The glow of the tiles is made per vertex (5.2).
   - *Colliders*: convex prisms over patches of tiles (`ColliderPatchSize`, `ColliderHull`).
   - *Overlays*: glued parts, flaps, doors and gear are obstacles for the main cover and get a build of their own with their own settings (`OverlaySettings`).
   - The special shapes (wings, noses, round tanks, RCC, windows, accessories) are described in section 6.
6. **`TileHost` per body** takes the mesh, with one material per bin (a copy of the template) and one each for joint and underside.
7. **Heat** (5.1) and **glow** (5.2) read the normals and areas of the bins.

If no surface is found under the decal: a flat stand-in in the editor, no tiles in flight.

### 5.1 Heat (FixedUpdate, flight only, only with a parent)

Per target part `p`: `frontal_p = Σ bin area · max(0, n · v̂)` over all hosts of this part, `raw_p = frontal_p / p.exposedArea`. All decals of the same vessel on `p` are added up; `ShieldMath.Coverage` caps the sum at 100 %. `Q_p = coverage_p · efficiency · max(0, p.thermalConvectionFlux)` as soon as `p.skinTemperature > ablationTempThresh`. Parts that sit on the tiles and stay behind the shield (`Sheltered`) get the share of the part they sit on. The ablator pool is shared (`ShieldMath.Absorb`); if it runs short, all parts get the same fraction. The heat is removed with `p.AddExposedThermalFlux(-Q_p)`.

One unit of ablator takes `pyrolysisLossFactor · hsp · density · ablatorEfficiency` (kJ), about 16 000 kJ. The amount in the editor is `coveredArea · thickness · unitsPerCubicMeter · capacityPercent` (`ShieldMath.Capacity`), also for a pre-made cover whose mesh does not show the thickness. A craft launched before its first build was done holds no area yet and the part's default of 7.5 units; flight then fills the shield once, when its first tiles arrive (`ShieldMath.Unsized`, only in `PreLaunch`). Since 1.13 a shield holds 150 instead of 1000 units per m³ and `ablatorEfficiency` makes up for it: same protection, less mass. `ConvertAblator` converts older craft once; the saved `ablatorDensity` tells which density an amount belongs to (`ShieldMath.UnitScale`).

In flight the amount only changes through use and EVA repair. With tile loss switched on, up to 25 % of the tiles come off in steps of 5 % (`battleLoss`) once less than 30 % ablator is left or the skin passes 85 % of its temperature limit.

`FixedUpdate` runs all of this (`FlightTick`) inside a try/catch: an exception switches the heating off for this shield and is logged once. In the visual-only variant (`visualOnly`) nothing is absorbed; a virtual ablator pool (`visualUsed`) runs along and drives the charring.

### 5.2 Glow and weathering (visual only)

The whole vessel shares one surface temperature (`VesselGlow`). `TileGlow` integrates `C·dT/dt = h·f·(T_ext − T) − ε·σ·(T⁴ − T_skin⁴) − k·(T − T_skin)` linearised-implicit (stable for any `dt`), with area-weighted means over all bins and `h = ptd.finalCoeff / ptd.convectionArea`. KSP counts a part behind another one as shaded and gives it `h = 0`, on a long craft at a high angle of attack that is many belly parts (the StarLancer's delta wings, for example). `TileGlow.ShipFilm` therefore takes `h` from the parts that are heated (mean weighted by their flux) and only the share facing the flow from all tiles. A craft whose parts are all heated alike gets the plain mean. The ablator still works with each part's own flux. Tiles that lose heat follow four times as fast (`CoolShare`), as only the thin glowing skin of a real tile cools. Without air, film coefficient and shock temperature are ignored, because KSP keeps their last values; after more than 60 s without an update the calculation starts again from the skin temperature. `ShownTemp` turns that into one temperature on display for the vessel, and `glowRamp` into one colour. The shield shows the share of it that `FacingShare(n·v)` gives: all of it from about 17° towards the flow, so the whole underside is equally bright at any temperature, then a soft fade over the flanks, nothing on top (until 1.12 each bin had its own temperature by its angle, which left visible steps, and with a hot craft the top glowed as well). `v` is the direction the vessel was last heated from (`VesselGlow.Flow`, in the root part's space), so a craft that turns while it cools does not light up another side.

Tiles and joints glow through one more submesh of the tile mesh (`TileHost.SetTileGlow`), which adds light with Unity's own shader `Hidden/Internal-Colored`: the colour (`glowRamp` × `glowFlatColor`) sits in the material, the share in the vertices' alpha. `n` comes from `GlowSheet.Normals`, computed in the build job: the directions of the tiles around a vertex, blended by distance. So the fade is smooth across tiles, bevels and joints. One colour per bin, as up to 1.12, showed ragged steps on round hulls, with fine bins too, and every bin more costs a draw call. The submesh has a material, and with it a draw call, only while it glows. The vertices are coloured anew when the flow has turned by 1.4°, at most about 60 000 per physics frame. The submesh is drawn at the end of the opaque queue, below the soot streaks (see `StreakQueue` for the reason). The RCC keeps one colour per bin, in whichever property its shader has (`_EmissiveColor`, `_EmissionColor` or `_TemperatureColor`), because its glow texture carries the panel lines.

`GlowBloom` sits on the flight camera and draws only the glowing tiles a second time, with the rest of the vessel in black, blurs that picture and adds it to the screen. It uses KSP's own shaders and does nothing while nothing glows. The list of what to draw is renewed four times a second, the distance of the halo behind the vessel every frame, or it would lag a turning camera. In flight the tile renderers are on the EVA layer (`LitLayer`): KSP lights the default layer with an orange lamp during reentry effects, which would drown the tiles' own glow.

Weathering (`ApplyChar`) mixes the slider with what the shield went through and tints every bin material. `ReentryWeathering` takes the larger of two amounts. One follows the ablator used, mostly that of the whole vessel. The other follows the time spent hot (`heatSeen`, summed up per shield over all reentries): `HeatStep` starts to count at 600 K and counts fully from 1000 K, `HeatAmount` is `0.75 · (1 − e^(−heatSeen))` with 60 s of full heat as unit. Both are multiplied by a direction factor, so the lee side stays clean. `CharField` holds the vessel-wide values.

The streaks are two translucent meshes over the tiles (`AblativeDecalStreaks`, `AblativeDecalCrossStreaks`). Their direction is the heat-weighted airflow, saved per decal as `charFlow` in the space of its part. The older field `charFlowDir` was in the root part's space and is no longer read. Both blend like glass but are drawn at the end of the opaque queue (2499 and 2500). With Scatterer's temporal anti-aliasing the camera shifts by up to half a pixel in a cycle of 8 frames, for opaque things only. Drawn as transparent, without that shift, the layers a few millimetres above the tiles failed the depth test in some of the frames and the streaks blinked.

### 5.3 Diagnostic log lines (for tests in the game)

- `[AblatorDecals] build <scene> <part> parts=[...] onSurface=... tiles=... partial=... bins=... colliders=... covered=...m2 time=...ms (core ...ms) texture=... shader=... glow=... emissive=...` at every (re)build, in the editor at most once a second. `colliders=0` in the editor: flight colliders are not built there.
- `[AblatorDecals] flight check <part> on <target part>: visible= enabled= layer= vertices= bins= texture= shader= glow=` shortly after physics starts, per host.
- `[AblatorDecals] pre-made cover <file>: ...` when a cover is first loaded, `keep-out: rcs= hatches= windows=` for the keep-outs.
- `[AblatorDecals] reentry summary ...` after heating (10 s without absorption), `[AblatorDecals] aero ...` from the button in the flight menu.
- With `logInterval > 0`: a thermal line at that interval.
- Warnings: texture not found, no usable surface, `maxTiles` reached, mesh not readable, materials changed by another mod.

### 5.4 Other mods: FAR and Firefly

FAR voxelises every part that has a `GeometryPartModule`. A decal without a mesh of its own upset this for the whole vessel, which then got neither lift nor drag (issue #2). There are three safeguards:

- `Patches/FAR.cfg` removes FAR's modules from the decal and leaves tiles, streaks, tile colliders and Firefly envelopes on all other parts out of the voxel shape through `ignoreTransform`. Both run in `:FINAL`, so that modules added later by another mod are caught too.
- `placeholder.mu` contains a small box collider.
- If `GeometryPartModule` is still on the decal, `SetupVisuals` adds a 1 cm mesh with a disabled renderer.

FAR also removes `ModuleCargoBay`; the values the decal needs from it are saved in `:FIRST` as `ablatorBayModule` and `ablatorBayClosed` (`PartPredictor.CargoBay`).

Firefly draws every mesh of a part a second time, slightly enlarged, which left hard patches on tiled hulls. It prefers meshes named `atmofx_envelope`: `FireflyEnvelope.Add` provides the hull itself, lifted to half the tile height. `Deepen` enlarges the depth range of its shadow camera, because inclined surfaces otherwise shadowed themselves at random. Firefly draws a triangle of its shock front whole or not at all, by the shadow at its first corner, and a wing panel has only two: `Cut` halves triangles until no edge is longer than 0.6 m, so only the shadowed corner itself stays dark. It does so on flat undersides only (face normal within about 25° of the belly direction, no curvature). Faces along the airstream give off plasma trails, one per corner whatever its size: cut into pieces, the sides of a hull turned into a glaring, ragged band. The other large faces stay whole and start with the corner that lies free (`FreeCorner`).

The envelope takes no part in Firefly's glow pass: a `MaterialPropertyBlock` on its renderer sets `_GlowMultiplier` to 0. Lying under the tiles is not enough to hide that glow. Scatterer's temporal anti-aliasing shifts the camera by up to half a pixel in a cycle of 8 frames, and Firefly draws without the shift. On an inclined face 40 m away that amounts to centimetres of depth, so whole wings flashed orange for single frames. The envelope lies on layer 1, which KSP leaves out of its highlighting; otherwise a mouse-over would overwrite the property block.

## 6. Tile geometry: the special cases

The flood fill alone covers flat and gently curved hulls. The cases below have rules of their own. Shapes are always recognised by measuring the hull, never by part name; only the cockpits and capsules in `CockpitCover.cfg` and the windows in `WindowKeepOuts.cfg` are listed.

### 6.1 Wrap limit

`SurfaceIndex.SplitAtWrap` ends the cover on the exact line where the hull turns away by the max wrap angle and splits the hull triangles there; whole triangles left spikes and steps. On whole tanks, cones and noses the angle is measured round the part's axis (`TileSettings.WrapAxis`, `Around`), so a taper does not shift the limit. Wings, overlays and cockpit covers use the plain normals.

**Covered height** (`HeightCut`) is one straight plane across the decal normal. A wing's deck falls towards its trailing edge, so below 100 % the plane ran through it and left a bare wedge. `TileBuilder.WholeDeck` lowers the plane until the deck facing the shield is whole; this applies to wings, fins and flaps lying flat. Hulls and fins seen on their edge keep the plain cut.

### 6.2 Wing edges (`WingEdges.cs`)

The faces of a wing's edge are too narrow for the lattice. `FindEdges` separates the broad deck, at least 2.2 tiles wide, from the edge faces. These are tiled from the hull's own triangles: the crease to the deck is divided evenly, planes across it cut the edge into slices, and each slice is laid with flat tiles (`FindRims`, `EdgeTiles`, `LayTiles`). Pointed ends of the deck are tiled together with the edge (`SplitTips`).

Three rules keep unsuitable faces out. Walls inside a wing, between two of the bodies it is made of, are ignored (`Inner`). Sliver triangles that only close the mesh have a normal by chance; `LinkSides` lets them go with the faces beside them. A wide face that stands steeply to the main deck (dot product of the normals below 0.6) is a wall and no deck, for example the one behind the rudder of the shuttle fin. The face the decal sits on is never a wall (a winglet modelled in one piece with its wing).

### 6.3 Pointed noses (`Noses.cs`)

At the pointed end of a nose cone the lattice runs out of girth, and its rigid tiles would stand off the hull. `FindNoses` finds such ends on whole parts where nothing is stacked; blunt ends (radius above 2.1 tiles, measured one tile behind the front) are left to the flood fill. `EmitNoses` then lays a layout of its own from the tip down. With hexagons this is a small dome of tiles, then bands with a tile count of their own. With squares it is an octagon, eight trapezoids and staggered rings.

The nose is always tiled all round, whatever the wrap limit. The flooded cover is cut straight at the seam behind it, and an RCC border ends there too, so the nose looks the same with and without RCC.

### 6.4 Round tanks and stack joints

Small ball or capsule tanks hung on a hull (`PartTraits.RoundTank`: a tank without stack nodes) are curved too tightly in both directions for rigid tiles. They get the closed skin otherwise used for landing gear, with the pattern in the texture only. So does an airbrake with the decal placed directly on it (`FrameSkin`): its plate is full of ribs and slots. `PartPredictor.DropStruts` leaves struts and bands bare. The closed shield of a docking port (`dockingPort1`) is a dome: its skin is laid out from the crown, arc length along every meridian (`dome` in `RunSkin`), where the flat projection used otherwise stretched the tiles at the rim (SelfCheck `DomeChecks`).

Where the next part of a stack is slimmer or stands at a slight angle, the bare end faces showed as a light line between two shields. The builder gets that part's hull near the joint (`StackHull`, `AtJoint`), and `EmitApron` runs the tile wall on down to it, 15 cm at most.

### 6.5 RCC border

`PrepareCarbonBorder` looks for the free edges of the cover, chains them and lays a strip with submeshes of its own along them.

- **Which edge is free:** `CollectNeighbors` supplies the hulls of neighbouring parts. On tanks and fuselages `AbutsNeighbor` ends the border along a joint, where the next part follows; where the cover ends in the middle of the hull (`EndsOnHull`: height cut, wrap limit) nothing ends it: the border lies inside the cover and runs on through a wing that sits on the line. On wings `AcrossEdge` judges at mid thickness: another part ends the RCC only where it stands across the edge or the edge is buried in it, as with a rudder pushed deep into a wing. A tank that merely touches the deck does not. The part's own rudder is the wing going on, also behind an open hinge gap.
- **Which faces are bevels:** on wings every face that leans more than 24° from the decal's normal is RCC all over. `KnifeBevels` adds flatter ones, from 12°, where the narrow bevels of both sides meet at a sharp edge (not a bit at the end of a longer bevel), and any facet with bevels on all three sides. Lowering the 24° for all wings instead tore the strip open on others.
- **Corners beside another part:** where the bevel runs into a corner and a neighbour hides part of it (foot of a shuttle's fin, kink between two wing panels), a last piece shorter than the strip is wide takes the answer of the rest (`SplitAlong`), the strip on the deck runs on past the corner, and the small facets that close the corner become RCC as a whole. Without this the corner broke up into slivers of RCC, tiles and gaps. `OffStrip` tells the tiles of the end face that no strip lies on their side, so they reach right up to the RCC (SelfCheck `V113WingCornerCheck`).
- **Clean chains:** `JoinBorders` removes stretches that hull panels lying over one another produce twice, and joins ends up to 10 cm apart. `Mitres` cuts the corners of the cover as mitres. A piece of wing edge shorter than three strip widths between two other parts is no leading edge and gets tiles (`Stub`).
- **Joint to the tiles:** tiles are cut in a straight line at the strip. Where the strip stops or bends away (all along on wings, elsewhere near `bandEnds`), `PastStrip` moves the cut outward until no hull is bared. `TuckEdges` runs the tile and its dark joint sheet on under the RCC plate, so no dark line is left along the strip.
- **Shading:** the strip's normals are averaged with corner-angle weights and smoothed over the hull (`SurfaceIndex.SmoothAt`), so the strip looks round and not faceted.

### 6.6 Cockpits and capsules

The cockpits are flooded and trimmed by planes and regions. Capsules have a `RINGS` node instead (`RingLayout`): `RingHull` rebuilds the outer wall without wells, handles and seams, and `SeedRings` lays whole rings of tiles that get smaller towards the top like the cone. `NozzleBoxes` puts one box round two RCS nozzles that sit side by side. `tools/Preview --bake-cover` writes the results to `Covers/`.

### 6.7 Windows, hatches and hidden faces

Keep-outs are boxes, balls (round windows) or drawn outlines (`KeepOutLoops`, enclosed by a `LoopBox` for the coarse test). `KeepOutHalves` cuts the tiles near a box straight along its face. Where a row of windows runs along the flank and nothing above it is covered, `CutAtWindowRow` ends the whole cover in a straight line below the row; for single windows this happens only with the RCC border. `Stitch` adds the corners of a cut-out to the neighbouring pieces too, else the welded RCC shell had slits, for example round the nozzles of the Mk2 cockpit.

`Enclosed` finds faces that look into another part and need no tiles. On attached parts this is decided per triangle, and a triangle counts as hidden only if no point of it shows. Judged by its middle alone, the root of a canard stayed bare beside the nose.

### 6.8 Accessories

The tiles, the RCC and the joint sheet are laid as if no accessory stood there. `TileBuilder.Feet` then finds where an accessory (`TileSettings.Addons`) covers the tile tops and puts a 16-sided prism (`Foot`) round each such spot. `CutOut` saws these prisms out of the finished mesh, puts walls on the cut edges and lays a dark bed on the hull. That way it also works for pre-made covers. Something that only passes through the tiles, such as a mast, gets no foot. The area under an accessory still counts as covered.

`LiftOntoTiles` moves accessories attached later up onto the tiles. Flat stickers are put back onto the hull when the shield is removed (`DropLifted`). `GearChanged` triggers a rebuild when accessories or gear change.

## 7. Auto-tile (`BellyPlan`)

`BellyPlan` decides which parts get a shield and where; `Attach` then attaches ordinary decal parts, as if placed by hand, in one undo step.

- **Direction** (`BellyDirection.FromGear`): the belly of a listed cockpit, turned round if the landing gear points the other way. Without such a cockpit the gear decides (at least two wheels), then, on an upright rocket, the front side of the root part, else down. The user can choose hangar floor or reverse instead.
- **Parts:** `StageParts` stays within the stage of the cockpit, up to the decouplers. `Candidate` leaves out engines, decouplers, fairings, launch clamps, robotics, seats, thin girders and small glued parts.
- **Seat of the shield** (`Anchor`): a 7 x 7 grid of rays from the protected side hits the part's colliders; the hit that faces the direction best and lies near the middle wins. If none hits, a 25 x 25 grid looks again, as a wing under another one may show only a narrow lip. `Hidden` rejects points covered by other hulls. On fins that lean more than 30° the shield lies flat on their lower side.
- **Fins below the belly:** vertical fins (`Upright`) are skipped, unless they lie clearly below the hull they stand on (`Hangs`). There both sides are in the hot flow, so the shield goes on the outer side and `Fit` sets its max wrap to 180°.
- **Symmetry** (`Mirror`): if only one of two mirrored parts was found, the other gets the mirrored spot, so both sides are always treated alike.
- **Glued parts** are normally tiled along with their host (`Seat`, `Seated`). If the host gets no shield, they get one of their own.

## 8. Editor user interface

`DecalWindow` is one class in four files (frame, Auto-tile, Edit, Presets). `TileOption` in `Presets.cs` defines key, section, range, step and default of every setting once, for sliders, reset and presets. Setting changes from the window go through `EditTile` in `TileEditing.cs`; `CanEdit` tells whether a setting has any effect on this shield, and the window locks it otherwise.

`ConfigureQuickMenu` hides most of the module's fields from the right-click menu; `UpdatePaw` shows and hides the remaining rows. Personal presets and the window state are small `.cfg` files under `PluginData/AblatorDecals` in the KSP folder (`PresetStore`).

## 9. Threading

Editor and flight build asynchronously, so that sliders do not stutter and lost tiles cause no hitch in flight:

- On the main thread (`MakeJob`): copy the settings into a `TileSettings`, collect target parts and hull triangles, resolve the texture. The `BuildJob` then holds plain data only.
- On a worker (`ThreadPool.QueueUserWorkItem`, `Work`): `SurfaceIndex` and `TileBuilder.Build`, without Unity objects and without logging. Exceptions are stored in the job and logged on the main thread. Pre-made covers are shared between jobs and only read (`CoverMesh.Transform` copies what changes).
- The result is stored under a lock (`gate`) and taken over in the next `Update` (`Receive`, `Apply`), in the editor spread over several frames (see below). The click prisms of the flight are made on the main thread (`AddCollider`).
- **Editor:** every shield builds on its own; at most 6 builds run at a time, on small PCs one less than there are cores (`BuildSlots`, `SlotsFor`; with 16 or 31 at a time they held each other up in the allocator). Slider changes are merged, at least 0.1 s apart (`rebuildPending`, `nextRebuild`). Events with immediate effect (attach, detach, move) set `rebuildNow`. While another part hangs on the mouse, no new build starts, except for a shield that changed during its own build.
- **Editor, main thread:** new jobs and finished tiles of all shields share about 8 ms per frame (`MyTurn`), what is left waits for the next one. The shield last edited by hand and its symmetry counterparts (`Touched`) wait neither for a slot nor for frame time. `Prepared` makes the meshes a few per frame and cooks their click colliders on a thread (`Physics.BakeMesh`); the old tiles stay until all is there. `DropMeshes` waits for that thread before it destroys anything.
- **Flight:** in `OnStartFinished` the first build starts. The vessel in focus waits for its tiles as long as it is still on rails, so it never appears bare. All other vessels, and later rebuilds (tiles lost or repaired, target parts changed), get their tiles when they are ready.

## 10. Lifetime of the GameObjects

- **Part model.** `Assets/placeholder.mu` serves as icon and gives the part a small collider (section 5.4). On the live part `SetupVisuals` removes its renderers and `MeshFilter`s with `DestroyImmediate` and switches the colliders off. It is a model of our own because ReStock and similar mods remove stock models.
- **`decalRoot`** (`AblativeDecalRoot`): child of the decal part's `model`, with the part's space as local space.
- **Editor hosts** hang under `decalRoot`, those of flaps, doors and gear on the respective transform. They are pooled and reused (only the mesh is replaced). The tile mesh itself can be clicked (`SetMeshCollider`), except on flaps, doors and gear. While another part hangs on the mouse, the colliders are off.
- **Flight hosts** hang on the transform of the body they belong to and move with flaps and doors. They are torn down and created anew at every rebuild.
- **Drag and shadows.** Hosts carry the tag `Drag_Hidden`, so KSP leaves them out when it renders drag cubes, and they cast no shadows of their own.
- **Flight colliders** (`RebuildColliders`, decided 2026-12-24): only there to be clicked. Convex prisms (`ColliderHull`) as triggers on layer 1 (`ClickLayer`), which KSP's mouse sees (`Part.layerMask`) and its hatch checks do not. As solid colliders they carried a Kerbal in the air beside a swept edge, blocked hatches, took a crash in place of the hull (KSP counts hits on `part.collider` only), and KSP's `CollisionManager` compares all colliders of a vessel in pairs: 1550 on the Dynawing took 66 ms per round, the 285 left take 4 ms. The hull 2.5 cm below is solid as ever. Patches of 3 m (`colliderPatchSize`), at most 64 per shield, and of these only the largest that make up 80 % of the area. None on gear and inward faces of doors, none in the editor or the visual-only version. Known limit: near the rim of a shield a right click in flight opens the menu of the hull part below.
- **Marker.** Every host GameObject and `decalRoot` carry an `AblativeDecalTilesMarker` with a non-serialised owner field. When a part is cloned, `Start()` of the copy finds no owner and destroys it. This prevents ghost copies.
- **Clean-up.** The module's `OnDestroy` unsubscribes all events (every `Add` has a `Remove`) and destroys hosts, colliders, `decalRoot` and the material templates with their flat textures. `TileHost.Destroy` takes the GameObject out of the hierarchy at once, unless the scene is being unloaded (`Part.FindModelComponents` collects inactive objects too; otherwise `Part.SetOpacity` throws NREs). After creating or destroying renderers, `TileHost.ResetRendererCaches` resets KSP's renderer caches.
- **Materials.** One instance per host and bin, made from a template. `shader = PBR` picks `TU/Metallic`, `Resurfaced/Standard`, Unity `Standard` or `KSP/Emissive/Specular`, whichever is installed. A guard (`GuardMaterials`) checks once a second that materials and textures are still our own and restores them otherwise.

## 11. Lessons learnt

From `DESIGN.md` 4.1 plus findings of the code reviews:

1. `MaterialColorUpdater` (part glow) calls `renderer.materials` for all renderers under `model` and so **clones** their materials. Always set textures and colours on our own material instances and check them with the guard.
2. `UI_FloatEdit` ignores `guiFormat/guiUnits`; `sigFigs` and `unit` belong in the attribute.
3. `KSPField` cannot parse a `Color`; the config colours are `Vector3`.
4. `node_attach` points into the parent. The outward normal is therefore `shieldNormal = 0, -1, 0`.
5. `onEditorShipModified` fires on every click. A rebuild happens only if the target parts have changed. The module also fires the event itself when the ablator amount changes (mass and cost), so it must not rebuild on its own event.
6. Never rebuild the part menu during a slider drag: `MonoUtilities.RefreshPartContextWindow` only when rows appear or disappear (`UpdatePaw`). A row without effect is hidden, not greyed out, because `UI_Control.controlEnabled` does nothing in KSP.
7. Meshes above 65 000 vertices need `IndexFormat.UInt32` (`TileHost` sets it).
8. ReStock removes stock models; hence our own `placeholder.mu`.
9. KSP builds the list of highlight renderers (`part.HighlightRenderer`, `Part.CreateRendererLists`) once and shares the cached list with `FindModelRenderersCached`. When hosts come or go under `model`, destroyed renderers stay in the list. `TileHost.ResetRendererCaches` resets both caches and rebuilds the list.
10. For the same reason there is a host pool in the editor: a rebuild replaces only the mesh, not the GameObject and the renderer.
11. On detaching in the editor, `EditorLogic.detachPart` sets `part.parent` to null before `PartDetached` fires. Whoever needs the old host part uses `lastTargets` (`NotifyNearbyCarbon`).
12. Cloning parts also creates copies of the host GameObjects (see marker).
13. The mirrored pattern angle cannot be set while a part is being copied: a decal that rides along on a mirrored wing becomes a symmetry counterpart only afterwards. `OnCopy` therefore just remembers the original (`mirrorOf`), and the next `Update` sets the angle. Up to 1.12 this was done in `OnWasCopied`.
14. Running round closed hulls: without the position check the flood fill never ends at `MaxWrap = 180` (v5: 40 000 tiles on 30 m²). There is a regression test in the self-test.
15. A resource unit is also a mass. Up to 1.12 a shield held 1000 units (= kg) per m³, so protection could not be changed without changing the weight. `ablatorEfficiency` separates the two.
16. The game's Mono keeps float expressions as doubles until they are stored, .NET rounds after every step. `float best = k * s; … if (best > k * s)` is therefore never true in SelfCheck or Preview without a find, but can be true in the game: `FillSeams` laid up to 290 tiles on one spot of a wing that way (seen as a single white tile once the translucent soot layer lay on it 290 times). Remember a find in a variable of its own, never by comparing with the start value. The same goes for ties: a tolerance finer than the value's float resolution (`Claim` compared squared lattice distances of 35 m² within 1e-6) lets rounding decide row by row; it missed some ties under .NET too, but only the game tore a visible hole. Use a relative one (`x * 1.000002f`).

## 12. Test tools

- **`tests/SelfCheck`**: `dotnet run --project tests/SelfCheck -c Release`, ends with `SelfCheck OK`. The argument `parallel` starts every check in a process of its own on half the cores, `only <Method>` runs a single one. It checks maths, tile lattice, geometry core, cover files, collider prisms, presets, weathering, glow, and performance (`V113SpeedChecks`: `CellMap` against a dictionary of lists, rounded wing edges laid in under 10 s, no flight colliders in the editor). It does not check anything that needs Unity objects (module, hosts, materials, events), and it runs under .NET, which rounds differently from the game's Mono (lesson 16): before a release, load `SelfCheck.exe` in the game from a test plugin (`Assembly.LoadFrom`) and call the check methods there as well. `V113SpeedChecks` fails there: its 10 s limit is meant for .NET, the same wing takes about 16 s in the game on its own (on the background thread) and far longer next to other checks.
- **`tools/Preview`**: offline preview. `dotnet run --project tools/Preview -- <craft> <outDir> [key=value ...]` loads a `.craft` and the real `.mu` models from `GameData`, runs the same `TileBuilder` and renders every decal as PNG. In-game lighting, glow and changes by other mods cannot be seen. All keys are in the header comment of `tools/Preview/Program.cs`. The part files alone do not show what the module hands over in the game: `job=<file>` builds a decal from the input dumped there, and `jobs=<folder>` lists where that input differs from what this tool sets itself. `TileSettings.Wing` was once set here and in SelfCheck but not by the module, so every wing looked right offline and had holes along its edges in the game; SelfCheck `V113ModuleSetsAllCheck` now fails if the module leaves out a setting. Further modes:
  - `--stack` (vertical stack), `--bake-cover` (create cockpit covers), `--scan-windows` (window boxes), `--mask`, `--streaks`, `--mudump`;
  - `Matrix.cs`: `--batch` (many cases in one process), `--scene` (any arrangement of parts), `--scene-craft` (the same as a craft file for the game);
  - `Addon.cs`: with `addon=1` it shows accessories and their cut-outs;
  - `Decide.cs`: `--decide` lists what Auto decides on every part;
  - `hash=1` prints a checksum of every result, to prove that a change for speed changed nothing; `colliders=1` measures how far the collider prisms stand off the visible tiles.
- **`tools/package-release.ps1`** builds the release ZIP including `optional/` and stops if `AblatorDecals.version`, csproj and DLL do not have the same version or required files are missing.
- **Log lines** (section 5.3) are the feedback from the game.

## 13. Open risks (can only be checked in the game)

- Whether the tiles stay visible and textured when render mods (Scatterer, TextureReplacer, TexturesUnlimited) swap materials. The guard restores them.
- Performance with very large areas and many decals on one craft.
- Skinned meshes of the hull are not read, except on landing gear; meshes with `isReadable = false` are skipped (with a warning in the log).
- Heat: the decal reads the flux of the last step (one tick late).
- On rescaled parts (TweakScale) the cockpit shape is dropped; the normal tiling follows the real hull.
- Known gaps: two bare triangles on the Mk3 cargo ramp (`mk3CargoRamp`), a small bare spot on `MK1IntakeFuselage` with RCC, a bare inner ledge on `rocketNoseConeSize3`.
