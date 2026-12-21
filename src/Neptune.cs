using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Bootstrap;
using HarmonyLib;
using Mirage;
using NuclearOption.SavedMission;
using UnityEngine;

namespace PoeingPack;

internal static class Neptune
{
    internal const string Key = "P5_Mako";

    private const string HydraPlugin = "com.mursisru.mk88hydra";

    private const string HydraMount = "MissilePack_MK54_Torpedo_double";

    private const int NetworkHash = 1345670736;

    internal static AircraftDefinition Plane;

    private static NeptuneAddonCheck watcher;

    private static bool hydraInstalled;

    private static WeaponMount linked;

    internal static Vector3 Point(float x, float along, float up)
    {
        return new Vector3(x - 0.015f, up - 2.45f, along - 2f);
    }

    internal static Transform Pivot(Transform root, Transform parent, string name, Vector3 station)
    {
        Transform transform = new GameObject(name).transform;
        transform.gameObject.layer = parent.gameObject.layer;
        transform.SetParent(parent, worldPositionStays: false);
        transform.SetPositionAndRotation(root.TransformPoint(station), root.rotation);
        return transform;
    }

    internal static void Install(Harmony h)
    {
        h.Patch(AccessTools.Method(typeof(Aircraft), "SetComplexPhysics"), null, new HarmonyMethod(typeof(NeptuneAirframe), "BalanceParts"));
        h.Patch(AccessTools.Method(typeof(Hardpoint), "SpawnMount"), null, new HarmonyMethod(typeof(Neptune), "ShowBayLoad"));
        h.Patch(AccessTools.Method(typeof(WeaponManager), "Awake"), null, new HarmonyMethod(typeof(Neptune), "RefreshAircraft"));
        h.Patch(AccessTools.Method(typeof(WeaponManager), "RemoveWeapons"), null, new HarmonyMethod(typeof(Neptune), "AfterRearm"));
    }

    private static void ShowBayLoad(Aircraft aircraft, Hardpoint __instance, Loadout.Mount mount, GameObject __result)
    {
        var weaponMount = mount.WeaponMount;
        if (!weaponMount)
            return;
        if (!Plane || aircraft.definition != Plane || !__result)
        {
            return;
        }
        if (__instance.HardpointIndex != 4)
        {
            if (weaponMount.jsonKey == "MissilePack_MK54_Torpedo_single")
            {
                Weapon[] componentsInChildren = __result.GetComponentsInChildren<Weapon>(includeInactive: true);
                for (int i = 0; i < componentsInChildren.Length; i++)
                {
                    NeptuneBayLoad.ShowHydra(componentsInChildren[i]);
                }
            }
            return;
        }
        NeptuneBayLoad neptuneBayLoad = __result.AddComponent<NeptuneBayLoad>();
        neptuneBayLoad.manager = aircraft.weaponManager;
        neptuneBayLoad.doors = __instance.bayDoors;
        neptuneBayLoad.rounds = __result.GetComponentsInChildren<Weapon>(includeInactive: true);
        if (weaponMount.jsonKey == "MissilePack_MK54_Torpedo_double")
        {
            Weapon[] rounds = neptuneBayLoad.rounds;
            for (int j = 0; j < rounds.Length; j++)
            {
                NeptuneBayLoad.ShowHydra(rounds[j]);
            }
        }
    }

    private static void AfterRearm(WeaponManager __instance, Aircraft ___aircraft)
    {
        if ((bool)Plane && (bool)___aircraft && ___aircraft.definition == Plane)
        {
            __instance.HardpointsIndexes.Clear();
        }
    }

    private static void RefreshAircraft(Aircraft ___aircraft)
    {
        if ((bool)Plane && (bool)___aircraft && ___aircraft.definition == Plane)
        {
            AttachHydra(___aircraft);
        }
    }

    internal static bool RefreshWhenReady()
    {
        if (hydraInstalled && (bool)Plane)
        {
            return AttachHydra(Plane.unitPrefab.GetComponent<Aircraft>());
        }
        return true;
    }

    internal static Loadout Load(params WeaponMount[] weapons)
    {
        var result = new Loadout(weapons.Select(Loadout.Mount.FromWeaponMountSafe).ToList());
        result.DebugCopyRuntimeToInspector();
        return result;
    }

