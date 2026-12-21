using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using NuclearOption.SavedMission;
using UnityEngine;

namespace PoeingPack;

internal static class WingStores
{
    internal const string TankKey = "YAL1_ChemicalTank";

    internal const string TwinKey = "YAL1_ALND4_Twin";

    private const string QuadKey = "cuda_htk_quad_external";

    internal static void Install(Harmony h)
    {
        h.Patch(AccessTools.Method(typeof(WeaponManager), "Awake"), null, new HarmonyMethod(typeof(WingStores), "RefreshOptionalStore"));
        h.Patch(AccessTools.Method(typeof(Hardpoint), "SpawnMount"), null, new HarmonyMethod(typeof(WingStores), "Mounted"));
        h.Patch(AccessTools.Method(typeof(Hardpoint), "RemoveMount"), new HarmonyMethod(typeof(WingStores), "Unmounting"));
        h.Patch(AccessTools.Method(typeof(WeaponManager), "RemoveWeapons"), null, new HarmonyMethod(typeof(WingStores), "ClearPylonIndicators"));
        h.Patch(AccessTools.Method(typeof(WeaponManager), "SpawnWeapons"), new HarmonyMethod(typeof(WingStores), "ExpandOldLoadout"));
    }

    private static void RefreshOptionalStore(Aircraft ___aircraft)
    {
        if ((bool)Plugin.Plane && (bool)___aircraft && !(___aircraft.definition != Plugin.Plane) && (bool)Encyclopedia.i)
        {
            AddOptionalQuad(Encyclopedia.i, ___aircraft);
        }
    }

    private static void Mounted(Hardpoint __instance, GameObject __result, Aircraft aircraft, Loadout.Mount mount)
    {
        WeaponMount weaponMount = mount.WeaponMount;
        if (!weaponMount)
            return;
        if ((bool)__result && weaponMount.jsonKey == "YAL1_ChemicalTank" && __result.TryGetComponent<ChemicalTank>(out var component))
        {
            component.Connect(aircraft.GetPowerSupply(), __instance.part);
        }
    }

    private static void Unmounting(Hardpoint __instance, GameObject ___spawnedPrefab)
    {
        if ((bool)__instance.GetMount().WeaponMount && __instance.GetMount().WeaponMount.jsonKey == "YAL1_ChemicalTank" && (bool)___spawnedPrefab && ___spawnedPrefab.TryGetComponent<ChemicalTank>(out var component))
        {
            component.Disconnect();
        }
    }

    private static void ClearPylonIndicators(WeaponManager __instance, Aircraft ___aircraft)
    {
        if ((bool)Plugin.Plane && (bool)___aircraft && ___aircraft.definition == Plugin.Plane)
        {
            __instance.HardpointsIndexes.Clear();
        }
    }

    private static void ExpandOldLoadout(Aircraft ___aircraft)
    {
        if ((bool)Plugin.Plane && (bool)___aircraft && !(___aircraft.definition != Plugin.Plane))
        {
            Loadout loadout = ___aircraft.loadout;
            if (loadout?.mounts == null || loadout.mounts.Count == 0)
            {
                ___aircraft.loadout = LoadoutFor(Encyclopedia.WeaponLookup["YAL1_Laser"]);
            }
            else if (loadout.mounts.Count == 1)
            {
                ___aircraft.loadout = LoadoutFor(loadout.mounts[0].WeaponMount);
            }
        }
    }

    internal static Loadout LoadoutFor(WeaponMount nose)
    {
        return Neptune.Load(nose, null, null, null, null);
    }

    private static WeaponMount MakeTank(Transform holder, WeaponMount pod, Material shell, Material trim)
    {
        WeaponMount weaponMount = ScriptableObject.CreateInstance<WeaponMount>();
        weaponMount.name = (weaponMount.jsonKey = "YAL1_ChemicalTank");
        weaponMount.info = ScriptableObject.CreateInstance<WeaponInfo>();
        weaponMount.info.name = "YAL1_ChemicalTank_info";
        weaponMount.mountName = (weaponMount.info.weaponName = "Chemical Tank (+3 MJ)");
        weaponMount.info.shortName = "CHEM 3 MJ";
        weaponMount.info.weaponIcon = pod.info.weaponIcon;
        weaponMount.info.description = "External chemical tank. Adds 3 MJ to the aircraft capacitor while attached.";
        weaponMount.info.useWeaponDoors = false;
        weaponMount.ammo = 1;
        weaponMount.mass = (weaponMount.emptyMass = 800f);
        weaponMount.emptyCost = 8000f;
        weaponMount.drag = (weaponMount.emptyDrag = 0.1f);
        weaponMount.RCS = (weaponMount.emptyRCS = 0.005f);
        weaponMount.prefab = new GameObject("YAL1_ChemicalTank");
        weaponMount.prefab.transform.SetParent(holder, worldPositionStays: false);
        StoreGeometry.Tank(weaponMount.prefab, shell, trim);
        weaponMount.prefab.AddComponent<ChemicalTank>();
        return weaponMount;
    }

