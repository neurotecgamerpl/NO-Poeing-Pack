using System;
using System.Collections.Generic;
using UnityEngine;

namespace PoeingPack;

internal static class StoreGeometry
{
    internal static Material Paint(string name, Color color)
    {
        Material material = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Simple Lit") ?? Shader.Find("Standard"))
        {
            name = name,
            color = color
        };
        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", color);
        }
        if (material.HasProperty("_Smoothness"))
        {
            material.SetFloat("_Smoothness", 0.27f);
        }
        return material;
    }

    internal static Mesh PylonMesh(int paintIndex)
    {
        List<Vector3> profile = new List<Vector3>();
        List<int> list = new List<int>();
        List<Vector2> uv = new List<Vector2>();
        Ring(-0.04f, 0.082f, 0.61f, -0.87f);
        Ring(0.015f, 0.104f, 0.7f, -0.93f);
        Ring(0.68f, 0.147f, 1.29f, -1.23f);
        Ring(0.8f, 0.185f, 1.33f, -1.26f);
        for (int i = 0; i < 3; i++)
        {
            for (int j = 0; j < 8; j++)
            {
                int num = i * 8 + j;
                int num2 = i * 8 + (j + 1) % 8;
                list.AddRange(new int[6]
                {
                    num,
                    num2,
                    num2 + 8,
                    num,
                    num2 + 8,
                    num + 8
                });
            }
        }
        for (int k = 1; k < 7; k++)
        {
            list.AddRange(new int[6]
            {
                0,
                k + 1,
                k,
                24,
                24 + k,
                25 + k
            });
        }
        Mesh mesh = new Mesh();
        mesh.name = "YAL-1 faired wing pylon";
        mesh.SetVertices(profile);
        mesh.SetTriangles(list, 0);
        mesh.SetUVs(0, uv);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
        void Ring(float y, float halfWidth, float leading, float trailing)
        {
            float num3 = Mathf.Min(0.06f, halfWidth * 0.4f);
            Vector2[] array = new Vector2[8]
            {
                new Vector2(0f - halfWidth + num3, leading),
                new Vector2(halfWidth - num3, leading),
                new Vector2(halfWidth, leading - 0.12f),
                new Vector2(halfWidth, trailing + 0.12f),
                new Vector2(halfWidth - num3, trailing),
                new Vector2(0f - halfWidth + num3, trailing),
                new Vector2(0f - halfWidth, trailing + 0.12f),
                new Vector2(0f - halfWidth, leading - 0.12f)
            };
            for (int l = 0; l < array.Length; l++)
            {
                Vector2 vector = array[l];
                profile.Add(new Vector3(vector.x, y, vector.y));
                uv.Add(new Vector2((4360f + 480f * (float)paintIndex + vector.y * 124f) / 8192f, 1f - (3261f + (1f - y) * 98f) / 4096f));
            }
        }
    }

    internal static Mesh TwinCrossmember(float railOffset)
    {
        List<Vector3> list = new List<Vector3>();
        List<int> list2 = new List<int>();
        Vector4[] array = new Vector4[6]
        {
            new Vector4(0f, 0.026f, -0.21f, 0.32f),
            new Vector4(0.135f, 0.026f, -0.21f, 0.32f),
            new Vector4(0.22f, -0.09f, -0.233f, 0.28f),
            new Vector4(railOffset - 0.105f, -0.16f, -0.278f, 0.24f),
            new Vector4(railOffset - 0.05f, -0.171f, -0.415f, 0.28f),
            new Vector4(railOffset + 0.055f, -0.18f, -0.415f, 0.28f)
        };
        int num = array.Length - 1;
        for (int i = -num; i <= num; i++)
        {
            Vector4 vector = array[Mathf.Abs(i)];
            float x = Mathf.Sign(i) * vector.x;
            float y = vector.y;
            float z = vector.z;
            float w = vector.w;
            list.AddRange(new Vector3[8]
            {
                new Vector3(x, z, 0f - w + 0.024f),
                new Vector3(x, z, w - 0.024f),
                new Vector3(x, z + 0.024f, w),
                new Vector3(x, y - 0.024f, w),
                new Vector3(x, y, w - 0.024f),
                new Vector3(x, y, 0f - w + 0.024f),
                new Vector3(x, y - 0.024f, 0f - w),
                new Vector3(x, z + 0.024f, 0f - w)
            });
            if (i != -num)
            {
                int num2 = (i + num - 1) * 8;
                int num3 = num2 + 8;
                for (int j = 0; j < 8; j++)
                {
                    int num4 = (j + 1) % 8;
                    list2.AddRange(new int[6]
                    {
                        num2 + j,
                        num3 + j,
                        num2 + num4,
                        num2 + num4,
                        num3 + j,
                        num3 + num4
                    });
                }
            }
        }
        int num5 = list.Count - 8;
        for (int k = 1; k < 7; k++)
        {
            list2.AddRange(new int[6]
            {
                0,
                k,
                k + 1,
                num5,
                num5 + k + 1,
                num5 + k
            });
        }
        Mesh mesh = new Mesh();
        mesh.name = "YAL-1 continuous ALND twin yoke";
        mesh.SetVertices(list);
        mesh.SetTriangles(list2, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    internal static void Tank(GameObject obj, Material shell, Material bands)
    {
        float[] array = new float[12]
        {
            -2.36f, -2.3f, -2.1f, -1.8f, -1.25f, -1.18f, 1.18f, 1.25f, 1.8f, 2.1f,
            2.3f, 2.36f
        };
        float[] array2 = new float[12]
        {
            0f, 0.12f, 0.25f, 0.37f, 0.4f, 0.4f, 0.4f, 0.4f, 0.37f, 0.25f,
            0.12f, 0f
        };
        List<Vector3> list = new List<Vector3>();
        List<int>[] array3 = new List<int>[2]
        {
            new List<int>(),
            new List<int>()
        };
        for (int i = 0; i < array.Length; i++)
        {
            for (int j = 0; j < 32; j++)
            {
                float f = MathF.PI * 2f * (float)j / 32f;
                list.Add(new Vector3(array2[i] * Mathf.Cos(f), -0.4f + array2[i] * Mathf.Sin(f), array[i]));
                if (i != array.Length - 1)
                {
                    int num = i * 32 + j;
                    int num2 = i * 32 + (j + 1) % 32;
                    array3[(i == 4 || i == 6) ? 1 : 0].AddRange(new int[6]
                    {
                        num,
                        num2,
                        num + 32,
                        num2,
                        num2 + 32,
                        num + 32
                    });
                }
            }
        }
        Mesh mesh = new Mesh
        {
            name = "Chemical tank and retaining bands"
        };
        mesh.SetVertices(list);
        mesh.subMeshCount = 2;
        for (int k = 0; k < 2; k++)
        {
            mesh.SetTriangles(array3[k], k);
        }
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        obj.AddComponent<MeshRenderer>().sharedMaterials = new Material[2] { shell, bands };
    }
}
