# Procedural Tiled Heatshield — Technical & Config Reference

This document holds the full configuration reference, custom texture specification, and developer notes for **Procedural Tiled Heatshield (`AblatorDecals`)**. For an overview and showcase, see [README.md](../README.md).

---

## Custom Textures

To replace or add tile finishes, place PNG textures in `GameData/AblatorDecals/Textures/` and define an `ABLATORDECAL_TEXTURE` node in `Textures.cfg` (or your own `.cfg` file):

```cfg
ABLATORDECAL_TEXTURE
{
	texture = AblatorDecals/Textures/HexBlack
	metallic = AblatorDecals/Textures/HexBlack_MET
	bump = AblatorDecals/Textures/HexBlack_NRM
	title = #LOC_AblatorDecals_tex_hexblack
	shape = Hex
	finish = Black
	cells = 4, 4
	randomRotation = True
}
```

| Field | Meaning |
|---|---|
| `texture` | Texture URL without extension, relative to `GameData`. |
| `metallic` | Optional PBR Metallic-Smoothness atlas (`R` = Metallic, `A` = Smoothness). |
| `bump` | Optional tangent-space normal map (`*_NRM.png`). |
| `title` | Display name or localization key. |
| `shape` | `Hex`, `Square`, or `Any`. Exact match wins over `Any`. |
| `finish` | Target finish (`Black`, `Ceramic`, `Steel`, or `White` if re-enabled). A new name becomes a finish of its own. |
| `enabled` | Set `False` to hide a finish from editor pickers while keeping legacy saves compatible. |
| `cells` | `cols, rows` of the tile atlas (all bundled textures use `4, 4`). Without it the texture is not read as an atlas. |
| `randomRotation` | Randomly rotates tile UVs by multiples of 60° (Hex) or 90° (Square). Default `False`. |
| `plainOptions` | `True` on the plain ceramic texture: it also works without the atlas, for older saves that used the removed texture scale and mapping settings. |

The carbon edge does not use these nodes. It loads fixed file names from the same folder: `RccHex` / `RccSquare` (edge strips), `RccCapHex` / `RccCapSquare` (cockpit nose caps), each with `_MET` and `_NRM`, and `RccGlow` (emission). Replace the files to change its look.

> **Re-enabling NASA White tiles:** The legacy `HexWhite` and `SquareWhite` textures remain bundled but disabled by default. Set `enabled = True` in `GameData/AblatorDecals/Textures/Textures.cfg` (and uncomment the `White` `SUBTYPE` in `Patches/B9PartSwitch.cfg` if using B9PartSwitch) to re-enable them.

---

## Right-Click Menu

### In the editor

