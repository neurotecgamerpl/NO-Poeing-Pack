using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PoeingPack;

// The material references the native faction sprite. Positions are local to each airframe.
internal sealed class BdfInsignia
{
    internal readonly Material Paint;
    readonly Vector2 origin, axisX, axisY;
    enum Layout { Eagle, Mako, Yal }
    readonly Layout layout;

    internal static BdfInsignia ForEagle(Encyclopedia book, Material skin) => Create(book, skin, Layout.Eagle);
    internal static BdfInsignia ForMako(Encyclopedia book, Material skin) => Create(book, skin, Layout.Mako);
    internal static BdfInsignia ForYal(Encyclopedia book, Material skin) => Create(book, skin, Layout.Yal);

    static BdfInsignia Create(Encyclopedia book, Material skin, Layout layout)
    {
        string aircraft = layout switch { Layout.Mako => "P-5", Layout.Yal => "YAL-1", _ => "E-9" };
        if (!book.TryGetFaction("Boscali", out Faction faction))
            faction = book.factions.Find(f => f && f.factionTag == "BDF");
        Sprite sign = faction ? faction.factionColorLogo : null;
        if (!sign && faction)
            sign = faction.factionGrayscaleLogo;
        if (!sign || !sign.texture)
        {
            Plugin.Log.LogWarning(aircraft + " BDF markings unavailable, retaining the lettered skin.");
            return null;
        }
        try
        {
            return new BdfInsignia(skin, sign, layout, aircraft);
        }
        catch (Exception e)
        {
            Plugin.Log.LogWarning(aircraft + " faction material unavailable: " + e.Message);
            return null;
        }
    }

    BdfInsignia(Material skin, Sprite sign, Layout layout, string aircraft)
    {
        this.layout = layout;
        // Sprite vertices account for trimming and rotation in the texture atlas.
        origin = Vector2.zero;
        axisX = Vector2.right;
        axisY = Vector2.up;
        var pos = sign.vertices;
        var uv = sign.uv;
        var tri = sign.triangles;
        if (pos.Length == uv.Length && tri.Length >= 3)
        {
            int a = tri[0], b = tri[1], c = tri[2];
            Vector2 ab = pos[b] - pos[a], ac = pos[c] - pos[a];
            float det = ab.x * ac.y - ac.x * ab.y;
            if (Mathf.Abs(det) > 1e-8f)
            {
                var dx = ((uv[b] - uv[a]) * ac.y - (uv[c] - uv[a]) * ab.y) / det;
                var dy = ((uv[c] - uv[a]) * ab.x - (uv[b] - uv[a]) * ac.x) / det;
                origin = uv[a] - dx * (pos[a].x + sign.pivot.x / sign.pixelsPerUnit) - dy * (pos[a].y + sign.pivot.y / sign.pixelsPerUnit);
                axisX = dx * (sign.rect.width / sign.pixelsPerUnit);
                axisY = dy * (sign.rect.height / sign.pixelsPerUnit);
            }
        }
        Paint = new Material(skin) { name = aircraft + " BDF insignia", mainTexture = sign.texture };
        if (Paint.HasProperty("_BaseMap"))
            Paint.SetTexture("_BaseMap", sign.texture);
        if (Paint.HasProperty("_AlphaClip"))
            Paint.SetFloat("_AlphaClip", 1);
        Paint.SetFloat("_Cutoff", 0.48f);
        Paint.SetOverrideTag("RenderType", "TransparentCutout");
        Paint.EnableKeyword("_ALPHATEST_ON");
        Paint.SetShaderPassEnabled("ShadowCaster", false);
        Paint.renderQueue = (int)RenderQueue.AlphaTest + 10;
        Plugin.Log.LogInfo(aircraft + " marking linked to " + sign.name);
    }

    struct V
    {
        internal Vector3 p, n;
        internal Vector2 skin, badge;
        internal static V Along(V a, V b, float t) => new V
        {
            p = Vector3.LerpUnclamped(a.p, b.p, t),
            n = Vector3.LerpUnclamped(a.n, b.n, t).normalized,
            skin = Vector2.LerpUnclamped(a.skin, b.skin, t),
            badge = Vector2.LerpUnclamped(a.badge, b.badge, t)
        };
    }

