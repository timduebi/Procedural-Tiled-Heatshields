Language: **English** | [Deutsch](README.de.md)

<p align="center">
  <img src="media/banner.jpg" alt="Procedural Tiled Heatshield" width="100%" />
</p>

# Procedural Tiled Heatshield

**Procedural Tiled Heatshield** (`AblatorDecals`) is a mod for **Kerbal Space Program 1.12.x**. It adds a single surface-attachable part (**Ablative Heat Tiles**, internal name `ablativeDecal`) that procedurally wraps thin 3D thermal protection tiles directly onto your craft's hull — inspired by Starship hexagons and Space Shuttle squares.

Thermally, the decal works as a real ablative heat shield: it absorbs windward convection heat from covered parts, consumes Ablator proportional to tile area and thickness, glows dynamically during reentry, and develops seamless wind-aligned reentry weathering streaks afterward — all while staying a single part.

> **A quick note from the author:** This is my very first KSP mod — I started it privately for my own playthrough after getting inspired by Matt Lowne's video on building custom heat shields with decals, created it with AI assistance, and decided to share it with the community. It is still **very much a work in progress**, so bugs and quirks can definitely happen — if you run into anything, please report it via [GitHub Issues](https://github.com/timduebi/Procedural-Tiled-Heatshields/issues)! It was built and tested primarily for **spaceplane parts** (Mk1/Mk2/Mk3, wings, flaps, bays, intakes, landing gear), where it works well. It works on other parts too (tanks, adapters, capsules, etc.), though non-spaceplane or unusual modded shapes may occasionally show visual artifacts.

---

## In-Game Screenshots

<p align="center">
  <img src="media/shot_01_reentry_dusk.jpg" alt="Reentry glow over Kerbin" width="100%" />
</p>

| | |
|---|---|
| ![Auto-tile: before](media/shot_02_autotile_before.jpg)<br>*Auto-tile: before* | ![Auto-tile: after one click](media/shot_03_autotile_after.jpg)<br>*Auto-tile: after one click (tile window & right-click menu)* |
| ![Carbon leading edges (RCC)](media/shot_04_rcc_edges.jpg)<br>*Carbon leading edges (RCC) and square tiles* | ![RCC corner wrap](media/shot_04b_rcc_corner.jpg)<br>*RCC wrapping cleanly around wing corners* |
| ![Before the first reentry](media/shot_09_fresh.jpg)<br>*Before the first reentry* | ![The same craft after reentry](media/shot_10_weathered.jpg)<br>*The same craft after reentry (wind-aligned weathering)* |
| ![Mk3 cockpit cover, windows clear](media/shot_05_cockpit_windows.jpg)<br>*Mk3 cockpit cover, windows clear* | ![Reentry of a larger craft](media/shot_08_reentry_complex.jpg)<br>*Reentry of a larger craft* |

---

## Key Features & Showcase

### 6 PBR Tile Variants & Procedural Coverage
Choose between **Hexagonal** (Starship-style) and **Square** (Space Shuttle-style) grids in **Black**, **Plain Ceramic**, and **Brushed Stainless Steel** — with full PBR metallic, roughness, and normal maps (`TU/Metallic`, `Resurfaced/Standard`, or Stock shaders). Adjust wrap angle, covered height, tile size, and thickness interactively; tiles trim flush at part seams and keep hatches and windows clear.

| Tile Variants | Procedural Wrap & Height |
|---|---|
| ![All 6 Heatshield Variants](media/02_tile_variants.png) | ![Procedural Wrap Animation](media/gif_04_procedural_wrap.gif) |

### Animated Parts, Bays, Intakes & Landing Gear
Tiles automatically separate onto moving sub-bodies so they animate cleanly with **cargo bay & service bay doors**, **elevons & winglets**, **retractable landing gear**, and **shielded docking ports**, and conform around **air intakes** without blocking intake openings. Lights, batteries, RCS blocks, ladders and similar parts are cut out of the tiles cleanly, and fixed solar panels are tiled along with the hull and keep making power.

| Cargo & Service Bays | Control Surfaces |
|---|---|
| ![Animated Cargo & Service Bays](media/gif_01_bays_opening.gif) | ![Animated Flaps & Winglets](media/gif_02_flaps_and_winglet.gif) |