    private static bool AttachHydra(Aircraft ac)
    {
        if (!hydraInstalled || Encyclopedia.WeaponLookup == null)
        {
            return false;
        }
        WeaponMount value;
        bool flag = Encyclopedia.WeaponLookup.TryGetValue("MissilePack_MK54_Torpedo_single", out value) && (bool)value && (bool)value.prefab && value.ammo == 1;
        if (flag)
        {
            foreach (HardpointSet item in ac.weaponManager.hardpointSets.Take(4))
            {
                if (!item.weaponOptions.Contains(value))
                {
                    item.weaponOptions.Add(value);
                }
            }
        }
        WeaponMount value2;
        bool flag2 = Encyclopedia.WeaponLookup.TryGetValue("MissilePack_MK54_Torpedo_double", out value2) && (bool)value2 && (bool)value2.prefab && value2.ammo == 2;
        if (flag2)
        {
            HardpointSet hardpointSet = ac.weaponManager.hardpointSets[4];
            if (!hardpointSet.weaponOptions.Contains(value2))
            {
                hardpointSet.weaponOptions.Add(value2);
            }
            if ((bool)Plane && Plane.unitPrefab == ac.gameObject && linked != value2)
            {
                AircraftParameters aircraftParameters = Plane.aircraftParameters;
                Loadout loadout = Load(Encyclopedia.WeaponLookup["AShM1_single"], Encyclopedia.WeaponLookup["AShM1_single"], null, null, value2);

                aircraftParameters.StandardLoadouts = aircraftParameters.StandardLoadouts.Concat(new StandardLoadout[1]
                {
                    new StandardLoadout
                    {
                        Name = "Maritime Patrol / Mk-88 Hydra",
                        FuelRatio = 0.7f,
                        loadout = loadout
                    }
                }).ToArray();
                linked = value2;
                Plugin.Log.LogInfo("P-5 Mako: linked the installed MK-88 Hydra double bay mount.");
            }
        }
        return flag && flag2;
    }

    private static HardpointSet Station(string name, AeroPart owner, Transform t, int id, List<WeaponMount> options, BayDoor[] doors)
    {
        Hardpoint hardpoint = new Hardpoint
        {
            part = owner,
            transform = t,
            HardpointIndex = id,
            bayDoors = doors,
            doorOpenDuration = 4f,
            BuiltInWeapons = Array.Empty<Weapon>(),
            BuiltInTurrets = Array.Empty<Turret>()
        };
        Plugin.EmptyArray(hardpoint, "pylonOptions");
        return new HardpointSet
        {
            name = name,
            hardpoints = new List<Hardpoint> { hardpoint },
            precludingHardpointSets = new List<byte>(),
            weaponOptions = new List<WeaponMount>(options)
        };
    }

