using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace PoeingPack;

internal sealed class Model
{
    private sealed class Section
    {
        public bool windowPane;

        public SkinKind skin;

        public bool horizontal;

        public bool vertical;

        public Vector3[] points;

        public Vector3[] normals;

        public Vector3[] hull;

        public Vector2[] uv;

        public int[] indices;

        public int[] hullIndices;
    }

    private enum SkinKind
    {
        Other,
        Shell,
        Liner,
        Frame
    }

    private readonly Dictionary<string, Section> sections = new Dictionary<string, Section>();

    private readonly Material paint;

    private static Material innerMetal;

    private static Material innerFrame;

    internal readonly List<Renderer> Exterior = new List<Renderer>();

    internal Material Paint => paint;

    internal Texture2D SkinTexture { get; }

    internal BdfInsignia Insignia
    {
        get; set;
    }

    private static Material Interior(Shader shader, bool frame)
    {
        Material material = (frame ? innerFrame : innerMetal);
        if ((bool)material)
        {
            return material;
        }
        Texture2D texture2D = Texture(frame ? "inside-ribs.png" : "inside-primer.png");
        texture2D.wrapMode = TextureWrapMode.Repeat;
        Material material2 = new Material(shader)
        {
            name = (frame ? "Poeing internal frame alloy" : "Poeing interior primer"),
            mainTexture = texture2D
        };
        if (material2.HasProperty("_BaseMap"))
        {
            material2.SetTexture("_BaseMap", texture2D);
        }
        if (material2.HasProperty("_Smoothness"))
        {
            material2.SetFloat("_Smoothness", frame ? 0.34f : 0.23f);
        }
        if (frame)
        {
            innerFrame = material2;
        }
        else
        {
            innerMetal = material2;
        }
        return material2;
    }

    private static SkinKind Classify(string k, Section section)
    {
        if (k.StartsWith("$d") && k.Length > 4 && k[3] == '_' && char.IsDigit(k[2]))
        {
            k = k.Substring(4);
        }
        if (k.StartsWith("$liner_"))
        {
            return SkinKind.Liner;
        }
        if (k.StartsWith("$inside_") || k.StartsWith("$wingframe_") || k.StartsWith("$structure_"))
        {
            return SkinKind.Frame;
        }
        section.horizontal = k.StartsWith("wing") || k.StartsWith("flap_") || k == "$flapL" || k == "$flapR" || k.StartsWith("aileron_") || k.StartsWith("$aileron") || k.StartsWith("vstab1") || k.StartsWith("stabilizer_") || k.StartsWith("elevator_") || k.StartsWith("$elevator");
        int num;
        switch (k)
        {
            default:
                if (!k.StartsWith("rudder_") && !(k == "$rudder"))
                {
                    num = ((k == "$rudderUpper") ? 1 : 0);
                    break;
                }
                goto case "hstab";
            case "hstab":
            case "fin":
            case "finTip":
                num = 1;
                break;
        }
        section.vertical = (byte)num != 0;
        if (!section.horizontal && !section.vertical)
        {
            switch (k)
            {
                default:
                    if (k.StartsWith("fuselage_"))
                    {
                        break;
                    }
                    switch (k)
                    {
                        default:
                            if (!k.StartsWith("cheek_") && !k.StartsWith("$bailDoor"))
                            {
                                return SkinKind.Other;
                            }
                            break;
                        case "Darkreach":
                        case "FastBomber1":
                        case "cockpit":
                            break;
                    }
                    break;
                case "nose":
                case "tail":
                case "tailcone":
                    break;
            }
        }
        return SkinKind.Shell;
    }

    private static Vector2 InnerUV(Section s, Vector3 p)
    {
        if (s.horizontal)
        {
            return new Vector2(p.x / 2.15f, p.z / 1.65f);
        }
        if (s.vertical)
        {
            return new Vector2(p.z / 2.15f, p.y / 1.65f);
        }
        return new Vector2((p.z + 0.12f * p.x) / 2.15f, (p.y + 0.6f * p.x + 0.1f * p.z) / 1.65f);
    }