    // The YAL-1 atlas separates both fuselage sides and all four wing faces.
    // Read it in its original 8192-pixel coordinates, even with the smaller
    // wear texture. This keeps the badges aligned across seams and damage.
    enum YalArea { None, Forward, Aft, Fin, LeftWing, RightWing }

    static Vector2 YalProjection(YalArea area, Vector2 uv)
    {
        float u = uv.x * 8192f, v = (1f - uv.y) * 8192f;
        if (area == YalArea.Forward || area == YalArea.Aft)
        {
            bool front = area == YalArea.Forward, left = v < 1200f;
            float z = front ? 26.63f : -18.36f;
            float centerX = 4096f + (left ? -112f : 112f) * z;
            float centerY = (left ? 610f : 1810f) - (front ? 94f : 19f);
            float size = 112f * (front ? .91f : 3.54f);
            return new Vector2(.5f + (u - centerX) / size, .5f + (centerY - v) / size);
        }
        if (area == YalArea.Fin)
        {
            bool left = u < 2780f;
            float centerX = (left ? 1400f : 4160f) + (left ? 168f : -168f) * 2.2f;
            const float centerY = 4040f - (10.98f - 3.85f) * 166f;
            return new Vector2(.5f + (u - centerX) / (168f * 1.31f), .5f + (centerY - v) / (166f * 1.31f));
        }
        // Undo the sweep built into the two wing islands. The opposite
        // surfaces retain their painted BAF text.
        bool port = area == YalArea.LeftWing;
        float span = (u - (port ? 5116f : 6656f)) / 48f + 2f;
        float longitudinal = 17f - (v - (port ? 4170f : 5620f)) / 57f - .64f * span;
        return new Vector2(.5f + (24f - span) / 3.48f, .5f + (longitudinal + 7.65f) / 3.48f);
    }

