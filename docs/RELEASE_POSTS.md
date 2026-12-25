# Release Posts & Publishing Guide: Procedural Tiled Heatshield 2.0.0

The texts for 1.0 are in the git history of this file (tag `v1.0.1`).

## 1. Order

1. **GitHub Release:** tag `v2.0.0`, attach `dist/AblatorDecals-2.0.0.zip`, text from section 2. Push `main` first: KSP-AVC reads the version number from the repository.
2. **[SpaceDock](https://spacedock.info/mod/4884/Procedural%20Tiled%20Heatshield):** upload the same ZIP as version `2.0.0`, changelog from section 2, description from section 3. CKAN picks it up from there.
3. **KSP Forum:** replace the first post and the title, then write a reply (section 4).
4. **Reddit:** section 5.

## 2. GitHub Release Notes (`v2.0.0`), also for the SpaceDock Changelog

**Title:** `v2.0.0 — Major Update: New Heat Tiles Editor, Auto-Tile, RCC Carbon Edges & More`

```markdown
A major new update: open the brand-new **Heat Tiles editor window** to tile an entire spaceplane in one click with **Auto-Tile**, wrap wings and noses in **RCC carbon leading edges**, and enjoy working lift and drag with **Ferram Aerospace Research (FAR)**. Shields are also five times lighter, capsules get fitted covers, and both tiling quality and reentry visuals got a major upgrade.

### Added
- **New Heat Tiles editor window & Auto-Tile:** detects exposed undersides and tiles hulls, wings and flaps in one step, with presets, multi-shield editing, snapping sliders (hold Shift for fine control) and single-step Ctrl+Z undo.
- **RCC carbon leading edges:** automatic reinforced carbon edges along wings, fins, nose cones and cockpits, wrapping cleanly around wing corners and across parts.
- **Capsule covers:** pre-made covers for the Mk1, Mk2 and Mk1-3 command pods and the Mk1 lander can (Stock and ReStock), keeping windows clear.
- **Visual-only version (automatic for RSS / RO / RP-1, optional for everyone else):** if you have **Realism Overhaul (RO), RP-1, or Real Solar System (RSS)** installed (including via CKAN), the mod automatically switches to visual-only mode (no ablator, no cost, no thermal protection — same 3D tiles, glow and weathering). On a normal KSP install this is **not enabled by default**, but anyone can opt in by copying `optional/AblatorDecals_VisualOnly` from the ZIP into `GameData` (needs ModuleManager).
- **Ablator capacity slider:** adjust ablator reserve (5–100%) independently of tile thickness to trade protection for mass.

### Fixed & Improved
- **Better tiling & coverage:** much cleaner tiling across fuselages, wings, flaps, nose cones, intakes and attachments — eliminating bright part seams, bare strips between windows, and crumpled wing/strake corners.
- **Improved reentry visuals:** the entire underside now glows evenly in orange with a soft halo across part seams, and every reentry that makes the tiles glow leaves wind-aligned weathering marks.
- **FAR fixed (#2):** tiled crafts have full lift and drag again, and cargo bay doors animate properly with FAR installed.
- **Shield weight & aerodynamics:** shields now weigh about a fifth of what they did (with the same thermal protection) and add no unintended drag cubes.
- **Performance & colliders:** auto-tile and editor loading take less than half the time, loading into flight is 2–3.5× faster, and there are far fewer flight colliders.
- **Waterfall (#4):** engine and RCS plumes are no longer tiled.

### Good to know & Coming next
- **RCC on straight/non-wing parts:** RCC works well on wings and fins, but can still show occasional visual bugs on straight or non-wing parts — you can simply toggle **Carbon edge (RCC)** to **Off** on any shield where it looks odd.
- **Planned for future updates:** dedicated thermal balancing for RO / RP-1 / RSS, triangular tile variants, and independent front/rear coverage height for sloped fuselages.
- **Made with AI assistance:** like v1.0, this mod was developed with AI assistance — directed, tested and tuned in-game.

**Install:** install directly via **CKAN**, or delete the old `GameData/AblatorDecals` folder and copy the new one from the ZIP. No dependencies. Older crafts and saves from 1.0.x still load automatically.

Full list and known limits: [CHANGELOG.md](https://github.com/timduebi/Procedural-Tiled-Heatshields/blob/main/CHANGELOG.md)
```

## 3. SpaceDock Description

**Short description:**
```text
Cover spaceplanes and capsules in real 3D heat tiles: auto-tile, carbon edges, working ablator, reentry glow and weathering.
```

**Full description:**
```markdown
![Procedural Tiled Heatshield](https://raw.githubusercontent.com/timduebi/Procedural-Tiled-Heatshields/main/media/banner.jpg)

**Procedural Tiled Heatshield** covers your craft in real 3D heat tiles. It is a single part: put it on a hull, wing or cockpit and it builds tiles that follow the shape. They protect the craft during reentry, glow while they are hot and come home scorched.

**New Heat Tiles Editor & Auto-Tile:** Open the dedicated **Heat Tiles** window from the VAB/SPH toolbar to detect and tile the whole exposed underside in one click (with single-step Ctrl+Z undo), edit multiple shields or symmetry groups together, manage presets, and adjust settings with snapping sliders. Available directly on **CKAN**, SpaceDock and GitHub.

- **Auto-tile & new editor window** finds the exposed underside and tiles it in one step.
- **Hexagons or squares** in black, plain ceramic or brushed steel.
- **Carbon edges (RCC)** around wings, fins, nose cones and the cockpit nose.
- **Covers** for the Mk1, Mk2 and Mk3 cockpits, the Mk1, Mk2 and Mk1-3 pods and the Mk1 lander can. Windows stay clear.
- **Moving parts:** tiles move along with bay doors, elevons, gear doors and docking port shields.
- **Real ablator**, an even reentry glow, and scorch marks afterwards.
- **Visual-only version** (automatic with **Realism Overhaul / RP-1 / Real Solar System**, including via CKAN; optional via `optional/AblatorDecals_VisualOnly` for everyone else, needs ModuleManager).

**Install:** copy `GameData/AblatorDecals` into your GameData folder (delete the old one first). No dependencies, KSP 1.12.x. Optional support for B9PartSwitch, Community Tech Tree, Deadly Reentry, Ferram Aerospace Research (FAR), VAB Organizer and TexturesUnlimited/Resurfaced.

It is made for spaceplanes first — RCC edges work well on wings and fins, though straight or unusual parts can occasionally show visual glitches (you can simply turn RCC off per shield). Made with AI assistance. Please report bugs on [GitHub](https://github.com/timduebi/Procedural-Tiled-Heatshields/issues) or in the [forum thread](https://forum.kerbalspaceprogram.com/topic/232194-112x-procedural-tiled-heatshield-v10-procedural-3d-thermal-protection-tiles-for-spaceplanes-more/).

License: MIT
```

## 4. KSP Forum

Thread: https://forum.kerbalspaceprogram.com/topic/232194-112x-procedural-tiled-heatshield-v10-procedural-3d-thermal-protection-tiles-for-spaceplanes-more/

**New thread title:**
```text
[1.12.x] Procedural Tiled Heatshield v2.0.0 — 3D Heat Tiles for Spaceplanes, Capsules & More
```

- **First post:** open [forum_post.html](forum_post.html) in the browser, select all (Ctrl+A), copy, and paste it over the old text. Then put the pictures under "Pictures" and "Animations" into one spoiler each (titles: `In-game screenshots` and `Moving parts and settings`).
- **Reply:** the same with [forum_update_1.13.0.html](forum_update_1.13.0.html).
- The pictures load from `media/` in the GitHub repository, so the new README has to be online first.

## 5. Reddit

**Where:** r/KerbalSpaceProgram, image gallery, flair `Mod` · 10 pictures, in the order of the list, one caption per picture

### Title

```text
A month after 1.0, my heat tile mod can tile a whole spaceplane in a few clicks. Then you watch it come home scorched
```

Shorter alternative:

```text
Procedural Tiled Heatshield 1.13: one click tiles the whole belly, and it comes home looking used
```

### Shot list and captions

The pictures `media/shot_01` to `shot_10` show the same ten motifs and work as a template or a fallback. The hero picture goes first, it is the thumbnail in the feed.

| # | Motif (`media/shot_…`) | Caption |
|---|---|---|
| 1 | `01_reentry_dusk` | Coming home at dusk. The whole belly glows, the top stays dark. |
| 2 | `02_autotile_before` | Step 1: build something silly. Open Auto-tile. |
| 3 | `03_autotile_after` | There is no step 2. |
| 4 | `04_rcc_edges` | Carbon leading edges (RCC), now with clean corners. |
| 5 | `05_cockpit_windows` | Tiles stop short of the windows, so Jeb can still see what he hits. |
| 6 | `06_belly_day` | The whole belly of a bigger ship, tiled in one go. |
| 7 | `07_glow_closeup` | The carbon edge at full heat. |
| 8 | `08_reentry_complex` | Complex shapes glow evenly too. |
| 9 | `09_fresh` | Factory new... |
| 10 | `10_weathered` | ...and after three reentries. No repaint, that is the mod. |

### First comment

```markdown
Hey everyone! Version 1.13 of **Procedural Tiled Heatshield** is out. You get real 3D heat tiles that wrap around your own craft, glow during reentry and come home scorched.

**What's new:**
- **Auto-tile:** finds the exposed underside and tiles hull, wings and flaps in one step. You can untick parts, save presets and undo it all with Ctrl+Z.
- **Carbon leading edges (RCC)** now wrap cleanly around wings, fins, nose cones and the cockpit nose.
- **Much lighter:** shields weigh about a fifth of what they did, with the same protection.
- **FAR works again:** tiled crafts had no lift and no drag. That was my bug, thanks for reporting it.
- **Covers for capsules**, clear windows, and hot tiles with a soft halo.
- **Weathering:** every reentry that makes the tiles glow leaves marks. The lee side stays clean.
- **Faster:** auto-tile, loading a craft and loading into flight take half the time or less.
- There is also an **optional visual-only version** (not enabled by default, needs ModuleManager): an extra folder in the ZIP (`optional/AblatorDecals_VisualOnly`) makes the shields purely visual — no ablator, no cost, no thermal protection. Made for **RSS / RO / RP-1**, and usable by anyone in a normal save too.

Older crafts and saves still load.

**Good to know:** it is made for spaceplanes first. It works on round tanks and capsules too, but odd shapes can still look odd. Like the first version, it was made with AI assistance: I direct, test and tune it in the game.

**Download (MIT license):**
- SpaceDock: https://spacedock.info/mod/4884/Procedural%20Tiled%20Heatshield
- GitHub: https://github.com/timduebi/Procedural-Tiled-Heatshields/releases
- Forum: https://forum.kerbalspaceprogram.com/topic/232194-112x-procedural-tiled-heatshield-v10-procedural-3d-thermal-protection-tiles-for-spaceplanes-more/

**Craft in the pictures:** [names and authors, if they are not your own builds]

**Visual mods in the pictures:** [check the list] Deferred, Firefly, Scatterer, EVE with volumetric clouds, Parallax, TUFX, ReStock, Waterfall.

What should I tile next? If you find a part that looks wrong, post a picture of it with the part's name and I'll have a look.
```
