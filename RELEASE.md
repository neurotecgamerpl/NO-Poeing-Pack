# Poeing Pack 1.0.5 for Nuclear Option 0.35

> [!WARNING]
> AI tools assisted with the code and visual assets in this mod.

Download **Poeing_Pack_1.0.5_NO_0.35.zip** for the playable version. Install BepInEx 5, close the game and extract the archive into the game folder. Replace the existing `PoeingPack.dll`. If you installed the P-5 test fix, remove `BepInEx/plugins/P5HudCleanup.dll`.

## Changes in 1.0.5

- The YAL-1 uses the game's Boscali emblem on both sides of the nose, aft fuselage and tail, above the left wing and below the right wing. The previews approximate the emblem. The BAF titles and Edwards serial remain in place.
- Only a Large Aircraft Hangar can spawn the E-9, P-5 or YAL-1 at an airbase. The game places the aircraft inside when there is room. If the interior is obstructed, the mod checks for clear ground directly in front of the doors. If both spots are blocked, the base can try another large hangar. Mission editor placement is unchanged.

## Changes in 1.0.4

The aircraft menu now lists YAL-1 Airborne Laser. The livery is Boscali Air Force | Edwards 00-0001. The fuselage and wing titles read BOSCALI AIR FORCE and BAF on both the clean and worn textures. The aircraft and livery identifiers are unchanged.

## Changes in 1.0.3

- **YAL-1** wears a new light grey Edwards livery. The Edwards markings include the ED tail code and 00-0001 serial. The small stencils are stylized. The overhead console now has 16 sections with raised switches, knobs, gauges, vents and illuminated labels. These controls are decorative.
- **E-9 Blackout** has four levers that follow the curved guides from idle to full power. The circular overlay stays centred on the map. A live aircraft condition display replaces the small standby horizon to its right. The centre of the radome stays fixed to the support arms while the shell turns. Both wing textures retain the yellow outlines without the stray black stripes.
- **P-5 Mako** has two moving grips attached to levers that rotate at the base. The three small instruments to the right of the navigation screen now show speed, aircraft condition and altitude from top to bottom. The separate NomNom Shark add-on can stay installed.

The main flight displays, throttle input and thrust settings are unchanged. The updated cockpit views in the preview folder use illustrative readings.

Tests on inactive clones in the 0.35 dedicated server covered 204 inputs per lever, 361 radome positions, three repeated layout passes and 71 aircraft condition regions. Blender renders show the geometry and paint. Full graphical client and multiplayer flight tests are pending.

## P-5 shading fix in 1.0.2

The P-5 tail had invalid vertex normals that could cause a bright halo when viewed from behind. This update repairs the affected normals in the base model and in damaged tail, wing and stabilizer meshes. All liveries use the same corrected geometry. Keep any separate livery add-on installed.

## Changes in 1.0.1

- P-5 Mako, E-9 Blackout and YAL-1 disconnect their ECM charge indicators before the game removes the cockpit displays. This prevents repeated `WeaponCMStatus.OnChargeChanged` exceptions when an inactive panel has been destroyed. Both P-5 liveries use the fix.
- Nuclear Option 0.35 still provides `Laser.FixedUpdate`. The YAL-1 integration now distinguishes a missing method from an unfamiliar method body. In the latter case the plugin leaves the existing instructions in place and reports available Harmony transpiler IDs.

## Verification

The 0.35 dedicated server loaded both stock P-5 liveries and the separate NomNom Shark 1.1.1 add-on. Checks covered the original mesh, all six damage stages and repair. The 514 meshes examined had 2,258 invalid normals in 1.0.1 and none in 1.0.2. These counts include both sides of the mesh. The visual effect in the graphical client still needs confirmation.

A controlled Unity test initialized the cockpit panels on inactive aircraft clones, ran `Aircraft.UnitDisabled`, destroyed the displays and sent another charge update. Version 1.0.0 reproduced the exception on all three aircraft. Version 1.0.1 removed the affected callbacks and preserved unrelated subscribers, separate spawns and the stock control aircraft. This test ran on a dedicated server without a graphical flight session.

## Aircraft

Poeing Pack adds three flyable aircraft to the mission editor and aircraft selection menu. Choose a land base with a Large Aircraft Hangar and a mission that permits the aircraft.

- **E-9 Blackout** includes the Boscali livery, rotating radome and circular tactical display.
- **P-5 Mako** comes in [Boscali Maritime Force BM-268](preview/P-5_BM-268.jpg) and Boscali Naval Patrol colours. The P-8A-inspired grey livery carries the full BOSCALI MARITIME FORCE title and a mako shark below the BM tail code. The fuselage, wings and fin use the Boscali emblem from the game.
- **YAL-1** includes a four-engine flight deck, airframe monitor and animated throttle quadrant.

On a Nuclear Option 0.35 dedicated server, we verified the mission editor aircraft list and airbase selection data with Poeing Pack alone and with Cold War Naval Pack 1.0.0 plus Cold War SAM Pack 1.2.1. A separate test with an unrecognized callback layout also passed. Graphical client and multiplayer flight tests are pending.
