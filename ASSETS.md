# Asset layout

The assembly resolves resources by their original file names. The project lists the inputs explicitly, so a new resource needs a corresponding entry in `PoeingPack.csproj`.

| Aircraft | Exterior | Flight deck |
| --- | --- | --- |
| E-9 | `eagle.bin`, `eagle.jpg` | `eagle-cabin.*`, `eagle-deck*` |
| P-5 | `neptune.bin`, `neptune.jpg`, `neptune-naval.jpg` | `neptune-deck.*`, `neptune-fittings.*`, `neptune-glyphs.png` |
| YAL-1 | `shape.bin`, `paint.png` | `cabin*`, `deck747*`, `yal-airframe-map.bin` |

The repository stores the game-ready assets. It does not include working scene files or an art-production toolchain.

## Geometry

[Model.cs](src/Model.cs) reads each geometry file as a little-endian binary stream. The first four bytes are the ASCII signature `YAL1`, followed by an Int32 section count. Each section contains the following fields in order.

1. Section name in .NET BinaryReader string format, with a 7-bit encoded UTF-8 byte length.
2. Int32 vertex count, followed by eight Float32 values per vertex for position XYZ, normal XYZ and texture coordinates UV.
3. Int32 index count, followed by that many Int32 indices. Each triangle uses three indices.
4. Int32 hull vertex count and three Float32 coordinates per vertex.
5. Int32 hull index count and one Int32 per index.

The main YAL-1 mesh is split at 20 MiB boundaries. The build concatenates `shape.bin.001` through `shape.bin.004` in order into `obj/Release/netstandard2.1/shape.bin` for a Release build. The parts are raw byte ranges, so individual parts need not begin at a section boundary.

## Textures and maps

The `wear-*` textures supply visible damage. The `*_lights.png` files supply emissive detail. The YAL-1, E-9 and P-5 BM-268 use the Boscali faction sprite at runtime. The P-5 stores its default paint in `neptune.jpg` (8192 × 8192) and its damage texture in `wear-neptune.jpg` (2048 × 2048). The second livery uses the corresponding `-naval` textures and hides the insignia. On BM-268 the mod applies the native BDF_roundel to both sides of the fuselage and fin, the upper left wing and the lower right wing. The fin emblem sits between the BM code and the mako shark. The P-5 previews show the base paint before the game adds those markings.

The YAL-1 airframe map uses a separate format. [YalAirframeMfd.cs](src/YalAirframeMfd.cs) reads a width and height as two Int32 values, then four bytes per pixel. The first three are RGB values and the fourth identifies an airframe region.


## Changes in 1.0.3

The YAL-1 uses an 8192 × 8192 exterior atlas and a 4096 × 4096 wear atlas. Update both images and the four model segments together. New UV seams separate the wing surfaces. The triangles, per-corner positions and normals, and collider hulls remain identical to 1.0.2. The overhead geometry, colour and light maps live in the three deck747 files.

The E-9 exterior has separate radomeBearing and radome meshes. Its wing markings are part of both exterior maps. The P-5 forward grips now belong to their respective throttle meshes. The two status indicators reuse the aircraft sprites. [AirframeStatus.cs](src/AirframeStatus.cs) constructs and updates them for each occupied cockpit.


## Changes in 1.0.5

The YAL-1 uses BDF_roundel in eight locations. [BdfInsignia.cs](src/BdfInsignia.cs) maps the faction sprite using the UV islands from the 8192 × 8192 atlas. The smaller wear map shares the same normalized UV coordinates. The clean and worn textures contain no baked national insignia.

[Hangars.cs](src/Hangars.cs) selects hangar_large1 by its building key. The 0.35 prefab starts the aircraft inside before its doors move. An alternate position is scoped to the current spawn request. The networked aircraft keeps the server position when it spawns on the apron.
