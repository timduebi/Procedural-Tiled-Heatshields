# P0 and P1 test notes · 2026-12-13

## Flight comparison

Stock aerodynamics in a private batch-mode KSP installation with ReStock and ReStockPlus. The test used copies of the Learstar A1 shield and Dynawing craft. The test driver removed launch clamps, left fuel unchanged and applied zero throttle. Each aircraft flew four configurations. The ballast control replaced each shield with an inert mass at the same attachment, including the mass of the full shield and its ablator. Total masses matched to 0.001 t and local centres of mass differed by less than 0.6 mm at the controlled samples.

The driver imposed 130 m/s at about 8° angle of attack. It sampled neutral input and 80% pitch with the doors closed, opened the doors and repeated both inputs. Closed-door pitch samples were near 2.73 km and open-door pitch samples near 3.82–3.86 km. Compare configurations within a column because dynamic pressure decreases with altitude. The final column uses a further 10 physics ticks at 80% pitch after releasing the velocity constraint. It measures a short pitch transient in a climbing flight, not sustained turn performance.

| Aircraft | Shield | Mass (t) | Control lift, closed (kN) | Control lift, open (kN) | Absolute pitch rate (°/s) |
| --- | --- | ---: | ---: | ---: | ---: |
| Learstar A1 | Bare | 14.090 | 92.79 | 80.45 | 3.606 |
| Learstar A1 | 25% | 15.194 | 93.65 | 81.05 | 3.426 |
| Learstar A1 | 100% | 17.606 | 94.05 | 81.32 | 2.879 |
| Learstar A1 | Ballast | 17.606 | 93.98 | 81.26 | 2.888 |
| Dynawing | Bare | 234.654 | 240.25 | 205.26 | 2.675 |
| Dynawing | 25% | 236.374 | 240.33 | 205.28 | 2.520 |
| Dynawing | 100% | 240.376 | 240.66 | 205.53 | 2.463 |
| Dynawing | Ballast | 240.376 | 240.24 | 205.21 | 2.443 |

Control lift sums stock control-surface force magnitudes at 80% pitch. It is neither net vertical lift nor a torque. Across the two commanded samples per aircraft, full shields and equal ballast differed by less than 0.18% in that sum and less than 0.001° in individual deflection. Across neutral and commanded samples the largest control lift difference was 1.21% or less. No lifting surface was shielded at any of the 40 snapshots (24 surfaces including 7 controls on Learstar, 26 including 14 on Dynawing). The Dynawing payload including the probe and tank lost its bay shielding on opening.

These results point to mass and mass distribution as the main cause of slower pitch response on these craft. Reducing ablator to 25% restores some response at the cost of heat reserve. Existing designs keep their capacity. FAR, a runway takeoff, and survival during reentry were outside this controlled test.

## Geometry checks

- Rendered 24 stock wings, fins and controls at 10 cm pitch, with the RCC option on. With 100° wrap, front views showed zero detected slits in both the 25 mm square run and the 60 mm mirrored hex run. The 180° square run had seven flagged pixels across all 96 views. The detector also counts thin regions of intentionally exposed hull, including the centre of the opposite deck at 100°.
- Checked exposed roots, buried and partially joined edges, and a thin return on the opposite deck in SelfCheck. The joint backing adds no thermal area or colliders. The RCC itself counts toward shield area.
- Rebuilt the eight cockpit covers and compared the binaries byte for byte. All reported 100% coverage of the sampled visible mask, with no tile border gap above 5 mm at 10 cm pitch. Inspected the Mk1 and Mk2 caps and the Mk3 insert in oblique previews with and without glow.
- Rendered 19 additional fuselage, tank, bay, adapter and nose parts. Inspected Mk3 bays up to 10 cm thickness and compared both radial intakes with bare views. Both ducts remain open. The raster check still flags small regions at lips, windows, door seams and some oblique views. It cannot establish a pixel-perfect result on arbitrary meshes or with in-game lighting.

The test driver, copied craft, ballast part and KSP files are excluded from the mod package.