The menu holds the settings used most; everything else is in the [tile window](#tile-window). Changes are copied to the shield's symmetry counterparts.

| Group | Row | Notes |
|---|---|---|
| | Covered area, Shield incl. ablator | Area and mass of this shield. |
| | Status | Only shown when there is something to report, for example an area that another shield already covers. |
| Tiles | Pattern, Tile type | With B9PartSwitch installed, its switchers take their place. |
| Tiles | Tile size, Thickness (ablator) | Hidden under a pre-made cockpit cover (not on capsules). |
| Tiles | Carbon edge (RCC) | Auto, On, Off. Hidden under a cockpit cover. |
| Area | Max wrap angle | Hidden under a cockpit cover. |
| Area | Covered height | Measured from the shield's side of the part. On wings, fins and flaps the side facing the shield is always tiled in full, only the edges and the far side are cut. Hidden under a pre-made cockpit cover (not on capsules). |
| | Open heat tile window | Button. |

### In flight

Always visible: covered area, heat blocked, hottest covered skin, tile temperature and shield status (Nominal, Marginal, Ablator low!, Depleted!). The collapsed group **Heat details** adds facing airflow, absorbing, energy absorbed, parts covered, the switch **Reentry tile loss** and the button **Log lift and control surfaces**.

An Engineer on EVA within 4 m can use **Repair heat tiles (EVA)** in Science and Career mode. It restores lost tiles, refills the ablator, cleans off the charring and uses one EVA Repair Kit in Career.

---

## Tile Window

The toolbar button in the VAB and SPH opens the window **Heat Tiles** with three tabs. It can be moved and resized; position, size and the default preset are kept between sessions. Changes to shields can be undone with Ctrl+Z.

### Auto-tile

Finds the hull parts on the hot side of the craft and puts a shield on each.

- **Protected side:** *Automatic* takes the belly of a listed cockpit or the side the landing gear is on, on an upright rocket the front side of the root part. *Hangar floor* takes the side facing down, *Reverse* the opposite of Automatic.
- **Parts:** a list with checkboxes; pointing at an entry highlights the part. "(+n)" counts parts that are tiled along with it, such as control surfaces and intakes, and the tooltip names them. Parts that already have a shield are only counted.
- **Apply heat tiles** attaches ordinary shield parts that can be edited or removed like any other. The new shields use the default preset if one is set.

It stays within the stage of the cockpit and leaves out engines, decouplers, fairings, launch clamps, robotic parts, seats, girders and small attached parts. Vertical fins are skipped unless they hang below the hull; those are tiled on both sides (Max wrap angle 180°). The part must be unlocked in the tech tree.

### Edit shields

Pick a shield, then choose what a change applies to: **this shield only**, its **symmetry** group, all of the **same type** of host part, **all shields**, or **specific shields** picked by checkbox or Ctrl+Click. Only the setting you touch is changed; differing values are shown as "Mixed". Within a symmetry group the pattern angle is mirrored.

| Section | Setting | Range (step) | Default | Notes |
|---|---|---|---|---|
| Tiles and finish | Pattern | Hexagons, Squares | Hexagons | Shields saved with the old staggered squares keep them until you switch. |
| | Tile type | Black, Plain ceramic, Steel | Black | From `Textures.cfg`; NASA White is disabled by default. |
| | Tile size | 30 to 500 mm (5 mm) | 100 mm | |
| | Joint width | 0 to 20 mm (0.5 mm) | 0 | |
| | Pattern angle | -90 to 90° (5°) | 0° | |
| | Weathering | 0 to 100 % (5 %) | 0 | Charring from the start; reentry adds to it. |
| | Missing tiles | 0 to 20 % (1 %) | 0 | |
| | Shuffle tiles | button | | New random texture cells and missing tiles. |
| Coverage | Cockpit shape | Cover up to the windows, Whole part | Cover up to the windows | Only on parts listed in `CockpitCover.cfg`. |
| | Hull form | Auto, Smooth cylinder, Exact mesh | Auto | Auto measures the hull; the window shows what it chose and why. |
| | Max wrap angle | 10 to 180° (1°) | 100° | On tanks, cones and noses measured round the part's axis. |
| | Covered height | 1 to 100 % (1 %) | 100 % | |
| | Keep hatches clear | Clear, Tile over | Clear | Tile over on the Mk3 crew cabin and the Mobile Processing Lab. |
| | Keep windows clear | Clear, Tile over | Clear | Windows listed in `WindowKeepOuts.cfg` and `CockpitCover.cfg`. |
| | Fixed solar panels | Tile over, Clear | Tile over | Craft saved in flight before 1.13 load as Clear. |
| Edge reinforcement | Carbon edge (RCC) | Auto, On, Off | Auto | Auto puts it on fixed wings, fins and strakes, judged by their shape. |
| | Edge style | Shuttle RCC, Classic | Shuttle RCC | Only on cockpits and capsules whose cover has `edgeStyle = true`. |
| Heat protection | Thickness | 5 to 300 mm (1 mm) | 25 mm | Sets the ablator volume. |
| | Ablator capacity | 5 to 100 % (5 %) | 100 % | Less ablator at the same thickness. |
| | Reentry tile loss | On, Off | Off | Can also be switched in flight. |

Settings that have no effect on the selected shield are locked. Under every cockpit cover these are Max wrap angle, Hull form and Carbon edge; under the pre-made covers of the Mk1, Mk2 and Mk3 cockpits also Tile size, Pattern angle, Joint width, Thickness and Covered height. Shuffle is locked while a pre-made cover is shown.

### Presets

Built in are **Starship** (Hex, Black), **Shuttle** (Square, Black) and **Delta Steel** (Hex, Steel), plus **Shuttle White** when the White finish is enabled. Your own presets can hold any of the four sections. They can be overwritten, renamed, deleted, copied to the clipboard and imported from it. One preset can be set as default for new shields.

Personal presets are stored as `PluginData/AblatorDecals/*.cfg` in the KSP folder, one `HEAT_TILE_PRESET` node per file, with lengths in metres.

---

## What Gets Tiled

- **Wings and control surfaces:** a shield tiles its host part and the control surfaces, winglets and intakes attached to it. A plain wing or strake needs a shield of its own.
- **Accessories** (lamps, batteries, RCS blocks, ladders, landing legs, antennas and similar): the tiles are cut out round their foot with a 5 mm gap. Something that only passes through the tiles, such as a mast or a ladder rung, gets no cut-out. The editor updates the cut-outs when an accessory is added, moved or removed. An accessory attached to a tiled hull is lifted onto the tiles.
- **Fixed solar panels** (OX-STAT, OX-STAT-XL): tiled over and still producing power, unless **Fixed solar panels** is set to Clear. Deployable panels stay bare.
- **Round radial tanks:** covered by a closed skin that carries the pattern in its texture instead of single tiles. Struts and bands stay bare. Auto-tile does not pick these tanks up; attach a shield by hand.
- **Landing gear:** the doors or pod of retractable gear are tiled. Rover wheels, fixed gear and landing legs stay bare.
- **End pieces:** a shielded docking port, shock cone or other intake that closes a stack is tiled with the part it sits on.
- **Not tiled:** engine nozzles and fairings.

---

## Cockpit Covers & Window Keep-Outs

Both files are plain nodes and work without ModuleManager.

### `CockpitCover.cfg`

One `ABLATORDECAL_COVER` node per cockpit or pod. The comment at the top of the file explains every key in detail. A later node for the same part replaces the earlier one.

| Key | Meaning |
|---|---|
| `part` | Part name. |
| `PLANE { normal point cut ceramic }` | Plane that ends the cover. |
| `REGION { origin u v loop domain }` | Closed outline of a covered area. |
| `RINGS { center axis zero facets }` | Capsules: tiles in rings round the axis. Defaults `0,0,0` / `0,1,0` / `0,0,1` / `24`. |
| `ceramicSideDeg`, `ceramicAxis`, `ceramicAll` | Which faces get the carbon or ceramic shell. |
| `keepRcs` | Keep the RCS nozzles clear. |
| `edgeStyle` | Offer the setting **Edge style**. |
| `edgeRccWidth` | Width in metres of a carbon strip along the cover's edge (0.06 to 0.25). |
| `WINDOW { ... }` | As in `WindowKeepOuts.cfg`. |

**Pre-made covers.** The folder `Covers/` holds finished meshes for these parts:

| Part | Files |
|---|---|
| Mk1, Mk2 and Mk3 cockpit | `Mark1Cockpit`, `mk2Cockpit_Standard`, `mk3Cockpit_Shuttle` |
| Mk1 command pod | `mk1pod_v2`, with ReStock `restock-mk1-pod` |
| Mk1-3 command pod | `mk1-3pod`, with ReStock `restock-mk1-3-pod` |
| Mk2 command pod | `Mk2Pod`, with ReStock `restock-mk2-pod` |
| Mk1 lander can | `landerCabinSmall`, with ReStock `restock-mk1-lander` |

Each comes as `_Hex` and `_Square`. The Mk3 cockpit and the capsules also have `_Classic` files for the Classic edge style. ReStock versions are named after the model and are picked by themselves.

A pre-made cover is used while Cockpit shape is on, the pattern is Hexagons or Squares, no tile is missing, the part is not rescaled and the file fits the loaded model. On capsules the tile size, joint width, thickness, pattern angle and covered height must also be at their defaults; with other values the cover is built in place. The ablator amount always follows the thickness value.

### `WindowKeepOuts.cfg`

One `ABLATORDECAL_WINDOWS` node per part. All values are in the unscaled part's space and scale with the part (TweakScale).

| Node | Meaning |
|---|---|
| `WINDOW { center = x,y,z  size = x,y,z }` | A box kept clear, with a 5 mm frame. Three equal sizes make a round window. |
| `WINDOW { outline = x,y,z; x,y,z; ... }` | A window drawn by its corners: at least three, flat and convex. |
| `HATCH { center = x,y,z  size = x,y,z }` | A box for the hatch, used instead of the part's own airlock collider where that is missing or too big. |

---

## Module Config Reference (`ModuleAblativeDecal`)

Fields configurable in `GameData/AblatorDecals/Parts/ablativeDecal.cfg` or via ModuleManager patches:

| Field | Default | Meaning |
|---|---|---|
| `ablativeResource` | `Ablator` | Resource consumed while absorbing convection heat. |
| `unitsPerCubicMeter` | `150` | Ablator units (= kg) per m³ of tile volume (`area × thickness`). Sets how heavy a shield is and, together with `ablatorEfficiency`, how much heat it can take. |
| `ablatorEfficiency` | `6.666667` | Heat absorbed per unit, relative to the stock `ModuleAblator` formula. |
| `pyrolysisLossFactor` | `6000` | As in the stock `ModuleAblator` (2400 kJ/unit), multiplied by `ablatorEfficiency` (about 16 000 kJ/unit). |
| `ablationTempThresh` | `500` | Part skin temperature (K) above which ablation begins. |
| `efficiency` | `1` | Fraction of covered convection flux absorbed. |
| `visualOnly` | `False` | Tiles for looks only, see [Visual-Only Variant](#visual-only-variant). |
| `shieldNormal` | `0, -1, 0` (cfg) | Outward shield normal in part space. |
| `textureFolder` | `AblatorDecals/Textures/` | Folder the tile and RCC textures are read from. |
| `shader` | `PBR` | Auto-selects `TU/Metallic` (TexturesUnlimited), `Resurfaced/Standard`, Unity `Standard`, or falls back to `KSP/Emissive/Specular`. |
| `specColor`, `shininess` | `0.25, 0.25, 0.25` / `0.35` | Specular colour and shininess, for shaders that have these properties. |
| `glowEnabled` | `True` | Enables/disables visual reentry glow. |
| `glowBloom` | `1` | How strongly the hot tiles shine into the camera (`0` = off). |
| `glowRamp` | 6 stops, 720 to 2000 K | Glow colour by temperature: `K r g b strength; ...`, interpolated in between, no glow below the first stop. |
| `glowFlatColor` | `0.905, 0.435, 0.25` | Hue of the glowing tiles and joints, multiplied by the colour from `glowRamp`. |
| `glowEmissivity` | `0.95` | Surface emissivity used in the glow thermal balance. |
| `glowHeatCapacity` | `10` | Thermal inertia in kJ/m²K while heating up. Tiles cool four times as fast. |
| `glowConduction` | `0.08` | Thermal conduction to hull in kW/m²K. |
| `glowBinAngle` | `18` | Angular size (deg) of the groups of tile normals used for heat intake, soot and the glow of the RCC. |
| `glowMaxBins` | `12` | Maximum tile groups (bins) per tile mesh. |
| `glowFadeTime` | `1.5` | Time constant (s) for smoothing glow transitions. |
| `rcsKeepOut` | `0.12` | Keep-out half-extent (m) around RCS nozzles on cockpits with `keepRcs = true`. |
| `massPerArea` | `0.0015` | Tile mass per m² in tonnes (`1.5 kg/m²`). |
| `costPerArea` | `20` | Tile cost per m² in funds. A shield costs at least as much as its full ablator. |
| `surfaceOffset` | `0.003` | Offset above hull surface in meters. |
| `cornerBendAngle` | `35` | Max smoothed bend angle (deg) tiles will cross. |
| `faceBendAngle` | `60` | Max individual face bend angle (deg). |
| `curvatureFactor` | `1` | Minimum bend radius (in tile sizes) tiles will follow. |
| `maxTiles` | `60000` | Safety cap on tiles per decal. |
| `colliderPatchSize` | `3` | Patch size (m) of the tile colliders in flight. They are triggers, only there to be clicked. In the editor the tile mesh itself is the collider. |
| `logInterval` | `0` | Seconds between thermal debug log lines while in an atmosphere (`0` = off). |

The part itself weighs 1 kg. At the default thickness of 25 mm a shield weighs 1.5 kg/m² for the tiles and 3.75 kg/m² for the ablator, so 10 m² come to 53.5 kg.

Up to 1.12 `unitsPerCubicMeter` was `1000` without `ablatorEfficiency`. The heat a shield can take is unchanged, it is only lighter. Craft and saves from earlier versions are converted once when loaded. A patch that changes only `unitsPerCubicMeter` now changes mass and protection relative to the new values, so it needs a review.

---

## Thermal & Weathering Model

- **Convection shielding:** Each covered part receives protection proportional to the windward tile area (`sum(tileArea × max(0, dot(normal, airflow))) / part.exposedArea`, capped at 100%). Protection engages above `ablationTempThresh` (500 K) and consumes Ablator from the decal's shared pool.
- **Thermal glow:** Purely visual. All tiles of a vessel share one temperature and one colour. The whole underside glows equally bright, the glow fades out softly over the flanks, and the top stays dark. While the tiles cool, the side that was heated keeps glowing, even if the craft turns. Hot tiles also cast a halo into the flight camera (`glowBloom`).
- **Parts sitting on the tiles:** Gear, antennas, decouplers and similar parts attached on top of the tiles get the same share of protection as the part they sit on. Wings, parts with a shield of their own and parts that reach more than 1 m out of the hull do not (gear and antennas always do).
- **Weathering by ablator and by heat time:** A shield chars by the ablator it used or by the time its tiles were hot, whichever gives more. The hot time is summed up per shield over all reentries (`heatSeen`). It starts to count at 600 K, counts fully from 1000 K, and approaches 75 %: about 58 % after 90 s of full heat, about 74 % after three such reentries. So a large, light shield that hardly loses ablator no longer looks new after a reentry. Only faces that met the airflow char; the lee side stays clean. An EVA repair resets both.
- **Vessel-wide weathering & cross-flow streaks:** Reentry charring from ablator use is shared across all shields on the craft. Straight nose-to-tail streaks (`AblativeDecalStreaks`) project along the belly airflow plane on wings and flat undersides, while a second cross-flow layer (`AblativeDecalCrossStreaks`) activates on curved tank and fuselage flanks so the streaks fan around the cylinder. Streaks stay hidden during peak flames and emerge as the tiles cool down. The **Weathering** slider previews them in the editor: pale ash filaments on **Hex Black** and **Hex Plain Ceramic**, smoky bands on **Square Black** and **Square Plain Ceramic**, dark soot streaks on **Stainless Steel**.

---

## Visual-Only Variant

For players who want the look without the gameplay effect. It is not a second mod but a small ModuleManager patch on top of the normal installation.

**Installation:** Install `GameData/AblatorDecals` and ModuleManager, then copy the folder `optional/AblatorDecals_VisualOnly` from the ZIP into `GameData`, next to `AblatorDecals`. Delete that folder to go back.

**What changes:** The shields carry no ablator, cost nothing, protect nothing and have no tile colliders in flight. KSP still counts at least 0.1 kg per part. The section **Heat protection** disappears from the tile window. Glow, charring and streaks remain and follow the heating of the hull.

Craft files work in both variants. When the patch is removed, saved shields get their ablator back as far as their charring shows.

---

## Building from Source & Packaging

Target framework: `.NET Framework 4.8`.

```powershell
# Build against your local KSP installation
dotnet build src/AblatorDecals -c Release -p:KSPDir="C:\Path\to\KSP"

# Run offline geometry, thermal & glow self-tests
dotnet run --project tests/SelfCheck -c Release

# The same, every check in a process of its own (faster)
dotnet run --project tests/SelfCheck -c Release -- parallel

# A single check by its method name
dotnet run --project tests/SelfCheck -c Release -- only PerformanceCheck

# Package release ZIP into dist/AblatorDecals-<version>.zip
powershell -File tools/package-release.ps1 -Build -SelfCheck
```

`parallel` uses half the processor cores and runs `PerformanceCheck` alone at the end, so that its timings stay meaningful.

The ZIP contains `GameData/AblatorDecals`, the folder `optional/AblatorDecals_VisualOnly`, the license, and README and changelog in English and German. The package script stops if `AblatorDecals.version`, the version numbers in `AblatorDecals.csproj` and the built DLL do not agree, or if the DLL, the `_Classic` covers or the `Rcc*` textures are missing.

Further design notes: [ARCHITECTURE.md](ARCHITECTURE.md), [DESIGN.md](DESIGN.md), [CHANGELOG.md](../CHANGELOG.md).