| Landing Gear & Docking Ports | Air Intakes on Wings & Mk2 |
|---|---|
| ![Landing Gear & Shielded Docking Port](media/gif_03_gear_and_docking.gif) | ![Air Intakes](media/09_wing_and_mk2_intakes.png) |

### Dynamic Reentry Glow & Weathering Streaks
During reentry, the whole underside glows evenly across part seams, from dark to bright orange, and fades out over the flanks, with a soft halo around the hot tiles. As they cool down, tiles reveal vessel-wide matte scorch and seamless wind-aligned reentry streaks — running nose-to-tail across flat delta wings and fanning around curved tank and fuselage flanks like Starship cross-flow (also previewable live via the VAB **Weathering** slider), plus optional reentry tile shedding repairable by Engineers on EVA.

| Reentry Thermal Glow | Weathering & Reentry Streaks (0% → 100%) |
|---|---|
| ![Glow close-up](media/shot_07_glow_closeup.jpg) | ![Tile Weathering 0% to 100%](media/gif_05_weathering.gif) |

### Cockpit & Capsule Covers, Fuselages & Tanks
Pre-made covers keep windows (and Mk2 RCS nozzles) clear on the Mk1, Mk2, and Mk3 cockpits, the Mk1, Mk2, and Mk1-3 pods, and the Mk1 lander can (stock and ReStock models). Everywhere else the mod measures the hull: round tanks from `0.625 m` to `5.0 m` get a smooth cylinder, Mk2/Mk3 fuselages and other shapes the exact mesh.

![Cockpit and capsule covers](media/cockpits_capsules.jpg)

<details>
<summary><strong>More part showcases (Mk3 Fuselage, Mk2 Fuselage & Cylindrical Tank Sizes)</strong></summary>

![Mk3 Spaceplane Parts](media/03_mk3_fuselage.png)
![Mk2 Spaceplane Parts](media/04_mk2_fuselage.png)
![Cylindrical Tank Diameters](media/05_tank_sizes.png)

</details>

---

## Installation