    private static void Equip(Encyclopedia book, Aircraft ac, AircraftDefinition def, Dictionary<string, AeroPart> parts, Model model, Model fittings)
    {
        Dictionary<string, WeaponMount> weaponLookup = Encyclopedia.WeaponLookup;
        List<WeaponMount> list = new List<WeaponMount>
        {
            null,
            weaponLookup["AShM1_single"],
            weaponLookup["AShM2_single"],
            weaponLookup["bomb_250_glide_single"]
        };
        List<HardpointSet> list2 = new List<HardpointSet>();
        bool[] array = new bool[2] { false, true };
        foreach (bool flag in array)
        {
            bool[] array2 = new bool[2] { true, false };
            foreach (bool flag2 in array2)
            {
                int num = ((!flag2) ? 1 : (-1));
                string text = (flag2 ? "L" : "R");
                string text2 = (flag ? "outer" : "inner");
                AeroPart aeroPart = parts[(flag ? "wing2_" : "wing1a_") + text];
                Vector3 station = Point((float)num * (flag ? 11.55f : 7.9f), flag ? (-2.18f) : (-0.45f), flag ? 1.944f : 1.505f);
                Transform t = Pivot(ac.transform, aeroPart.transform, "P-5 " + text2 + " mount " + text, station);
                model.Install("$pylon" + text2 + text, ac.transform, aeroPart.transform, text2 + " pylon " + text);
                list2.Add(Station((flag2 ? "Left " : "Right ") + text2 + " pylon", aeroPart, t, list2.Count, list, Array.Empty<BayDoor>()));
            }
        }
        AeroPart aeroPart2 = parts["fuselage_R"];
        fittings.Install("bay lining", ac.transform, aeroPart2.transform, "maritime bay lining");
        BayDoor[] doors = new BayDoor[2]
        {
            NeptuneBayDoor.Fit(ac, aeroPart2, model, fittings, -1),
            NeptuneBayDoor.Fit(ac, aeroPart2, model, fittings, 1)
        };
        Transform t2 = Pivot(ac.transform, aeroPart2.transform, "P-5 internal rack", Point(0.015f, -6.21f, 1.24f));
        List<WeaponMount> list3 = MakoBay.Build(book, ac.transform.parent);
        WeaponMount weaponMount = list3[1];
        list2.Add(Station("Maritime weapons bay", aeroPart2, t2, 4, list3, doors));
        ac.weaponManager.hardpointSets = list2.ToArray();
        Loadout loadout = Load(null, null, null, null, null);
        Loadout loadout2 = Load(list[1], list[1], list[1], list[1], null);
        Loadout loadout3 = Load(list[2], list[2], list[3], list[3], weaponMount);
        def.aircraftParameters.DefaultPlayerLoadout = loadout;
        ac.loadout = loadout.Clone();
        def.aircraftParameters.StandardLoadouts = new StandardLoadout[3]
        {
            new StandardLoadout
            {
                Name = "Anti-Surface Warfare",
                FuelRatio = 0.65f,
                loadout = loadout2
            },
            new StandardLoadout
            {
                Name = "Coastal Strike",
                FuelRatio = 0.6f,
                loadout = loadout3
            },
            new StandardLoadout
            {
                Name = "Patrol / Clean",
                FuelRatio = 0.85f,
                loadout = loadout
            }
        };
    }

