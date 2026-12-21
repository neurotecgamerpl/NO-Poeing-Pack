using System.Linq;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.ResourceManagement.ResourceProviders;

namespace PoeingPack;

public sealed class PatrolPaint : MonoBehaviour
{
    private sealed class PaintProvider : ResourceProviderBase
    {
        public override void Provide(ProvideHandle handle)
        {
            LiveryData liveryData = (LiveryData)handle.Location.Data;
            handle.Complete(liveryData, liveryData != null, null);
        }

        public override void Release(IResourceLocation location, object asset)
        {
        }
    }

    public Aircraft aircraft;

    public Renderer[] body;

    public Renderer[] doors;

    public Material whiteBody;

    public Material navalBody;

    public Material whiteDoors;

    public Material navalDoors;

    public Material whiteInsignia;

    public Material navalInsignia;

    private int shown = -1;

    private static PaintProvider provider;

    private static ResourceLocationMap locations;

    internal static void Register(AircraftParameters.Livery entry, string guid, Material material, Color32 color)
    {
        Register(entry, guid, (Texture2D)material.mainTexture, color);
    }

    private static void Register(AircraftParameters.Livery entry, string guid, Texture2D texture, Color32 color)
    {
        if (provider == null)
        {
            locations = new ResourceLocationMap("Poeing liveries");
            provider = new PaintProvider();
            Addressables.ResourceManager.ResourceProviders.Add(provider);
            Addressables.AddResourceLocator(locations);
        }
        ResourceLocationBase resourceLocationBase = new ResourceLocationBase(guid, guid, provider.ProviderId, typeof(LiveryData));
        resourceLocationBase.Data = Entry(texture, color);
        locations.Add(guid, resourceLocationBase);
        entry.assetReference = new AssetReferenceLiveryData(guid);
    }

    private static Material Variant(Material original, string file, out Texture2D texture2D)
    {
        texture2D = Model.Texture(file);
        Material material = new Material(original)
        {
            name = file,
            mainTexture = texture2D
        };
        if (material.HasProperty("_BaseMap"))
        {
            material.SetTexture("_BaseMap", texture2D);
        }
        return material;
    }

    private static LiveryData Entry(Texture2D texture, Color32 color)
    {
        LiveryData liveryData = ScriptableObject.CreateInstance<LiveryData>();
        liveryData.Texture = texture;
        liveryData.Colors = new LiveryData.TextureColor[1]
        {
            new LiveryData.TextureColor
            {
                Color = color,
                Count = 1
            }
        };
        liveryData.Glossiness = 0.27f;
        return liveryData;
    }

    internal static void Fit(Aircraft ac, Model model)
    {
        BdfInsignia insignia = model.Insignia;
        PatrolPaint patrolPaint = ac.gameObject.AddComponent<PatrolPaint>();
        patrolPaint.aircraft = ac;
        MeshRenderer[] componentsInChildren = ac.GetComponentsInChildren<MeshRenderer>(includeInactive: true);
        Renderer[] array = componentsInChildren.Where((MeshRenderer r) => (bool)r.sharedMaterial && r.sharedMaterial.name == "YAL-1 neptune.jpg"
            && r.name != "P-5 flight deck" && r.name != "P-5 fixed right CDU"
            && (!r.transform.parent || !r.transform.parent.name.StartsWith("P-5 control ", System.StringComparison.Ordinal))).ToArray();
        patrolPaint.body = array;
        array = componentsInChildren.Where((MeshRenderer r) => (bool)r.sharedMaterial && r.sharedMaterial.name == "P-5 neptune gear covers").ToArray();
        patrolPaint.doors = array;
        patrolPaint.whiteBody = patrolPaint.body[0].sharedMaterial;
        patrolPaint.whiteDoors = patrolPaint.doors[0].sharedMaterial;
        patrolPaint.navalBody = Variant(patrolPaint.whiteBody, "neptune-naval.jpg", out var navalTexture);
        patrolPaint.navalDoors = patrolPaint.navalBody;
        if (insignia != null)
        {
            // Both liveries share the same damage meshes. Mask only the roundel submesh.
            var clear = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            clear.SetPixel(0, 0, Color.clear);
            clear.Apply(false, true);
            patrolPaint.whiteInsignia = insignia.Paint;
            patrolPaint.navalInsignia = new Material(insignia.Paint) { name = "P-5 unmarked", mainTexture = clear };
            if (patrolPaint.navalInsignia.HasProperty("_BaseMap"))
                patrolPaint.navalInsignia.SetTexture("_BaseMap", clear);
        }
        // Keep the loaded atlases available even on servers without a rendering device.
        Register(ac.definition.aircraftParameters.liveries[0], "0ced9ad69491498c92f0000000000001", model.SkinTexture, new Color32(189, 195, 199, byte.MaxValue));
        Register(ac.definition.aircraftParameters.liveries[1], "0ced9ad69491498c92f0000000000002", navalTexture, new Color32(39, 51, 60, byte.MaxValue));
    }

    private static void Swap(Renderer[] renderers, Material material, Material insignia = null)
    {
        foreach (Renderer renderer in renderers)
        {
            if ((bool)renderer)
            {
                Material[] sharedMaterials = renderer.sharedMaterials;
                sharedMaterials[0] = material;
                if (insignia && sharedMaterials.Length == 3)
                    sharedMaterials[2] = insignia;
                renderer.sharedMaterials = sharedMaterials;
                DamageSkin componentInParent = renderer.GetComponentInParent<DamageSkin>();
                if ((bool)componentInParent)
                {
                    componentInParent.UpdatePaint(renderer);
                }
            }
        }
    }

    public void Apply(LiveryKey key)
    {
        int num = ((key.Type == LiveryKey.KeyType.Builtin && key.Index == 1) ? 1 : 0);
        if (shown != num)
        {
            Swap(body, (num == 1) ? navalBody : whiteBody, (num == 1) ? navalInsignia : whiteInsignia);
            Swap(doors, (num == 1) ? navalDoors : whiteDoors);
            shown = num;
        }
    }

    private void LateUpdate()
    {
        Apply(aircraft.NetworkLiveryKey);
    }
}
