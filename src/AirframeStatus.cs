using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PoeingPack;

public sealed partial class NeptuneScreen
{
    internal const int Airframe = 5;

    // Unity remaps these references to the local airframe when it clones the plane.
    public AeroPart[] statusParts;
    private Color32[] statusColors;
    private static readonly Color32 Healthy = new Color32(93, 197, 179, 200);
    private static readonly Color32 Critical = new Color32(255, 80, 71, 255);
    private static readonly Color32 Missing = new Color32(186, 36, 82, 255);

    internal void FitAirframe(Aircraft aircraft, Dictionary<string, Sprite> regions, string rootKey)
    {
        var parts = aircraft.GetComponentsInChildren<AeroPart>(true).ToDictionary(part => part.name);
        var bound = new List<AeroPart>();
        var top = regions["top"];
        var atlas = top.texture;
        int atlasWidth = atlas.width, atlasHeight = atlas.height;
        var pixels = atlas.GetPixels32();
        var screen = GetComponent<MeshRenderer>();
        var glyphs = screen.sharedMaterial;
        // Both passes use transparent sprites at the same depth. Draw the
        // silhouette over its backing plate even when Unity sorts by material.
        var overlay = new Material(glyphs)
        {
            name = aircraft.name + " airframe masks",
            mainTexture = atlas,
            renderQueue = glyphs.renderQueue + 1
        };
        screen.sharedMaterials = new[] { glyphs, overlay };

        Rect(0, 0, 100, 100, Black);
        Text(4, 88, 8, "STAT", Cyan);
        int split = indices.Count;
        Mask(top, White);
        foreach (var pair in regions)
        {
            if (pair.Key == "top" || pair.Key == "front")
                continue;
            parts.TryGetValue(pair.Key, out var part);
            if (pair.Key == rootKey)
                part = aircraft.GetComponent<AeroPart>();
            if (!part)
                continue;
            Mask(pair.Value, Healthy);
            bound.Add(part);
        }
        statusParts = bound.ToArray();
        var template = new Mesh { name = aircraft.name + " airframe status" };
        template.SetVertices(pos);
        template.SetUVs(0, uv);
        template.SetColors(colors);
        template.subMeshCount = 2;
        template.SetTriangles(indices, 0, split, 0);
        template.SetTriangles(indices, split, indices.Count - split, 1);
        template.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = template;

        // Crop each mask to its non-transparent pixels. Otherwise all of the
        // aircraft's parts would repaint the entire display on every frame.
        void Mask(Sprite sprite, Color32 tint)
        {
            var tile = sprite.rect;
            int x0 = (int)tile.xMax, y0 = (int)tile.yMax;
            int x1 = (int)tile.xMin, y1 = (int)tile.yMin;
            for (int y = (int)tile.yMin; y < (int)tile.yMax; y++)
                for (int x = (int)tile.xMin; x < (int)tile.xMax; x++)
                    if (pixels[y * atlasWidth + x].a != 0)
                    {
                        x0 = Mathf.Min(x0, x);
                        y0 = Mathf.Min(y0, y);
                        x1 = Mathf.Max(x1, x + 1);
                        y1 = Mathf.Max(y1, y + 1);
                    }
            int start = pos.Count;
            Corner(x0, y0);
            Corner(x1, y0);
            Corner(x1, y1);
            Corner(x0, y1);
            Indices(start);

            void Corner(float x, float y)
            {
                var location = P((x - tile.x) / tile.width, (y - tile.y) / tile.height);
                Vertex(P(50, 50) + (location - P(.5f, .5f)) * 96f, P(x / atlasWidth, y / atlasHeight), tint);
            }
        }
    }

    private void RefreshAirframe()
    {
        if (!mesh)
        {
            // Instantiate only when the pilot enters this cockpit. Never change
            // the template or a different aircraft's copy of the display.
            mesh = GetComponent<MeshFilter>().mesh;
            statusColors = mesh.colors32;
        }
        bool changed = false;
        int start = statusColors.Length - 4 * statusParts.Length;
        for (int i = 0; i < statusParts.Length; i++)
        {
            var part = statusParts[i];
            var color = !part || part.IsDetached() ? Missing :
                part.hitPoints <= 20f ? Critical : part.hitPoints < 90f ? Amber : Healthy;
            int offset = start + i * 4;
            var old = statusColors[offset];
            if (old.r == color.r && old.g == color.g && old.b == color.b && old.a == color.a)
                continue;
            for (int j = 0; j < 4; j++)
                statusColors[offset + j] = color;
            changed = true;
        }
        if (changed)
            mesh.colors32 = statusColors;
    }
}