    // The marking and the skin share triangle positions at every damage stage.
    internal void Apply(Mesh mesh, string key, Vector3[] source, Vector3[] sourceNormals,
                        Vector3[] vertices, Vector3[] normals, Vector2[] uv, int[] indices)
    {
        bool mako = layout == Layout.Mako;
        bool body = key == (mako ? "fuselage_F" : "fuselage_R");
        bool fin = mako && key == "hstab";
        var area = YalArea.None;
        if (layout == Layout.Yal)
        {
            area = key switch
            {
                "cockpit" or "fuselage_FF" => YalArea.Forward,
                "tail" or "fuselage_R" => YalArea.Aft,
                "finTip" => YalArea.Fin,
                "wing2_L" or "aileron_L" => YalArea.LeftWing,
                "wing2_R" or "aileron_R" => YalArea.RightWing,
                _ => YalArea.None
            };
            if (area == YalArea.None)
                return;
        }
        else if (!body && !fin && key != "wing2_L" && key != "wing2_R")
            return;
        int wingSide = key == "wing2_L" ? -1 : 1;
        var skin = new List<int>(indices.Length);
        var badge = new List<int>();
        var extra = new List<V>();
        var poly = new List<V>(8);
        var next = new List<V>(8);
        var outside = new List<V>(8);
        var projected = new Vector2[3];

        void Emit(List<V> ring, bool marked)
        {
            if (ring.Count < 3)
                return;
            int first = vertices.Length + extra.Count;
            extra.AddRange(ring);
            for (int j = 2; j < ring.Count; j++)
            {
                int i0 = first, i1 = first + j - 1, i2 = first + j;
                skin.Add(i0);
                skin.Add(i1);
                skin.Add(i2);
                if (marked)
                {
                    badge.Add(i0 + ring.Count);
                    badge.Add(i1 + ring.Count);
                    badge.Add(i2 + ring.Count);
                }
            }
            if (marked)
                foreach (var v in ring)
                {
                    V copy = v;
                    copy.skin = origin + axisX * v.badge.x + axisY * v.badge.y;
                    extra.Add(copy);
                }
        }
        for (int i = 0; i < indices.Length; i += 3)
        {
            int a = indices[i], b = indices[i + 1], c = indices[i + 2];
            var mid = (source[a] + source[b] + source[c]) / 3f;
            var normal = (sourceNormals[a] + sourceNormals[b] + sourceNormals[c]) / 3f;
            int side = (fin ? normal.x : mid.x) > 0 ? 1 : -1;
            bool facing = body || fin ? normal.x * side >= .48f : normal.y * wingSide <= -.55f;
            if (area == YalArea.None && (!facing || (body && Mathf.Abs(mid.x) < 1.17f)))
            {
                skin.Add(a);
                skin.Add(b);
                skin.Add(c);
                continue;
            }
            for (int j = 0; j < 3; j++)
            {
                var p = source[indices[i + j]];
                if (area != YalArea.None)
                {
                    projected[j] = YalProjection(area, uv[indices[i + j]]);
                }
                else if (fin)
                {
                    // Between the BM code and the shark, clear of the rudder.
                    projected[j] = new Vector2(.5f + side * (p.z + 19.20f) / .90f, .5f + (p.y - 5.79f) / .90f);
                }
                else if (mako && body)
                {
                    float arc = 1.81f * Mathf.Atan2(p.y - .10f, Mathf.Abs(p.x));
                    projected[j] = new Vector2(.5f + side * (p.z - 7.65f) / 1.65f, .5f + arc / 1.65f);
                }
                else if (mako)
                {
                    // Outboard of the movable spoiler panels.
                    float x = Mathf.Abs(p.x) - 15.05f, z = p.z + 5.65f;
                    projected[j] = new Vector2(.5f + (-.9285f * x + .3714f * z) / 1.26f, .5f + (.3714f * x + .9285f * z) / 1.26f);
                }
                else if (body)
                {
                    float arc = 1.90f * Mathf.Atan2(p.y - .399f, Mathf.Abs(p.x));
                    projected[j] = new Vector2(.5f + side * (p.z + 7.82f) / 1.92f, .5f + (arc - .72f) / 1.92f);
                }
                else
                {
                    float x = Mathf.Abs(p.x) - 13.33f, z = p.z + 3.16f;
                    projected[j] = new Vector2(.5f + (-.85f * x + .526783f * z) / 2.79f, .5f + (.526783f * x + .85f * z) / 2.79f);
                }
            }
            var lower = Vector2.Min(projected[0], Vector2.Min(projected[1], projected[2]));
            var upper = Vector2.Max(projected[0], Vector2.Max(projected[1], projected[2]));
            if (lower.x >= 1 || lower.y >= 1 || upper.x <= 0 || upper.y <= 0)
            {
                skin.Add(a);
                skin.Add(b);
                skin.Add(c);
                continue;
            }
            poly.Clear();
            for (int j = 0; j < 3; j++)
            {
                int k = indices[i + j];
                poly.Add(new V { p = vertices[k], n = normals[k], skin = uv[k], badge = projected[j] });
            }
            for (int edge = 0; edge < 4 && poly.Count > 0; edge++)
            {
                int axis = edge / 2;
                float limit = edge % 2;
                if (limit == 0 ? lower[axis] >= 0 : upper[axis] <= 1)
                    continue;
                next.Clear();
                outside.Clear();
                V prev = poly[poly.Count - 1];
                float dp = prev.badge[axis] - limit;
                foreach (V v in poly)
                {
                    float d = v.badge[axis] - limit;
                    if (dp * d < 0f)
                    {
                        V cut = V.Along(prev, v, dp / (dp - d));
                        cut.badge[axis] = limit;
                        next.Add(cut);
                        outside.Add(cut);
                    }
                    if (limit == 0 ? d >= 0 : d <= 0)
                        next.Add(v);
                    if (limit == 0 ? d <= 0 : d >= 0)
                        outside.Add(v);
                    prev = v;
                    dp = d;
                }
                Emit(outside, false);
                var swap = poly;
                poly = next;
                next = swap;
            }
            Emit(poly, true);
        }
        int start = vertices.Length, total = start + extra.Count;
        Array.Resize(ref vertices, total);
        Array.Resize(ref normals, total);
        Array.Resize(ref uv, total);
        for (int i = 0; i < extra.Count; i++)
        {
            vertices[start + i] = extra[i].p;
            normals[start + i] = extra[i].n;
            uv[start + i] = extra[i].skin;
        }
        int[] interior = mesh.GetTriangles(1);
        if (total > 65535 && mesh.indexFormat != IndexFormat.UInt32)
            mesh.indexFormat = IndexFormat.UInt32;
        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.uv = uv;
        mesh.subMeshCount = 3;
        mesh.SetTriangles(skin, 0, false);
        mesh.SetTriangles(interior, 1, false);
        mesh.SetTriangles(badge, 2, false);
    }
}