    private static Stream Open(string key)
    {
        return typeof(Model).Assembly.GetManifestResourceStream(key) ?? throw new FileNotFoundException(key);
    }

    private static Vector3 Vec(BinaryReader r)
    {
        return new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
    }

    private static int[] Indices(BinaryReader r)
    {
        int[] array = new int[r.ReadInt32()];
        for (int i = 0; i < array.Length; i++)
        {
            array[i] = r.ReadInt32();
        }
        return array;
    }

    internal static Texture2D Texture(string fileName)
    {
        Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: true);
        using (Stream stream = Open(fileName))
        {
            using MemoryStream memoryStream = new MemoryStream();
            stream.CopyTo(memoryStream);
            byte[] data = memoryStream.ToArray();
            int markNonReadable;
            switch (fileName)
            {
                default:
                    if (!fileName.Contains("-naval") && !(fileName == "eagle.jpg"))
                    {
                        markNonReadable = ((fileName.StartsWith("inside-") || fileName.StartsWith("wear-")) ? 1 : 0);
                        break;
                    }
                    goto case "deck747.jpg";
                case "deck747.jpg":
                case "cabin.png":
                case "deck747_lights.png":
                case "cabin_lights.png":
                case "paint.png":
                case "neptune-deck.png":
                case "eagle-deck_lights.png":
                case "eagle-deck.jpg":
                case "neptune.jpg":
                    markNonReadable = 1;
                    break;
            }
            if (!texture2D.LoadImage(data, (byte)markNonReadable != 0))
            {
                throw new InvalidDataException(fileName);
            }
        }
        texture2D.wrapMode = TextureWrapMode.Clamp;
        texture2D.anisoLevel = 4;
        switch (fileName)
        {
            case "deck747.jpg":
            case "cabin.png":
            case "neptune-deck.png":
            case "eagle-deck_lights.png":
            case "eagle-deck.jpg":
            case "eagle.jpg":
            case "neptune.jpg":
                texture2D.filterMode = FilterMode.Trilinear;
                texture2D.anisoLevel = 8;
                texture2D.mipMapBias = -0.35f;
                break;
        }
        return texture2D;
    }

    internal Model(string geometry = "shape.bin", string surface = "paint.png", Texture2D existingTexture = null)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Simple Lit") ?? Shader.Find("Standard");
        if (!shader)
        {
            throw new InvalidOperationException("Aircraft surface shader unavailable");
        }
        paint = new Material(shader)
        {
            name = "YAL-1 " + surface
        };
        Texture2D texture2D = (existingTexture ? existingTexture : Texture(surface));
        SkinTexture = texture2D;
        paint.mainTexture = texture2D;
        if (paint.HasProperty("_BaseMap"))
        {
            paint.SetTexture("_BaseMap", texture2D);
        }
        if (paint.HasProperty("_BaseColor"))
        {
            paint.SetColor("_BaseColor", Color.white);
        }
        if (paint.HasProperty("_Smoothness"))
        {
            paint.SetFloat("_Smoothness", 0.27f);
        }
        if ((surface == "cabin.png" || surface == "deck747.jpg" || (surface == "eagle-deck.jpg" && typeof(Model).Assembly.GetManifestResourceInfo("eagle-deck_lights.png") != null)) && paint.HasProperty("_EmissionMap"))
        {
            paint.SetTexture("_EmissionMap", Texture(Path.GetFileNameWithoutExtension(surface) + "_lights.png"));
            paint.SetColor("_EmissionColor", Color.white);
            paint.EnableKeyword("_EMISSION");
        }
        using BinaryReader binaryReader = new BinaryReader(Open(geometry));
        if (new string(binaryReader.ReadChars(4)) != "YAL1")
        {
            throw new InvalidDataException("airframe header");
        }
        int num = binaryReader.ReadInt32();
        for (int i = 0; i < num; i++)
        {
            string text = binaryReader.ReadString();
            int num2 = binaryReader.ReadInt32();
            Section section = new Section
            {
                points = new Vector3[num2],
                normals = new Vector3[num2],
                uv = new Vector2[num2]
            };
            switch (geometry)
            {
                case "shape.bin":
                case "neptune.bin":
                case "eagle.bin":
                    section.skin = Classify(text, section);
                    break;
            }
            section.windowPane = text.EndsWith("$glass", StringComparison.Ordinal);
            for (int j = 0; j < num2; j++)
            {
                section.points[j] = Vec(binaryReader);
                section.normals[j] = Vec(binaryReader);
                section.uv[j] = new Vector2(binaryReader.ReadSingle(), binaryReader.ReadSingle());
            }
            section.indices = Indices(binaryReader);
            section.hull = new Vector3[binaryReader.ReadInt32()];
            for (int k = 0; k < section.hull.Length; k++)
            {
                section.hull[k] = Vec(binaryReader);
            }
            section.hullIndices = Indices(binaryReader);
            sections.Add(text, section);
        }
    }

    private Mesh Build(Section s, Transform from, Transform to, string name, bool collider)
    {
        Mesh mesh = new Mesh
        {
            name = name
        };
        Matrix4x4 matrix4x = to.worldToLocalMatrix * from.localToWorldMatrix;
        Vector3[] array = (collider ? s.hull : s.points);
        Vector3[] array2 = new Vector3[array.Length];
        for (int i = 0; i < array2.Length; i++)
        {
            array2[i] = matrix4x.MultiplyPoint3x4(array[i]);
        }
        if (collider)
        {
            mesh.vertices = array2;
            mesh.triangles = s.hullIndices;
        }
        else
        {
            int num = array2.Length;
            Array.Resize(ref array2, num * 2);
            Array.Copy(array2, 0, array2, num, num);
            if (array2.Length > 65535)
            {
                mesh.indexFormat = IndexFormat.UInt32;
            }
            Matrix4x4 transpose = matrix4x.inverse.transpose;
            Vector3[] array3 = new Vector3[num * 2];
            Vector2[] array4 = new Vector2[num * 2];
            for (int j = 0; j < num; j++)
            {
                array3[j] = transpose.MultiplyVector(s.normals[j]).normalized;
                array3[j + num] = -array3[j];
                array4[j] = ((s.skin == SkinKind.Liner || s.skin == SkinKind.Frame) ? InnerUV(s, s.points[j]) : s.uv[j]);
                array4[j + num] = ((s.skin == SkinKind.Shell) ? InnerUV(s, s.points[j]) : array4[j]);
            }
            int[] array5 = new int[s.indices.Length * 2];
            Array.Copy(s.indices, array5, s.indices.Length);
            int num2 = 0;
            int num3 = s.indices.Length;
            while (num2 < s.indices.Length)
            {
                array5[num3] = s.indices[num2] + num;
                array5[num3 + 1] = s.indices[num2 + 2] + num;
                array5[num3 + 2] = s.indices[num2 + 1] + num;
                num2 += 3;
                num3 += 3;
            }
            mesh.vertices = array2;
            mesh.normals = array3;
            mesh.uv = array4;
            if (s.windowPane || s.skin == SkinKind.Shell)
            {
                int num4 = s.indices.Length;
                mesh.subMeshCount = 2;
                mesh.SetTriangles(array5, 0, num4, 0, calculateBounds: false);
                mesh.SetTriangles(array5, num4, num4, 1, calculateBounds: false);
                if (Insignia != null && s.skin == SkinKind.Shell)
                {
                    int split = name.IndexOf(" damage ", StringComparison.Ordinal);
                    Insignia.Apply(mesh, split < 0 ? name : name.Substring(0, split), s.points, s.normals, array2, array3, array4, s.indices);
                }
            }
            else
            {
                mesh.triangles = array5;
            }
        }
        mesh.RecalculateBounds();
        return mesh;
    }

    private Renderer Show(Section s, Transform coords, Transform target, string name)
    {
        GameObject gameObject = new GameObject((paint.name.Contains("neptune") ? "P-5 " : (paint.name.Contains("eagle") ? "E-9 " : "YAL-1 ")) + name);
        gameObject.layer = target.gameObject.layer;
        gameObject.transform.SetParent(target, worldPositionStays: false);
        gameObject.AddComponent<MeshFilter>().sharedMesh = Build(s, coords, gameObject.transform, name, collider: false);
        MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
        if (s.skin == SkinKind.Shell)
        {
            Material inside = Interior(paint.shader, frame: false);
            meshRenderer.sharedMaterials = Insignia != null && gameObject.GetComponent<MeshFilter>().sharedMesh.subMeshCount == 3
                ? new[] { paint, inside, Insignia.Paint }
                : new[] { paint, inside };
        }
        else if (s.skin == SkinKind.Liner || s.skin == SkinKind.Frame)
        {
            meshRenderer.sharedMaterial = Interior(paint.shader, s.skin == SkinKind.Frame);
        }
        else
        {
            meshRenderer.sharedMaterial = paint;
        }
        return meshRenderer;
    }

    private Transform Hinge(string name, Transform body, Transform parent, float intercept, float slope)
    {
        Vector3[] line = sections[name].points.Where((Vector3 v) => Mathf.Abs(v.z - (intercept + 5.33f) * 0.9847095f - slope * Mathf.Abs(v.x)) < 0.035f).ToArray();
        if (line.Length < 2)
        {
            throw new InvalidDataException("No hinge along " + name);
        }
        float arg = line.Min((Vector3 v) => v.x);
        float arg2 = line.Max((Vector3 v) => v.x);
        Func<float, Vector3> obj = delegate (float x)
        {
            Vector3[] array = line.Where((Vector3 v) => Mathf.Abs(v.x - x) < 0.06f).ToArray();
            return array.Aggregate(Vector3.zero, (Vector3 a, Vector3 v) => a + v) / array.Length;
        };
        Vector3 vector = obj(arg);
        Vector3 normalized = (obj(arg2) - vector).normalized;
        Transform transform = new GameObject("hinge " + name).transform;
        transform.SetParent(parent, worldPositionStays: false);
        transform.position = body.TransformPoint(vector);
        transform.rotation = body.rotation * Quaternion.LookRotation(Vector3.Cross(normalized, Vector3.up), Vector3.Cross(Vector3.Cross(normalized, Vector3.up), normalized));
        Transform transform2 = new GameObject("moving " + name).transform;
        transform2.SetParent(transform, worldPositionStays: false);
        return transform2;
    }

    internal void FitMechanisms(Aircraft ac, Dictionary<string, AeroPart> parts)
    {
        foreach (KeyValuePair<string, AeroPart> part in parts)
        {
            if (sections.TryGetValue("$inside_" + part.Key, out var value))
            {
                Exterior.Add(Show(value, ac.transform, part.Value.transform, "internal frames " + part.Key));
            }
        }
        foreach (KeyValuePair<string, AeroPart> part2 in parts)
        {
            if (sections.TryGetValue("$liner_" + part2.Key, out var value2))
            {
                Renderer renderer = Show(value2, ac.transform, part2.Value.transform, "inner skin " + part2.Key);
                Exterior.Add(renderer);
                BindDamage(part2.Value, "$liner_" + part2.Key, ac.transform, renderer);
            }
        }
        foreach (KeyValuePair<string, AeroPart> part3 in parts)
        {
            if (sections.TryGetValue("$wingframe_" + part3.Key, out var value3))
            {
                Exterior.Add(Show(value3, ac.transform, part3.Value.transform, "wing spars and ribs " + part3.Key));
            }
        }
        Exterior.Add(Install("$socket", ac.transform, parts["nose"].transform, "fixed turret socket"));
        Turbofan[] componentsInChildren = ac.GetComponentsInChildren<Turbofan>(includeInactive: true);
        foreach (Turbofan turbofan in componentsInChildren)
        {
            int num = turbofan.name[turbofan.name.Length - 1] - 48;
            bool flag = num == 1 || num == 4;
            int num2 = ((num >= 3) ? 1 : (-1));
            Transform transform = new GameObject("fan shaft " + num).transform;
            transform.SetParent(turbofan.transform.parent, worldPositionStays: false);
            Vector3 position = new Vector3((float)num2 * (flag ? 21.00488f : 11.87828f), (flag ? 1.33729f : 0.39821f) - 3.9f, (flag ? (-4.8436f) : 4.2325f) + 5.33f) * 0.9847095f;
            Vector3 forward = new Vector3((float)(-num2) * 0.0167f, 0.01794f, 0.9997f);
            transform.SetPositionAndRotation(ac.transform.TransformPoint(position), ac.transform.rotation * Quaternion.LookRotation(forward, Vector3.up));
            transform.gameObject.AddComponent<FanRotor>().engine = turbofan;
            Exterior.Add(Install("$fan" + num, ac.transform, transform, "fan rotor " + num));
        }
        string[] array = new string[2] { "L", "R" };
        foreach (string text in array)
        {
            AeroPart aeroPart = parts["wing1_" + text];
            TransportSpoilers transportSpoilers = aeroPart.gameObject.AddComponent<TransportSpoilers>();
            transportSpoilers.aircraft = ac;
            transportSpoilers.part = aeroPart;
            transportSpoilers.panels = new Transform[5];
            transportSpoilers.pins = new Transform[5];
            transportSpoilers.links = new Transform[5];
            transportSpoilers.linkLengths = new float[5];
            for (int j = 0; j < 5; j++)
            {
                string text2 = text + j;
                string text3 = "$spoiler" + text2;
                Transform transform2 = Hinge(text3, ac.transform, aeroPart.transform, 2.4f, -0.54f);
                transportSpoilers.panels[j] = transform2;
                Renderer renderer2 = Install(text3, ac.transform, transform2, "spoiler " + text2);
                Exterior.Add(renderer2);
                BindDamage(aeroPart, text3, ac.transform, renderer2);
                Exterior.Add(Install("$well" + text2, ac.transform, aeroPart.transform, "spoiler recess " + text2));
                Section rod = sections["$link" + text2];
                float arg = rod.points.Max((Vector3 v) => v.z);
                float arg2 = rod.points.Min((Vector3 v) => v.z);
                Func<float, Vector3> obj = delegate (float z)
                {
                    Vector3[] array2 = rod.points.Where((Vector3 v) => Mathf.Abs(v.z - z) < 0.009f).ToArray();
                    return array2.Aggregate(Vector3.zero, (Vector3 a, Vector3 v) => a + v) / array2.Length;
                };
                Vector3 vector = obj(arg);
                Vector3 vector2 = obj(arg2);
                Transform transform3 = new GameObject("spoiler pin").transform;
                transform3.SetParent(transform2, worldPositionStays: false);
                transform3.position = ac.transform.TransformPoint(vector2);
                Transform transform4 = new GameObject("spoiler piston").transform;
                transform4.SetParent(aeroPart.transform, worldPositionStays: false);
                transform4.SetPositionAndRotation(ac.transform.TransformPoint(vector), ac.transform.rotation * Quaternion.LookRotation(vector2 - vector, Vector3.up));
                transportSpoilers.pins[j] = transform3;
                transportSpoilers.links[j] = transform4;
                transportSpoilers.linkLengths[j] = (vector - vector2).magnitude;
                Exterior.Add(Install("$link" + text2, ac.transform, transform4, "spoiler actuator " + text2));
            }
            ControlSurface component = parts["wingtip_" + text].GetComponent<ControlSurface>();
            if ((bool)component)
            {
                Plugin.Set(component, "maxSplit", 0f);
                Plugin.Set(component, "splitDrag", 0f);
            }
        }
    }

    internal void FitPart(AeroPart part, Transform body, string name)
    {
        if (!sections.TryGetValue(name, out var value))
        {
            return;
        }
        Transform transform = part.transform;
        ControlSurface component = part.GetComponent<ControlSurface>();
        if ((bool)component && (name.StartsWith("aileron_") || name.StartsWith("elevator_")))
        {
            Transform transform2 = Plugin.Get<GameObject>(component, "visibleMesh").transform;
            bool flag = name.StartsWith("elevator_");
            transform = Hinge(name, body, part.transform, flag ? (-34.19f) : (-0.025f), flag ? (-0.49f) : (-0.623f));
            MovingSurface movingSurface = transform.gameObject.AddComponent<MovingSurface>();
            movingSurface.driver = transform2;
            movingSurface.neutral = transform2.localRotation;
            movingSurface.handedness = Mathf.Sign(Vector3.Dot(transform2.right, body.right));
            if (flag)
            {
                Plugin.Set(component, "rollRange", 0f);
            }
        }
        else if (name.StartsWith("rudder_"))
        {
            Aircraft componentInParent = part.GetComponentInParent<Aircraft>();
            transform = Neptune.Pivot(body, part.transform, "YAL-1 rudder hinge", new Vector3(0f, 7.7f, -30.635f));
            TransportRudder transportRudder = transform.gameObject.AddComponent<TransportRudder>();
            transportRudder.aircraft = componentInParent;
            transportRudder.rest = transform.localRotation;
        }
        else if ((bool)component)
        {
            GameObject gameObject = Plugin.Get<GameObject>(component, "visibleMesh");
            if ((bool)gameObject)
            {
                transform = gameObject.transform;
            }
        }
        Renderer renderer = Show(value, body, transform, name);
        Exterior.Add(renderer);
        BindDamage(part, name, body, renderer);
        MeshCollider component2 = part.GetComponent<MeshCollider>();
        if ((bool)component2 && value.hullIndices.Length != 0)
        {
            component2.sharedMesh = Build(value, body, part.transform, name + " hull", collider: true);
            component2.convex = true;
        }
    }

    internal Vector3 SurfacePoint(string key, Vector3 guess)
    {
        return sections[key].points.OrderBy((Vector3 p) => (p - guess).sqrMagnitude).First();
    }

    internal Vector3[] Markers(string key)
    {
        return sections[key].points;
    }

    internal bool Has(string key)
    {
        return sections.ContainsKey(key);
    }

    internal void InstallHull(string key, Transform coords, AeroPart owner)
    {
        if (sections.TryGetValue(key, out var value) && value.hullIndices.Length != 0)
        {
            MeshCollider component = owner.GetComponent<MeshCollider>();
            if ((bool)component)
            {
                component.sharedMesh = Build(value, coords, owner.transform, key + " hull", collider: true);
                component.convex = true;
            }
        }
    }

    internal void BindDamage(AeroPart owner, string key, Transform coords, Renderer renderer)
    {
        if (sections.ContainsKey("$d1_" + key))
        {
            DamageSkin damageSkin = owner.GetComponent<DamageSkin>() ?? owner.gameObject.AddComponent<DamageSkin>();
            MeshFilter component = renderer.GetComponent<MeshFilter>();
            int num = damageSkin.filters.Length;
            Array.Resize(ref damageSkin.filters, num + 1);
            Array.Resize(ref damageSkin.variants, (num + 1) * 7);
            damageSkin.filters[num] = component;
            damageSkin.variants[num * 7] = component.sharedMesh;
            for (int i = 1; i < 7; i++)
            {
                Section s = sections["$d" + i + "_" + key];
                damageSkin.variants[num * 7 + i] = Build(s, coords, component.transform, key + " damage " + i, collider: false);
            }
        }
    }

    internal Renderer CabinPart(string name, Transform coords, Transform target)
    {
        return Show(sections[name], coords, target, name);
    }

    internal Mesh ExteriorCabinMesh(string key, Transform deck, Transform target, Mesh original)
    {
        if (!sections.TryGetValue("$outside " + key, out var value))
        {
            return original;
        }
        return Build(value, deck, target, key + " exterior", collider: false);
    }

    internal Renderer Install(string section, Transform coords, Transform parent, string name)
    {
        return Show(sections[section], coords, parent, name);
    }

    internal void FitLights(Aircraft ac)
    {
        NavLights[] componentsInChildren = ac.GetComponentsInChildren<NavLights>(includeInactive: true);
        for (int i = 0; i < componentsInChildren.Length; i++)
        {
            foreach (object item in Plugin.Get<Array>(componentsInChildren[i], "navLights"))
            {
                Renderer renderer = Plugin.Get<Renderer>(item, "renderer");
                if (renderer.name == "gearlight_F")
                {
                    TransportGear transportGear = ac.GetComponentsInChildren<TransportGear>(includeInactive: true).Single((TransportGear r) => r.nose);
                    Vector3 position = sections["$strutN"].points.OrderBy((Vector3 v) => (v - new Vector3(0f, -3.86f, 27.28f)).sqrMagnitude).First();
                    renderer.transform.SetParent(transportGear.leg, worldPositionStays: true);
                    renderer.transform.SetPositionAndRotation(ac.transform.TransformPoint(position), ac.transform.rotation * Quaternion.Euler(8f, 0f, 0f));
                }
                else
                {
                    if (renderer.name != "navlight_L" && renderer.name != "navlight_R")
                    {
                        continue;
                    }
                    bool flag = renderer.name.EndsWith("_L");
                    string text = (flag ? "L" : "R");
                    Transform transform = Plugin.Get<UnitPart>(item, "part").transform;
                    Vector3 guess = new Vector3(flag ? (-31.31f) : 31.31f, -0.022f, -12.017f);
                    Vector3 position2 = sections["wingtip_" + text].points.OrderBy((Vector3 v) => (v - guess).sqrMagnitude).First();
                    renderer.transform.SetParent(transform, worldPositionStays: false);
                    renderer.transform.localScale = Vector3.one;
                    renderer.transform.SetPositionAndRotation(ac.transform.TransformPoint(position2), ac.transform.rotation);
                    renderer.GetComponent<MeshFilter>().sharedMesh = Build(sections["$navlens"], renderer.transform, renderer.transform, renderer.name, collider: false);
                    GameObject[] array = Plugin.Get<GameObject[]>(item, "objects");
                    foreach (GameObject obj in array)
                    {
                        obj.transform.SetParent(renderer.transform, worldPositionStays: true);
                        obj.transform.localPosition = Vector3.zero;
                        if (obj.TryGetComponent<ParticleSystem>(out var component))
                        {
                            ParticleSystem.ShapeModule shape = component.shape;
                            shape.position = Vector3.zero;
                        }
                    }
                }
            }
        }
    }

    internal void AttachTurret(Transform aim)
    {
        NoseGimbal noseGimbal = aim.parent.gameObject.AddComponent<NoseGimbal>();
        noseGimbal.direction = aim;
        noseGimbal.laser = aim.GetComponentInParent<Laser>(includeInactive: true);
        Transform transform = new GameObject("YAL-1 turret base").transform;
        transform.SetParent(aim.parent, worldPositionStays: false);
        transform.SetPositionAndRotation(aim.position, aim.rotation);
        Transform transform2 = new GameObject("YAL-1 azimuth").transform;
        transform2.SetParent(transform, worldPositionStays: false);
        Transform transform3 = new GameObject("YAL-1 elevation").transform;
        transform3.SetParent(transform2, worldPositionStays: false);
        noseGimbal.frame = transform;
        noseGimbal.carrier = transform2;
        noseGimbal.ball = transform3;
        noseGimbal.beam = Plugin.Get<Renderer>(noseGimbal.laser, "beamRenderer");
        noseGimbal.beam.transform.position = aim.TransformPoint(Vector3.forward * 0.414f);
        Install("$carrier", transform, transform2, "turret carrier");
        Install("$turret", transform, transform3, "optical turret");
    }
}
