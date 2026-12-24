# Roadmap — Procedural Tiled Heatshield

## Status · 2026-12-25

1.13.0 is finished, tested in the game and packed (`dist/AblatorDecals-1.13.0.zip`). The README and its pictures are online. Still to do: push `main`, then publish in the order given in [RELEASE_POSTS.md](RELEASE_POSTS.md). RO / RP-1 / RSS support is not part of 1.13.0.

## Test build · 2026-12-13

### P0 · Verify lift and control authority in flight

- [x] Disable drag and body lift on the hidden anchor. Preserve the attachment positions of wings and control surfaces. Leave the aircraft's lift coefficients alone.
- [x] Show loaded shield mass and add 5–100% ablator capacity per shield and across the vessel. Existing designs default to 100%. A lower setting also reduces available heat absorption.
- [x] Add **Log lift and control surfaces** to the shield's flight menu. Search KSP.log for `[AblatorDecals] aero`. Each snapshot includes speed, dynamic pressure, loaded shield mass, stock surface lift, shielding and control settings.
- [x] Fly Dynawing and Learstar with no shields, full shields, 25% capacity and mass-matched ballast. Check individual surfaces, pitch response, centre of mass and shielding with the bay open and closed. See [P0/P1 test notes](P0-P1-TESTS.md).

### P1 · Check cockpit seams and RCC corners

- [x] Clip the Mk1 and Mk2 cap at the specified plane, refit high mask edges, fix the RCC wall UVs and shade the rounded lip. Preserve corners away from a step that crosses the start of a closed border.
- [x] Bake eight covers. At 10 cm pitch, reject visible mask coverage below 99%, gaps above 5 mm at tile borders or 10 mm inside, and tile overhangs beyond 1 cm.
- [x] Extend RCC onto the far shoulder of free wing edges. Test neighbouring and partially buried roots, both tile shapes, both sides and raised tiles. Inspect lit and glowing cockpit previews.
- [x] Keep the Mk3 cargo interior clear with a conformal frame, separate door walls and no inward colliders on doors. Inspect 10 cm tiles and cycle the bay in flight.
- [x] Inspect both radial intakes from the front and obliquely. Leave the duct bare and taper the exposed lip.

### In-game acceptance

- [x] Inspect the final result under KSP sunlight and reentry glow with the intended shader and texture mods. Check the moving hinges, wing roots and cockpit silhouette at close range. The software previews use different lighting.
- [x] Repeat the handling comparison with FAR: lift and drag match the bare craft to within 0.5 % (1.13.0).

## Next feature update

- [ ] **RO / RP-1 / RSS support** (requested on the KSP forum / Reddit, promised for the next update)
  - `Patches/RealismOverhaul.cfg` (`:NEEDS[RealismOverhaul]`), modelled on `Patches/DeadlyReentry.cfg`:
    - RSS-appropriate `maxTemp` / `skinMaxTemp`
    - Ablator per m² and `massPerArea` scaled for RSS reentry energy (approx. 7.8 km/s instead of 2.3 km/s)
    - `pyrolysisLossFactor` / `ablationTempThresh` matched to RO heat shields
  - RP-1: tech node + entry cost / cost config so the part fits an RP-1 career
  - Check compatibility with ROHeatshields (no integration today: own ablator module)
  - Test with RO spaceplane parts and procedural parts; needs playtesting in RSS (look for community testers)

## Backlog (features)

- [ ] **Triangular tiles** — add 3 triangular tile variants (details to be added).
- [ ] **Front and rear coverage height** — add two endpoints for a sloping cut along a fuselage. Keep equal endpoints compatible with the current single height. [Angled SSTO wings](https://imgur.com/a/RWfq7OR)
- [x] **Custom presets** — save named settings across craft and apply them to selected shields. Done in 1.13.0.

## Already in the working tree

- [x] Max wrap angle and a single covered height.
- [x] Fine tuning opens expanded and can be collapsed manually.
- [x] Built-in presets and copying settings to all shields.
- [x] Optional RCC borders, automatic wing selection and cockpit edge styles.

## Backlog (big addon)

- [ ] **Sister mod: procedural tiled solar panels** — a separate mod that does the same as this one (procedural tiling over part surfaces), but for solar panels (details to be added).

