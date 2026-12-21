# Poeing Pack

Three flyable aircraft for **Nuclear Option 0.35** · Version **1.0.5** · **BepInEx 5**

> [!WARNING]
> AI tools assisted with the code and visual assets in this community mod. The release has been tested on a dedicated server. Full client flight and multiplayer testing are still pending.

![E-9 Blackout in Boscali Defense Force colours](preview/E-9_BDF_prawy_render.jpg)

*E-9 Blackout, 79-0001. The render illustrates the markings. The game supplies the Boscali emblem at runtime.*

| Aircraft | Features |
| --- | --- |
| E-9 Blackout | Boscali livery, rotating radome and a circular tactical display |
| P-5 Mako | Boscali Maritime Force BM-268 and Boscali Naval Patrol liveries, animated flight controls and a split tactical display |
| YAL-1 | Four-engine flight deck, airframe monitor and animated throttle quadrant |

![P-5 Mako BM-268 with Boscali markings](preview/P-5_BM-268.jpg)

*P-5 Mako, BM-268. Both sides carry the full BOSCALI MARITIME FORCE title and a mako shark on the fin. [View the other side](preview/P-5_BM-268_prawy.jpg). The renders show the paint alone. In Nuclear Option the game adds the Boscali emblem to the fuselage, wings and fin.

## Build from source

Use the .NET 8 SDK, a local installation of Nuclear Option 0.35 and BepInEx 5. The project reads the game and loader libraries from the installation directory. The repository includes the model data, textures and other resources required to build the plugin.

In PowerShell, replace the example path with the folder containing the game executable.

```powershell
$env:NO_GAME_DIR = 'D:\SteamLibrary\steamapps\common\Nuclear Option'
dotnet build -c Release -p:MakeZip=true
```

For a different folder layout, supply the two reference directories explicitly.

```sh
dotnet build -c Release -p:ManagedDir="/path/to/NuclearOption_Data/Managed" -p:CoreDir="/path/to/BepInEx/core" -p:MakeZip=true
```

| Output | Location |
| --- | --- |
| Plugin | `bin/Release/netstandard2.1/PoeingPack.dll` |
| Installable ZIP | `dist/Poeing_Pack_1.0.5_NO_0.35.zip` |

Omit `-p:MakeZip=true` to build only the DLL. The build leaves the game directory untouched.

## Repository layout

- [src](src) contains the plugin code. [Plugin.cs](src/Plugin.cs) registers the pack. [Eagle.cs](src/Eagle.cs) and [Neptune.cs](src/Neptune.cs) register the E-9 and P-5.
- [assets](assets) contains the 43 resources embedded in the DLL. The largest model is stored as four ordered parts. [PoeingPack.csproj](PoeingPack.csproj) joins them automatically.
- [Asset format](ASSETS.md) describes the model files and texture names.
- [preview](preview) contains illustrative renders. Display readings are examples.

## Cockpits

| E-9 Blackout | P-5 Mako |
| --- | --- |
| ![E-9 instrument panel](preview/E-9_kokpit.jpg) | ![P-5 instrument panel](preview/P-5_kokpit.jpg) |

![YAL-1 cockpit](preview/YAL-1_kokpit.jpg)

## Credits

The YAL-1 paint layout draws on photographs from [Edwards Air Force Base](https://www.edwards.af.mil/News/Photos/igphoto/2000176777/) and the [U.S. Air Force](https://www.af.mil/News/Article-Display/Article/117634/airborne-laser-testbed-successful-in-lethal-intercept-experiment/). The game supplies the Boscali faction emblem at runtime.

The P-5 livery uses [Casey B’s photograph of P-8A Poseidon LL-268](https://www.flickr.com/photos/52379201@N04/53827830091) as a reference for the grey finish and marking layout. The P-5 uses its own BM tail code and blue and gold trim.

The E-9 tail colours and registration are based on [Greg L. Davis’s E-3 photographs at Tinker AFB](https://www.dvidshub.net/image/5691126/552nd-training-group-photos). The [Boscali faction page](https://nuclearoption.wiki.gg/wiki/Boscali_Defense_Force) provided a visual reference for the E-9 renders.

Nuclear Option and its original assets belong to their respective owners. Game and BepInEx assemblies are external build dependencies.
