using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace PoeingPack;

public sealed class YalAirframeMfd : MonoBehaviour
{
    public AeroPart[] parts;

    private static Color32[] background;

    private static byte[] region;

    private static int width;

    private static int height;

    private static readonly Color32[] Palette = new Color32[4]
    {
        new Color32(72, 103, 109, byte.MaxValue),
        new Color32(110, 190, 170, byte.MaxValue),
        new Color32(byte.MaxValue, 176, 62, byte.MaxValue),
        new Color32(byte.MaxValue, 83, 78, byte.MaxValue)
    };

    private byte[] condition;

    private Color32[] pixels;

    private Texture2D texture;

    private Material surface;

    private Renderer screen;

    private float nextUpdate;

    internal static void Fit(Aircraft plane, Renderer screen)
    {
        YalAirframeMfd yalAirframeMfd = screen.gameObject.AddComponent<YalAirframeMfd>();
        AeroPart[] candidates = plane.GetComponentsInChildren<AeroPart>(includeInactive: true);
        using StreamReader streamReader = new StreamReader(typeof(Model).Assembly.GetManifestResourceStream("regions.txt"));
        IEnumerable<string> source = streamReader.ReadToEnd().Split(new char[2] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Skip(2);
        yalAirframeMfd.parts = source.Select(delegate (string name)
        {
            AeroPart aeroPart = candidates.FirstOrDefault((AeroPart part) => part.name == name);
            if ((object)aeroPart == null)
            {
                if (!(name == "FastBomber1"))
                {
                    return (AeroPart)null;
                }
                aeroPart = plane.GetComponent<AeroPart>();
            }
            return aeroPart;
        }).ToArray();
    }

    private static void LoadMap()
    {
        if (background != null)
        {
            return;
        }
        using BinaryReader binaryReader = new BinaryReader(typeof(Model).Assembly.GetManifestResourceStream("yal-airframe-map.bin"));
        width = binaryReader.ReadInt32();
        height = binaryReader.ReadInt32();
        byte[] array = binaryReader.ReadBytes(width * height * 4);
        region = new byte[width * height];
        background = new Color32[region.Length];
        for (int i = 0; i < region.Length; i++)
        {
            int num = 4 * i;
            background[i] = new Color32(array[num], array[num + 1], array[num + 2], byte.MaxValue);
            region[i] = array[num + 3];
        }
    }

    public void Refresh()
    {
        bool flag = !texture;
        if (!texture)
        {
            LoadMap();
            condition = new byte[parts.Length + 1];
            pixels = (Color32[])background.Clone();
            texture = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: false)
            {
                name = "YAL-1 airframe status",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            surface = GetComponent<Renderer>().material;
            surface.mainTexture = texture;
            if (surface.HasProperty("_BaseMap"))
            {
                surface.SetTexture("_BaseMap", texture);
            }
            if (surface.HasProperty("_EmissionMap"))
            {
                surface.SetTexture("_EmissionMap", texture);
                surface.SetColor("_EmissionColor", Color.white * 0.8f);
                surface.EnableKeyword("_EMISSION");
            }
            if (surface.HasProperty("_Smoothness"))
            {
                surface.SetFloat("_Smoothness", 0f);
            }
        }
        for (int i = 0; i < parts.Length; i++)
        {
            AeroPart aeroPart = parts[i];
            byte b = (byte)((!aeroPart || aeroPart.IsDetached()) ? 3 : ((!(aeroPart.hitPoints < 90f)) ? 1 : 2));
            if (condition[i + 1] != b)
            {
                condition[i + 1] = b;
                flag = true;
            }
        }
        if (!flag)
        {
            return;
        }
        for (int j = 0; j < region.Length; j++)
        {
            if (region[j] != 0)
            {
                pixels[j] = Palette[condition[region[j]]];
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply(updateMipmaps: false);
    }

    private void LateUpdate()
    {
        if (!screen)
        {
            screen = GetComponent<Renderer>();
        }
        if (screen.enabled && !(Time.unscaledTime < nextUpdate))
        {
            nextUpdate = Time.unscaledTime + 0.2f;
            Refresh();
        }
    }

    private void OnDestroy()
    {
        if ((bool)texture)
        {
            UnityEngine.Object.Destroy(texture);
        }
        if ((bool)surface)
        {
            UnityEngine.Object.Destroy(surface);
        }
    }
}