1. Download the latest release ZIP from [SpaceDock](https://spacedock.info/mod/4884/Procedural%20Tiled%20Heatshield) or [GitHub Releases](https://github.com/timduebi/Procedural-Tiled-Heatshields/releases).
2. Copy the `GameData/AblatorDecals` folder into your KSP `GameData` directory.
3. **No dependencies required** (KSP 1.12.x standalone).

> **Visual-only version (automatic for RSS / RO / RP-1, optional for everyone else):** If **Realism Overhaul (RO), RP-1, or Real Solar System (RSS)** is installed (including via CKAN), ModuleManager automatically switches the shields to visual-only mode (no ablator, no cost, no thermal protection — same 3D tiles, reentry glow and weathering). On a normal KSP install this is **not enabled by default**, but anyone can opt in by copying `optional/AblatorDecals_VisualOnly` from the ZIP into `GameData`, next to `AblatorDecals` (needs ModuleManager). Delete the folder to get working shields back; crafts work with both.

> **Optional integrations included:** [B9PartSwitch](https://github.com/blowfishpro/B9PartSwitch) (color-swatch switchers), **Community Tech Tree** (`heatManagementSystems`), **Deadly Reentry**, **FAR**, **VAB Organizer**, and **TexturesUnlimited / Resurfaced** (PBR shaders). Tested with Stock, Making History, ReStock/ReStockPlus, SSPX, and Near Future parts.

---

## Quick Usage

- **Where to find it:** Editor → **Thermal** category (**Ablative Heat Tiles**, unlocked with `supersonicFlight` in Science/Career).
- **Auto-tile (fastest way):** Click the hex-tile toolbar button in the VAB/SPH and open **Auto-tile**. It lists the exposed parts on the underside of hull and wings. Untick what should stay bare, then click **Apply heat tiles**. **Automatic**, **Hangar floor** and **Reverse** choose the protected side. Ctrl+Z removes all new shields at once.
- **Attach by hand:** Surface-attach onto any fuselage, wing, cockpit, bay, or tank — one decal covers its host part plus attached control surfaces, air intakes, fixed solar panels, and retracted landing gear.
- **Right-click menu:** the most common settings in two groups; ranges and defaults are listed in the [reference](docs/REFERENCE.md#right-click-menu).
  - *Tiles*: **Pattern**, **Tile type**, **Tile size**, **Thickness (ablator)** and **Carbon edge (RCC)**.
  - *Area*: **Max wrap angle** and **Covered height**.
  - **Open heat tile window** leads to everything else.
- **Tile window, Edit shields:** Changes apply to one shield, its **Symmetry** group, the **Same type**, **All shields**, or any selection you tick. The footer shows area, cost and the mass of the selection and of all shields.
  - *Tiles*: pattern, tile type and size, **Joint width**, **Pattern angle**, **Weathering**, **Missing tiles** and **Shuffle tiles**.
  - *Coverage*: **Cockpit shape** (only on cockpits and pods that have a cover), **Hull form**, wrap angle, covered height, **Keep hatches clear**, **Keep windows clear** and **Fixed solar panels**.
  - *Edges*: **Carbon edge (RCC)**, or **Edge style** (**Shuttle RCC** / **Classic**) on cockpits and capsules with a pre-made cover.
  - *Protection*: thickness, **Ablator capacity** and **Reentry tile loss** (off by default).
  - On the Mk1, Mk2 and Mk3 cockpits, tile size, angle, joint, thickness and covered height are fixed. Set **Missing tiles** above 0 or **Cockpit shape** to **Whole part** to use them there. Capsules keep these settings.
- **Presets:** Use the built-in ones or save your own, share them through the clipboard, and set one as the default for new shields.
- **Auto settings:** **Hull form** and **Carbon edge (RCC)** start on **Auto**. The mod measures the part, uses a smooth cylinder or the exact mesh, and adds RCC to fixed wings and fins. You can override both.
- **Ablator capacity** sets the reserve from 5 to 100% without changing tile thickness. Lower capacity saves mass and shortens thermal protection. At 25 mm thickness, a 10 m² shield with stock ablator weighs 53.5 kg at 100% or about 25 kg at 25%.
- **Log lift and control surfaces** in a shield's flight menu (group **Heat details**) records a snapshot of all stock lifting and control surfaces in KSP.log. Search for `[AblatorDecals] aero`. Compare at the same dynamic pressure and angle of attack, accounting for mass and centre of mass.
- **RCC** on a whole wing at 90° wrap or more follows the exposed edge onto the opposite side. Flush wing joints and buried roots stay clear. At 100° the centre of the upper deck retains its original finish. Use 180° for both sides.
- A recessed dark layer closes seams under intact whole-part covers. Set missing tiles to zero for uninterrupted coverage. Windows, intake openings and cargo interiors remain clear.
- **Attaching parts onto tiles:** Parts you add later (decouplers, gear, RCS, lights) attach to the hull underneath and shift outward by the tile thickness, so they sit on top of the tiles. Tiles are cut out around the foot of parts that sit directly on the hull.
- **Known limits:** A shield placed directly on an engine, landing gear or radiator does not look good. **Carbon edges (RCC)** work well on wings and fins, but can occasionally still show visual glitches on straight or non-wing parts — simply switch **Carbon edge (RCC)** to **Off** on that shield if needed. Folding solar panels, rover wheels, fixed gear and landing legs stay bare, and Auto-tile skips fairings and round radial tanks. A few parts keep small bare spots, see the [changelog](CHANGELOG.md).
- **Planned for future updates:** dedicated thermal balancing for RO / RP-1 / RSS (currently handled via automatic visual-only mode), triangular tile variants, and independent front/rear coverage height for sloped fuselages.

---

## Documentation, Source & License

- **[SpaceDock Page](https://spacedock.info/mod/4884/Procedural%20Tiled%20Heatshield)** — downloads & CKAN metadata.
- **[KSP Forum Thread](https://forum.kerbalspaceprogram.com/topic/232194-112x-procedural-tiled-heatshield-v10-procedural-3d-thermal-protection-tiles-for-spaceplanes-more/)** — discussion, feedback & screenshots.
- **[Technical & Config Reference](docs/REFERENCE.md)** — custom textures, `ModuleAblativeDecal` config fields, thermal model, and build instructions.
- **[Changelog](CHANGELOG.md)** ([Deutsch](CHANGELOG.de.md)) — full version history.
- **[Architecture & Design Notes](docs/ARCHITECTURE.md)** — internal design documentation.
- **License:** [MIT License](LICENSE). Built independently using stock/PBR KSP shaders (no code or shaders taken from Conformal Decals).
