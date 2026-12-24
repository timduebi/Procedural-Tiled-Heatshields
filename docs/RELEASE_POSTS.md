# Release Posts & Publishing Guide: Procedural Tiled Heatshield 1.13.0

The texts for 1.0 are in the git history of this file (tag `v1.0.1`).

## 1. Order

1. **GitHub Release:** tag `v1.13.0`, attach `dist/AblatorDecals-1.13.0.zip`, text from section 2. Push `main` first: KSP-AVC reads the version number from the repository.
2. **[SpaceDock](https://spacedock.info/mod/4884/Procedural%20Tiled%20Heatshield):** upload the same ZIP as version `1.13.0`, changelog from section 2, description from section 3. CKAN picks it up from there.
3. **KSP Forum:** replace the first post and the title, then write a reply (section 4).
4. **Reddit:** section 5.

## 2. GitHub Release Notes (`v1.13.0`), also for the SpaceDock Changelog

**Title:** `Procedural Tiled Heatshield 1.13.0`

```markdown
Tile a whole craft in a few clicks, shields at a fifth of the weight, working lift and drag with FAR, and covers for capsules.

- **Auto-tile:** finds the exposed underside and tiles hull, wings and flaps in one step. New tile window with presets; Ctrl+Z removes everything at once.
- **FAR fixed (#2):** crafts with a shield have lift and drag again.
- **Weight:** shields weigh about a fifth of what they did, with the same protection.
- **Carbon edges (RCC):** redone on wings, fins, nose cones and cockpits.
- **Capsules:** covers for the Mk1, Mk2 and Mk1-3 pods and the Mk1 lander can, stock and ReStock.
- **Glow and weathering:** the whole underside glows evenly in orange with a soft halo, and every reentry that makes the tiles glow leaves marks.
- **Performance:** auto-tile and loading a tiled craft take less than half the time in the editor, loading into flight is 2 to 3.5 times as fast (measured on one PC), and there are far fewer colliders.
- **Waterfall (#4):** plumes are no longer tiled.
- **Visual-only version (optional, needs ModuleManager):** no ablator, no cost, no protection, same looks.

**Install:** delete the old `GameData/AblatorDecals` folder, then copy the new one from the ZIP. No dependencies. This version comes directly after 1.0.1; from now on the release number is the same as the one inside the mod. Crafts and saves from older versions still load.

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

- **Auto-tile** finds the exposed underside and tiles it in one step.
- **Hexagons or squares** in black, plain ceramic or brushed steel.
- **Carbon edges (RCC)** around wings, fins, nose cones and the cockpit nose.
- **Covers** for the Mk1, Mk2 and Mk3 cockpits, the Mk1, Mk2 and Mk1-3 pods and the Mk1 lander can. Windows stay clear.
- **Moving parts:** tiles move along with bay doors, elevons, gear doors and docking port shields.
- **Real ablator**, an even reentry glow, and scorch marks afterwards.
- **Visual-only version** as an optional folder in the ZIP (needs ModuleManager).

**Install:** copy `GameData/AblatorDecals` into your GameData folder (delete the old one first). No dependencies, KSP 1.12.x. Optional support for B9PartSwitch, Community Tech Tree, Deadly Reentry, FAR, VAB Organizer and TexturesUnlimited/Resurfaced.

It is made for spaceplanes first, unusual shapes can still look odd. Made with AI assistance. Please report bugs on [GitHub](https://github.com/timduebi/Procedural-Tiled-Heatshields/issues) or in the [forum thread](https://forum.kerbalspaceprogram.com/topic/232194-112x-procedural-tiled-heatshield-v10-procedural-3d-thermal-protection-tiles-for-spaceplanes-more/).

License: MIT
```

## 4. KSP Forum

Thread: https://forum.kerbalspaceprogram.com/topic/232194-112x-procedural-tiled-heatshield-v10-procedural-3d-thermal-protection-tiles-for-spaceplanes-more/

**New thread title:**
```text
[1.12.x] Procedural Tiled Heatshield v1.13.0: 3D Heat Tiles for Spaceplanes, Capsules & More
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
- There is also an **optional visual-only version**: no ablator, no cost, only the looks (needs ModuleManager).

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
