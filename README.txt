POEING PACK 1.0.5
Nuclear Option 0.35 | BepInEx 5

AI DISCLOSURE
AI tools assisted with the code and visual assets in this community mod.

INSTALLATION
Close the game. Remove the test plugin BepInEx/plugins/P5HudCleanup.dll
if you installed it. Install BepInEx 5, then extract the BepInEx folder into
the Nuclear Option installation directory. Replace the old plugin if present.
Keep just one copy at BepInEx/plugins/PoeingPack/PoeingPack.dll.

Start the game and check BepInEx/LogOutput.log for the pack version and
the E-9 Blackout, P-5 Mako and YAL-1 registrations. The server and clients
should run the same pack version and optional add-ons.

CHANGES IN 1.0.5

- The YAL-1 uses the game's Boscali emblem on both sides of the nose, aft fuselage and tail, above the left wing and below the right wing. The previews approximate the emblem. The BAF titles and Edwards serial remain in place.
- Only a Large Aircraft Hangar can spawn the E-9, P-5 or YAL-1 at an airbase. The game places the aircraft inside when there is room. If the interior is obstructed, the mod checks for clear ground directly in front of the doors. If both spots are blocked, the base can try another large hangar. Mission editor placement is unchanged.

CHANGES IN 1.0.4

The aircraft menu now lists YAL-1 Airborne Laser. The livery is Boscali Air Force | Edwards 00-0001. The fuselage and wing titles read BOSCALI AIR FORCE and BAF on both the clean and worn textures. The aircraft and livery identifiers are unchanged.

CHANGES IN 1.0.3
- YAL-1 wears a new light grey Edwards livery. The Edwards markings include the ED tail code and 00-0001 serial. The small stencils are stylized. The overhead console now has 16 sections with raised switches, knobs, gauges, vents and illuminated labels. These controls are decorative.
- E-9 Blackout has four levers that follow the curved guides from idle to full power. The circular overlay stays centred on the map. A live aircraft condition display replaces the small standby horizon to its right. The centre of the radome stays fixed to the support arms while the shell turns. Both wing textures retain the yellow outlines without the stray black stripes.
- P-5 Mako has two moving grips attached to levers that rotate at the base. The three small instruments to the right of the navigation screen now show speed, aircraft condition and altitude from top to bottom. The separate NomNom Shark add-on can stay installed.

The main flight displays, throttle input and thrust settings are unchanged. The updated cockpit views in the Podglad folder use illustrative readings.

Tests on inactive clones in the 0.35 dedicated server covered 204 inputs per lever, 361 radome positions, three repeated layout passes and 71 aircraft condition regions. Blender renders show the geometry and paint. Full graphical client and multiplayer flight tests are pending.

P-5 SHADING FIX IN 1.0.2
The tail mesh had invalid vertex normals that could produce a bright halo
in rear views. This version corrects the shading on the intact tail and on
damaged tail, stabilizer and wing meshes. The fix applies to all P-5 paint
schemes. Leave any separate skin plugin installed.

HUD FIX IN 1.0.1
Look for "HUD cleanup active" in BepInEx/LogOutput.log. The P-5, E-9 and
YAL-1 now stop sending ECM charge updates to their HUD panels on aircraft
loss. Other listeners and newly spawned aircraft retain their updates.

Nuclear Option 0.35 still uses Laser.FixedUpdate. If another plugin changes
the method layout, Poeing Pack skips the incompatible code change. The log
lists other Harmony transpiler IDs when available. These IDs can help
diagnose a conflict and do not establish which mod caused it.

COMPATIBILITY
Poeing Pack works on its own or with Cold War Naval Pack 1.0.0 and
Cold War SAM Pack 1.2.1. Use a land base with a Large Aircraft Hangar. Mission restrictions apply.

AIRCRAFT
E-9 Blackout features a Boscali livery and a rotating radome. P-5 Mako
includes the light grey Boscali Maritime Force BM-268 and the dark Boscali
Naval Patrol liveries, plus a split tactical display. YAL-1 features a
four-engine flight deck and an airframe monitor.

The P-5 renders in Podglad show the base paint only. The Boscali emblem and
tactical display content are supplied by the game. Dedicated server checks
do not cover full client flight or multiplayer sessions.

The Polish guide includes additional notes and image credits.