    internal static void Register(Encyclopedia book)
    {
        hydraInstalled = Chainloader.PluginInfos.ContainsKey("com.mursisru.mk88hydra");
        AircraftDefinition aircraftDefinition = book.aircraft.FirstOrDefault((AircraftDefinition x) => (bool)x && x.jsonKey == "P5_Mako");
        if ((bool)aircraftDefinition)
        {
            if (aircraftDefinition == Plane)
            {
                AttachHydra(aircraftDefinition.unitPrefab.GetComponent<Aircraft>());
            }
            return;
        }
        GameObject gameObject = null;
        try
        {
            AircraftDefinition aircraftDefinition2 = book.aircraft.Single((AircraftDefinition x) => x.jsonKey == "Darkreach");
            if (Encyclopedia.Lookup.Values.Any((UnitDefinition x) => (bool)x.unitPrefab && x.unitPrefab.TryGetComponent<NetworkIdentity>(out var component2) && component2.PrefabHash == 1345670736))
            {
                throw new InvalidOperationException("Mako prefab hash is already in use");
            }
            gameObject = new GameObject("Poeing Pack Mako template");
            gameObject.SetActive(value: false);
            UnityEngine.Object.DontDestroyOnLoad(gameObject);
            AircraftDefinition aircraftDefinition3 = UnityEngine.Object.Instantiate(aircraftDefinition2);
            aircraftDefinition3.name = (aircraftDefinition3.jsonKey = (aircraftDefinition3.WorkshopTag = "P5_Mako"));
            aircraftDefinition3.unitName = "P-5 Mako";
            aircraftDefinition3.bogeyName = "Mako";
            aircraftDefinition3.code = "P5";
            aircraftDefinition3.description = "Boscali Defence Force twin-engine maritime patrol aircraft. Four independent wing pylons and an internal weapons bay support anti-surface and coastal strike patrols.";
            aircraftDefinition3.width = 36.95f;
            aircraftDefinition3.length = 38.9f;
            aircraftDefinition3.height = 12.4f;
            aircraftDefinition3.spawnOffset = new Vector3(0f, 4.14f, aircraftDefinition2.spawnOffset.z);
            aircraftDefinition3.aircraftParameters = UnityEngine.Object.Instantiate(aircraftDefinition2.aircraftParameters);
            AircraftParameters aircraftParameters = aircraftDefinition3.aircraftParameters;
            aircraftParameters.name = "P5_Mako_Parameters";
            aircraftParameters.aircraftName = aircraftDefinition3.unitName;
            aircraftParameters.aircraftGLimit = 3.25f;
            aircraftParameters.rankRequired = 0;
            aircraftParameters.maxSpeed = 252.07777f;
            aircraftParameters.takeoffSpeed = 76f;
            aircraftParameters.approachSpeed = 72f;
            aircraftParameters.landingSpeed = 66f;
            aircraftParameters.liveries = new List<AircraftParameters.Livery>
            {
                new AircraftParameters.Livery
                {
                    name = "Boscali Maritime Force | BM-268"
                },
                new AircraftParameters.Livery
                {
                    name = "Boscali Naval Patrol"
                }
            };
            aircraftDefinition3.unitPrefab = UnityEngine.Object.Instantiate(aircraftDefinition2.unitPrefab, gameObject.transform, worldPositionStays: false);
            Aircraft component = aircraftDefinition3.unitPrefab.GetComponent<Aircraft>();
            ((Unit)component).definition = aircraftDefinition3;
            Plugin.Set(component.GetComponent<NetworkIdentity>(), "_prefabHash", 1345670736);
            Model model = new Model("neptune.bin", "neptune.jpg");
            model.Insignia = BdfInsignia.ForMako(book, model.Paint);
            Displays.PrepareNeptune(aircraftParameters, gameObject.transform);
            Model fittings = new Model("neptune-fittings.bin", "neptune-fittings.png");
            Dictionary<string, AeroPart> dictionary = NeptuneAirframe.Fit(component, model, fittings);
            component.gameObject.AddComponent<AirframeAirspeed>().aircraft = component;
            PackDamage.Fit(dictionary, aircraftDefinition2);
            Equip(book, component, aircraftDefinition3, dictionary, model, fittings);
            PatrolPaint.Fit(component, model);
            aircraftDefinition3.unitPrefab.name = "P5_Mako";
            Texture2D texture2D = Model.Texture("neptune-icon.png");
            aircraftDefinition3.mapIcon = Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f));
            aircraftDefinition3.mapIcon.name = "P-5 Mako planform";
            aircraftDefinition3.mass = dictionary.Values.Sum((AeroPart x) => x.mass);
            aircraftDefinition3.aircraftInfo = JsonUtility.FromJson<AircraftInfo>(JsonUtility.ToJson(aircraftDefinition2.aircraftInfo));
            aircraftDefinition3.aircraftInfo.emptyWeight = aircraftDefinition3.mass;
            aircraftDefinition3.aircraftInfo.maxWeight = aircraftDefinition3.mass + component.GetComponentsInChildren<FuelTank>(includeInactive: true).Sum((FuelTank x) => x.FuelCapacity) + component.weaponManager.hardpointSets.Sum((HardpointSet station) => station.weaponOptions.Where((WeaponMount w) => w).Max((WeaponMount mount) => mount.mass));
            aircraftDefinition3.aircraftInfo.maxSpeed = aircraftParameters.maxSpeed * 3.6f;
            aircraftDefinition3.aircraftInfo.stallSpeed = 218f;
            aircraftDefinition3.aircraftInfo.maneuverability = 3f;
            book.aircraft.Add(aircraftDefinition3);
            Encyclopedia.Lookup.Add("P5_Mako", aircraftDefinition3);
            ((INetworkDefinition)aircraftDefinition3).LookupIndex = book.IndexLookup.Count;
            book.IndexLookup.Add(aircraftDefinition3);
            Plugin.Set(book, "aircraftAndVehiclesCache", null);
            Plane = aircraftDefinition3;
            linked = null;
            if (!RefreshWhenReady() && !watcher)
            {
                GameObject gameObject2 = new GameObject("P-5 optional loadout registration");
                UnityEngine.Object.DontDestroyOnLoad(gameObject2);
                watcher = gameObject2.AddComponent<NeptuneAddonCheck>();
            }
            Plugin.Log.LogInfo("Registered P-5 Mako with four independent pylons and one internal bay.");
        }
        catch (Exception ex)
        {
            if (!Plane && (bool)gameObject)
            {
                UnityEngine.Object.Destroy(gameObject);
            }
            Plugin.Log.LogError("P-5 Mako registration failed: " + ex);
        }
    }
}
