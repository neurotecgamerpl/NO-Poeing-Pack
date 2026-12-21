using System.Collections.Generic;
using UnityEngine;

namespace PoeingPack;

internal static class MakoBay
{
    private static readonly Vector3 clearSize = new Vector3(1.82f, 1.42f, 7.05f);

    private static readonly Vector3 center = new Vector3(0f, -0.03f, 0f);

    internal static List<WeaponMount> Build(Encyclopedia book, Transform holder)
    {
        List<WeaponMount> list = new List<WeaponMount> { null };
        string[] array = new string[7] { "bomb_250_internal", "bomb_125_internalx2", "bomb_500_internal", "bomb_glide1_double_inernal", "bomb_250_glide_internal", "bomb_500_glide_internalx1", "bomb_cluster1_single_internal" };
        foreach (string text in array)
        {
            WeaponMount weaponMount = Encyclopedia.WeaponLookup[text];
            WeaponMount weaponMount2 = Object.Instantiate(weaponMount);
            weaponMount2.name = (weaponMount2.jsonKey = "P5_Mako_Bay_" + text);
            weaponMount2.prefab = new GameObject(weaponMount2.jsonKey);
            weaponMount2.prefab.transform.SetParent(holder, worldPositionStays: false);
            MountedMissile componentInChildren = weaponMount.prefab.GetComponentInChildren<MountedMissile>(includeInactive: true);
            Bounds bounds = MountedBounds(componentInChildren, weaponMount.info);
            Vector3 vector = bounds.size + new Vector3(0.045f, 0.065f, 0.09f);
            int num = Mathf.Max(1, Mathf.FloorToInt((clearSize.x + 0.045f) / vector.x));
            int num2 = Mathf.Max(1, Mathf.FloorToInt((clearSize.z + 0.09f) / vector.z));
            int num3 = Mathf.Clamp(Mathf.FloorToInt((clearSize.y + 0.065f) / vector.y), 1, 2);
            weaponMount2.sortWeapons = false;
            for (int j = 0; j < num3; j++)
            {
                for (int k = 0; k < num2; k++)
                {
                    for (int l = 0; l < num; l++)
                    {
                        int i2 = ((l % 2 == 0) ? (l / 2) : (num - 1 - l / 2));
                        GameObject gameObject = Object.Instantiate(componentInChildren.gameObject, weaponMount2.prefab.transform, worldPositionStays: false);
                        gameObject.GetComponent<MountedMissile>().priority = (j * num2 + k) * num + l;
                        gameObject.transform.localRotation = Quaternion.identity;
                        gameObject.transform.localPosition = center - bounds.center + new Vector3(Spread(i2, num, clearSize.x - bounds.size.x), Spread(j, num3, Mathf.Min(0.65f, clearSize.y - bounds.size.y)), Spread(k, num2, clearSize.z - bounds.size.z));
                    }
                }
            }
            weaponMount2.ammo = num * num2 * num3;
            weaponMount2.Initialize();
            weaponMount2.mountName = weaponMount2.info.weaponName + " ×" + weaponMount2.ammo;
            book.weaponMounts.Add(weaponMount2);
            Encyclopedia.WeaponLookup.Add(weaponMount2.jsonKey, weaponMount2);
            ((INetworkDefinition)weaponMount2).LookupIndex = book.IndexLookup.Count;
            book.IndexLookup.Add(weaponMount2);
            list.Add(weaponMount2);
        }
        return list;
    }

    private static float Spread(int i, int count, float span)
    {
        if (count >= 2)
        {
            return span * ((float)i / (float)(count - 1) - 0.5f);
        }
        return 0f;
    }

    private static Bounds MountedBounds(MountedMissile round, WeaponInfo info)
    {
        CapsuleCollider componentInChildren = info.weaponPrefab.GetComponentInChildren<CapsuleCollider>(includeInactive: true);
        Bounds bounds = default(Bounds);
        bool first = true;
        Vector3 size = Vector3.one * componentInChildren.radius * 2f;
        size[componentInChildren.direction] = Mathf.Max(componentInChildren.height, 2f * componentInChildren.radius);
        Include(info.weaponPrefab.transform, componentInChildren.transform, new Bounds(componentInChildren.center, size));
        MeshFilter[] componentsInChildren = round.GetComponentsInChildren<MeshFilter>(includeInactive: true);
        foreach (MeshFilter meshFilter in componentsInChildren)
        {
            if ((bool)meshFilter.sharedMesh && meshFilter.TryGetComponent<Renderer>(out var component) && component.enabled && meshFilter.gameObject.activeSelf && !meshFilter.GetComponentInParent<ParticleSystem>())
            {
                Include(round.transform, meshFilter.transform, meshFilter.sharedMesh.bounds);
            }
        }
        return bounds;
        void Include(Transform frame, Transform child, Bounds box)
        {
            for (int j = 0; j < 8; j++)
            {
                Vector3 b = new Vector3(((j & 1) != 0) ? 1 : (-1), ((j & 2) != 0) ? 1 : (-1), ((j & 4) != 0) ? 1 : (-1));
                Vector3 point = frame.InverseTransformPoint(child.TransformPoint(box.center + Vector3.Scale(box.extents, b)));
                if (first)
                {
                    bounds = new Bounds(point, Vector3.zero);
                    first = false;
                }
                else
                {
                    bounds.Encapsulate(point);
                }
            }
        }
    }
}