    private static WeaponMount MakeTwin(Transform holder, WeaponMount missilePair, WeaponMount rack, Material pylonPaint)
    {
        WeaponMount weaponMount = UnityEngine.Object.Instantiate(missilePair);
        weaponMount.name = (weaponMount.jsonKey = "YAL1_ALND4_Twin");
        weaponMount.missileBay = false;
        weaponMount.emptyMass = rack.emptyMass;
        weaponMount.emptyCost = rack.emptyCost;
        weaponMount.emptyDrag = rack.emptyDrag;
        weaponMount.drag = rack.drag;
        weaponMount.emptyRCS = rack.emptyRCS;
        weaponMount.RCS = rack.RCS;
        weaponMount.prefab = UnityEngine.Object.Instantiate(rack.prefab, holder, worldPositionStays: false);
        weaponMount.prefab.name = "YAL1_ALND4_Twin";
        MountedMissile componentInChildren = missilePair.prefab.GetComponentInChildren<MountedMissile>(includeInactive: true);
        MountedMissile[] componentsInChildren = weaponMount.prefab.GetComponentsInChildren<MountedMissile>(includeInactive: true);
        foreach (MountedMissile obj in componentsInChildren)
        {
            Transform parent = obj.transform.parent;
            Vector3 localPosition = parent.localPosition;
            localPosition.x = Mathf.Sign(localPosition.x) * 0.65f;
            parent.localPosition = localPosition;
            GameObject gameObject = UnityEngine.Object.Instantiate(componentInChildren.gameObject, parent, worldPositionStays: false);
            gameObject.transform.localPosition = new Vector3(0f, -0.52f, 0.08f);
            gameObject.transform.localRotation = Quaternion.identity;
            UnityEngine.Object.DestroyImmediate(obj.gameObject);
        }
        Transform transform = weaponMount.prefab.transform.Find("pylon (1)");
        transform.GetComponent<MeshFilter>().sharedMesh = StoreGeometry.TwinCrossmember(0.65f);
        transform.GetComponent<MeshRenderer>().sharedMaterial = pylonPaint;
        weaponMount.Initialize();
        return weaponMount;
    }

    internal static WeaponMount[] Fit(Encyclopedia book, Aircraft ac, Dictionary<string, AeroPart> parts, Transform holder, HardpointSet nose, Material airframePaint)
    {
        WeaponMount weaponMount = book.weaponMounts.Single((WeaponMount m) => m.jsonKey == "JammingPod1");
        WeaponMount rack = book.weaponMounts.Single((WeaponMount m) => m.jsonKey == "AShM2_double");
        Material material = StoreGeometry.Paint("YAL-1 pylon grey", new Color(0.61f, 0.65f, 0.68f));
        Material trim = StoreGeometry.Paint("YAL-1 tank bands", new Color(0.2f, 0.24f, 0.27f));
        WeaponMount weaponMount2 = MakeTank(holder, weaponMount, material, trim);
        WeaponMount weaponMount3 = MakeTwin(holder, book.weaponMounts.Single((WeaponMount m) => m.jsonKey == "CruiseMissile20kt_internalx2"), rack, material);
        List<HardpointSet> list = new List<HardpointSet> { nose };
        bool[] array = new bool[2] { false, true };
        foreach (bool flag in array)
        {
            bool[] array2 = new bool[2] { true, false };
            foreach (bool flag2 in array2)
            {
                string text = (flag2 ? "L" : "R");
                AeroPart aeroPart = parts[(flag ? "wing2_" : "wing1_") + text];
                Transform transform = new GameObject("YAL-1 " + (flag ? "outer " : "inner ") + "pylon " + text).transform;
                transform.SetParent(aeroPart.transform, worldPositionStays: false);
                Vector3 position = new Vector3(((!flag2) ? 1 : (-1)) * (flag ? 25 : 16), flag ? (-1.27f) : (-2.04f), flag ? (-8.55f) : (-1.9f));
                transform.SetPositionAndRotation(ac.transform.TransformPoint(position), ac.transform.rotation);
                transform.gameObject.layer = aeroPart.gameObject.layer;
                transform.gameObject.AddComponent<MeshFilter>().sharedMesh = StoreGeometry.PylonMesh((flag ? 2 : 0) + ((!flag2) ? 1 : 0));
                transform.gameObject.AddComponent<MeshRenderer>().sharedMaterial = airframePaint;
                Hardpoint hardpoint = new Hardpoint
                {
                    part = aeroPart,
                    transform = transform,
                    bayDoors = Array.Empty<BayDoor>(),
                    BuiltInTurrets = Array.Empty<Turret>(),
                    BuiltInWeapons = Array.Empty<Weapon>(),
                    HardpointIndex = list.Count
                };
                Plugin.EmptyArray(hardpoint, "pylonOptions");
                list.Add(new HardpointSet
                {
                    name = (flag2 ? "Left " : "Right ") + (flag ? "outer pylon" : "inner pylon"),
                    precludingHardpointSets = new List<byte>(),
                    hardpoints = new List<Hardpoint> { hardpoint },
                    weaponOptions = new List<WeaponMount> { null, weaponMount, weaponMount2, weaponMount3 }
                });
            }
        }
        ac.weaponManager.hardpointSets = list.ToArray();
        AddOptionalQuad(book, ac);
        return new WeaponMount[2] { weaponMount2, weaponMount3 };
    }

    internal static void AddOptionalQuad(Encyclopedia book, Aircraft plane)
    {
        if (Encyclopedia.WeaponLookup == null || !Encyclopedia.WeaponLookup.TryGetValue("cuda_htk_quad_external", out var value))
        {
            value = book.weaponMounts.FirstOrDefault((WeaponMount m) => (bool)m && m.jsonKey == "cuda_htk_quad_external");
        }
        if (!value)
        {
            return;
        }
        foreach (HardpointSet item in plane.weaponManager.hardpointSets.Skip(1))
        {
            if (!item.weaponOptions.Contains(value))
            {
                item.weaponOptions.Add(value);
            }
        }
    }
}
