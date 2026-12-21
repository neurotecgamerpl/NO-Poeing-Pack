using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Mirage;
using NuclearOption.SavedMission;
using UnityEngine;

[assembly: AssemblyVersion("1.0.5.0")]
[assembly: AssemblyFileVersion("1.0.5.0")]
namespace PoeingPack;

[BepInPlugin(Plugin.Id, "Poeing Pack", "1.0.5")]
public sealed class Plugin : BaseUnityPlugin
{
    internal const string Id = "nuclearoption.poeingpack";

    internal const string PlaneKey = "YAL1";

    internal const string LaserKey = "YAL1_Laser";

    internal const float Capacity = 25000f;

    internal const float LaserPower = 3000f;

    internal const float EcmPower = 100f;

    internal const float Reserve = 1000f;

    internal static AircraftDefinition Plane;

    internal static WeaponMount Mount;

    internal static ManualLogSource Log;

    internal static FieldInfo Field(object o, string name)
    {
        return AccessTools.Field(o.GetType(), name) ?? throw new MissingFieldException(o.GetType().Name, name);
    }

    internal static void Set(object o, string name, object value)
    {
        Field(o, name).SetValue(o, value);
    }

    internal static T Get<T>(object o, string name)
    {
        return (T)Field(o, name).GetValue(o);
    }

    internal static void EmptyArray(object o, string name)
    {
        FieldInfo fieldInfo = Field(o, name);
        fieldInfo.SetValue(o, Array.CreateInstance(fieldInfo.FieldType.GetElementType(), 0));
    }

    private void Awake()
    {
        Log = base.Logger;
        Harmony harmony = new Harmony(Id);
        // Register with the editor and airbases before installing per-aircraft hooks.
        harmony.Patch(AccessTools.DeclaredMethod(typeof(Encyclopedia), "AfterLoad", Type.EmptyTypes), null, new HarmonyMethod(typeof(Plugin), "Register")
        {
            priority = Priority.Last
        });
        Hangars.Install(harmony);
        harmony.Patch(AccessTools.Method(typeof(Aircraft), "SetLiveryKey"), new HarmonyMethod(typeof(Plugin), "UseBakedLivery"));
        harmony.Patch(AccessTools.Method(typeof(Turbofan), "UseFuel"), null, new HarmonyMethod(typeof(EngineFuelReading), "Record"));
        harmony.Patch(AccessTools.DeclaredMethod(typeof(AeroPart), "ApplyDamage"), null, new HarmonyMethod(typeof(DamageSkin), "Damage"));
        harmony.Patch(AccessTools.DeclaredMethod(typeof(AeroPart), "Repair"), null, new HarmonyMethod(typeof(DamageSkin), "Repair"));
        FlightDeck.Install(harmony);
        WingStores.Install(harmony);
        Neptune.Install(harmony);
        Eagle.Install(harmony);
        Contacts.Install(harmony);
        Fracture.Install(harmony);
        CrewDoors.Install(harmony);
        Displays.Install(harmony);
        HudCleanup.Install(harmony);
        harmony.Patch(AccessTools.Method(typeof(PowerSupply), "Awake"), null, new HarmonyMethod(typeof(Plugin), "ChargeOnSpawn"));
        harmony.Patch(AccessTools.Method(typeof(PowerSupply), "DrawPower"), new HarmonyMethod(typeof(Plugin), "ProtectReserve"));
        try
        {
            BeamBalance.Install(harmony, new HarmonyMethod(typeof(Plugin), nameof(StopAtReserve)));
        }
        catch (Exception ex)
        {
            Log.LogWarning("YAL-1 laser integration unavailable. Aircraft registration remains enabled. " + ex);
        }
    }

    private static bool UseBakedLivery(Aircraft __instance, LiveryKey liveryKey)
    {
        if (!__instance.definition || (__instance.definition != Plane && __instance.definition != Neptune.Plane && __instance.definition != Eagle.Plane))
        {
            return true;
        }
        __instance.NetworkLiveryKey = liveryKey;
        if (__instance.definition == Neptune.Plane)
        {
            __instance.GetComponent<PatrolPaint>()?.Apply(liveryKey);
        }
        return false;
    }

    private static void Register(Encyclopedia __instance)
    {
        AircraftDefinition aircraftDefinition = __instance.aircraft.FirstOrDefault((AircraftDefinition d) => (bool)d && d.jsonKey == "YAL1");
        if ((bool)aircraftDefinition)
        {
            if (aircraftDefinition == Plane)
            {
                aircraftDefinition.mass = aircraftDefinition.unitPrefab.GetComponentsInChildren<AeroPart>(includeInactive: true).Sum((AeroPart p) => p.mass);
                WingStores.AddOptionalQuad(__instance, aircraftDefinition.unitPrefab.GetComponent<Aircraft>());
            }
            Neptune.Register(__instance);
            Eagle.Register(__instance);
            return;
        }
        GameObject gameObject = null;
        try
        {
            AircraftDefinition aircraftDefinition2 = __instance.aircraft.Single((AircraftDefinition x) => x.jsonKey == "FastBomber1");
            WeaponMount weaponMount = __instance.weaponMounts.Single((WeaponMount x) => x.jsonKey == "laser_EW1");
            // Model and balance data use separate templates.
            Laser mercator = Encyclopedia.WeaponLookup["laser_CargoJet1"].prefab.GetComponentInChildren<Laser>(true);
            AnimationCurve stockCurve = Get<AnimationCurve>(mercator, "damageAtRange");
            const float damageMultiplier = 3f;
            if (Encyclopedia.WeaponLookup.ContainsKey("YAL1_Laser"))
            {
                throw new InvalidOperationException("Laser key already registered");
            }
            gameObject = new GameObject("YAL-1 templates");
            gameObject.SetActive(value: false);
            UnityEngine.Object.DontDestroyOnLoad(gameObject);
            AircraftDefinition aircraftDefinition3 = UnityEngine.Object.Instantiate(aircraftDefinition2);
            aircraftDefinition3.name = (aircraftDefinition3.jsonKey = "YAL1");
            aircraftDefinition3.WorkshopTag = "YAL1";
            aircraftDefinition3.unitName = "YAL-1 Airborne Laser";
            aircraftDefinition3.bogeyName = "YAL-1";
            aircraftDefinition3.code = "YAL1";
            aircraftDefinition3.description = "Four-engine airborne laser testbed. Its nose-mounted 3 MW laser and defensive Radar ECM share a 3.125 MJ capacitor. Four independent underwing pylons can carry external stores. Each chemical tank adds 3 MJ. At full engine RPM the generators supply about 90% of the laser draw. The last 125 kJ is reserved for ECM.";
            aircraftDefinition3.length = 69.7f;
            aircraftDefinition3.width = 64.4f;
            aircraftDefinition3.height = 19.9f;
            aircraftDefinition3.spawnOffset = new Vector3(0f, 5.7f, aircraftDefinition2.spawnOffset.z);
            aircraftDefinition3.aircraftParameters = UnityEngine.Object.Instantiate(aircraftDefinition2.aircraftParameters);
            aircraftDefinition3.aircraftParameters.name = "YAL1_Parameters";
            aircraftDefinition3.aircraftParameters.aircraftName = aircraftDefinition3.unitName;
            aircraftDefinition3.aircraftParameters.aircraftGLimit = 3f;
            aircraftDefinition3.aircraftParameters.rankRequired = 0;
            aircraftDefinition3.aircraftParameters.maxSpeed = 270f;
            aircraftDefinition3.aircraftParameters.takeoffSpeed = 83f;
            aircraftDefinition3.aircraftParameters.approachSpeed = 80f;
            aircraftDefinition3.aircraftParameters.landingSpeed = 71f;
            aircraftDefinition3.aircraftParameters.verticalLanding = false;
            aircraftDefinition3.unitPrefab = UnityEngine.Object.Instantiate(aircraftDefinition2.unitPrefab, gameObject.transform, worldPositionStays: false);
            Aircraft component = aircraftDefinition3.unitPrefab.GetComponent<Aircraft>();
            ((Unit)component).definition = aircraftDefinition3;
            NetworkIdentity component2 = component.GetComponent<NetworkIdentity>();
            if (Encyclopedia.Lookup.Values.Any((UnitDefinition d) => (bool)d.unitPrefab && d.unitPrefab.TryGetComponent<NetworkIdentity>(out var component3) && component3.PrefabHash == 1497451569))
            {
                throw new InvalidOperationException("Network prefab ID already registered");
            }
            Set(component2, "_prefabHash", 1497451569);
            Model model = new Model();
            model.Insignia = BdfInsignia.ForYal(__instance, model.Paint);
            Dictionary<string, AeroPart> dictionary = Airframe.Fit(component, model);
            AirframeAirspeed airframeAirspeed = component.gameObject.AddComponent<AirframeAirspeed>();
            airframeAirspeed.aircraft = component;
            airframeAirspeed.maxMach = 0.83f;
            PackDamage.Fit(dictionary, aircraftDefinition2);
            Texture2D texture2D = Model.Texture("hangar.png");
            aircraftDefinition3.mapIcon = Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f));
            aircraftDefinition3.mapIcon.name = "YAL-1 BAF planform";
            aircraftDefinition3.aircraftParameters.HUDExtras = __instance.aircraft.Single((AircraftDefinition x) => x.jsonKey == "trainer").aircraftParameters.HUDExtras;
            aircraftDefinition3.aircraftParameters.physicalHUDExtras = __instance.aircraft.Single((AircraftDefinition x) => x.jsonKey == "trainer").aircraftParameters.physicalHUDExtras;
            aircraftDefinition3.aircraftParameters.liveries = new List<AircraftParameters.Livery>
            {
                new AircraftParameters.Livery
                {
                    name = "Boscali Air Force | Edwards 00-0001"
                }
            };
            PatrolPaint.Register(aircraftDefinition3.aircraftParameters.liveries[0], "0ced9ad69491498c92f0000000000003", model.Paint, new Color32(212, 216, 219, byte.MaxValue));
            Displays.Prepare(aircraftDefinition3.aircraftParameters, gameObject.transform);
            aircraftDefinition3.unitPrefab.name = "YAL1";
            aircraftDefinition3.mass = dictionary.Values.Sum((AeroPart p) => p.mass);
            aircraftDefinition3.aircraftInfo = JsonUtility.FromJson<AircraftInfo>(JsonUtility.ToJson(aircraftDefinition2.aircraftInfo));
            aircraftDefinition3.aircraftInfo.emptyWeight = aircraftDefinition3.mass;
            aircraftDefinition3.aircraftInfo.maxWeight = aircraftDefinition3.mass + component.GetComponentsInChildren<FuelTank>(includeInactive: true).Sum((FuelTank t) => t.FuelCapacity);
            aircraftDefinition3.aircraftInfo.maxSpeed = aircraftDefinition3.aircraftParameters.maxSpeed * 3.6f;
            aircraftDefinition3.aircraftInfo.stallSpeed = 245f;
            aircraftDefinition3.aircraftInfo.maneuverability = 3f;
            WeaponMount weaponMount2 = UnityEngine.Object.Instantiate(weaponMount);
            weaponMount2.name = (weaponMount2.jsonKey = "YAL1_Laser");
            weaponMount2.info = UnityEngine.Object.Instantiate(weaponMount.info);
            weaponMount2.info.name = "YAL1_Laser_Info";
            weaponMount2.mountName = (weaponMount2.info.weaponName = "3 MW Airborne Laser");
            weaponMount2.info.shortName = "ABL 3 MW";
            weaponMount2.info.description = "3x the C-75 Mercator's base damage. Prolonged exposure can damage light ground vehicles. Draws 3000 kW.";
            weaponMount2.info.useWeaponDoors = false;
            weaponMount2.turret = false;
            weaponMount2.prefab = UnityEngine.Object.Instantiate(weaponMount.prefab, gameObject.transform, worldPositionStays: false);
            weaponMount2.prefab.name = "YAL1_Laser";
            Laser componentInChildren = weaponMount2.prefab.GetComponentInChildren<Laser>(includeInactive: true);
            componentInChildren.gameObject.AddComponent<BeamBalance>();
            Set(componentInChildren, "power", 3000f);
            Set(componentInChildren, "vehicularPowerSupply", false);
            Set(componentInChildren, "fireDamage", Get<float>(mercator, "fireDamage") * damageMultiplier);
            Set(componentInChildren, "blastDamage", Get<float>(mercator, "blastDamage") * damageMultiplier);
            Set(componentInChildren, "maxAngle", 90f);
            Set(componentInChildren, "damageAtRange", new AnimationCurve(stockCurve.keys)
            {
                preWrapMode = stockCurve.preWrapMode,
                postWrapMode = stockCurve.postWrapMode
            });
            TargetRequirements targetRequirements = weaponMount2.info.targetRequirements;
            targetRequirements.maxRange = 46000f;
            targetRequirements.minAlignment = 90f;
            weaponMount2.info.energy = true;
            aircraftDefinition3.roleIdentity.antiAir = 1f;
            aircraftDefinition3.roleIdentity.antiMissile = 1f;
            weaponMount2.info.effectiveness.antiAir = 1f;
            weaponMount2.info.effectiveness.antiMissile = 1f;
            weaponMount2.info.targetRequirements = targetRequirements;
            componentInChildren.info = weaponMount2.info;
            model.AttachTurret(Get<Transform>(componentInChildren, "directionTransform"));
            Transform transform = new GameObject("YAL-1 nose station").transform;
            transform.SetParent(dictionary["nose"].transform, worldPositionStays: false);
            transform.position = component.transform.TransformPoint(new Vector3(0.002954f, -0.520911f, 34.2482f));
            transform.rotation = component.transform.rotation;
            Hardpoint hardpoint = new Hardpoint
            {
                part = dictionary["nose"],
                transform = transform,
                bayDoors = Array.Empty<BayDoor>(),
                BuiltInTurrets = Array.Empty<Turret>(),
                BuiltInWeapons = Array.Empty<Weapon>(),
                HardpointIndex = 0
            };
            EmptyArray(hardpoint, "pylonOptions");
            HardpointSet nose = new HardpointSet
            {
                name = "Nose turret",
                hardpoints = new List<Hardpoint> { hardpoint },
                weaponOptions = new List<WeaponMount> { weaponMount2 },
                precludingHardpointSets = new List<byte>()
            };
            WeaponMount[] array = WingStores.Fit(__instance, component, dictionary, gameObject.transform, nose, model.Paint);
            Loadout loadout = (component.loadout = WingStores.LoadoutFor(weaponMount2));
            AircraftParameters aircraftParameters = aircraftDefinition3.aircraftParameters;
            aircraftParameters.DefaultPlayerLoadout = loadout.Clone();
            aircraftParameters.StandardLoadouts = new StandardLoadout[1]
            {
                new StandardLoadout
                {
                    Name = "Airborne Laser",
                    FuelRatio = 0.65f,
                    loadout = loadout
                }
            };
            PowerSupply powerSupply = component.GetPowerSupply();
            RadarJammer componentInChildren2 = component.GetComponentInChildren<RadarJammer>(includeInactive: true);
            Set(componentInChildren2, "powerUsage", 100f);
            Set(componentInChildren2, "capacitance", 0f);
            Set(powerSupply, "maxCharge", 3125f);
            Set(powerSupply, "maxPower", 3100f);
            Set(powerSupply, "supplyAtCharge", AnimationCurve.Linear(0f, 1f, 1f, 1f));
            Turbofan[] componentsInChildren = component.GetComponentsInChildren<Turbofan>(includeInactive: true);
            Set(powerSupply, "powerSources", componentsInChildren.Select((Turbofan engine) => engine.gameObject).ToArray());
            Set(powerSupply, "chargePerRPM", 2705f / componentsInChildren.Sum((Turbofan engine) => engine.GetMaxRPM()));
            weaponMount2.Initialize();
            __instance.aircraft.Add(aircraftDefinition3);
            __instance.weaponMounts.Add(weaponMount2);
            Encyclopedia.Lookup.Add("YAL1", aircraftDefinition3);
            Encyclopedia.WeaponLookup.Add("YAL1_Laser", weaponMount2);
            INetworkDefinition[] array2 = new INetworkDefinition[2] { aircraftDefinition3, weaponMount2 };
            foreach (INetworkDefinition networkDefinition in array2)
            {
                networkDefinition.LookupIndex = __instance.IndexLookup.Count;
                __instance.IndexLookup.Add(networkDefinition);
            }
            WeaponMount[] array3 = array;
            foreach (WeaponMount weaponMount3 in array3)
            {
                __instance.weaponMounts.Add(weaponMount3);
                Encyclopedia.WeaponLookup.Add(weaponMount3.jsonKey, weaponMount3);
                ((INetworkDefinition)weaponMount3).LookupIndex = __instance.IndexLookup.Count;
                __instance.IndexLookup.Add(weaponMount3);
            }
            Set(__instance, "aircraftAndVehiclesCache", null);
            Plane = aircraftDefinition3;
            Mount = weaponMount2;
            Log.LogInfo("Registered YAL-1, four engines, 3000 kW ABL, 3125 kJ capacitor, 125 kJ ECM reserve.");
        }
        catch (Exception ex)
        {
            if ((bool)gameObject)
            {
                UnityEngine.Object.Destroy(gameObject);
            }
            Log.LogError("Could not register YAL-1: " + ex);
        }
        Neptune.Register(__instance);
        Eagle.Register(__instance);
    }

    private static void ChargeOnSpawn(PowerSupply __instance, Aircraft ___aircraft)
    {
        if ((bool)___aircraft && (((bool)Plane && ___aircraft.definition == Plane) || ((bool)Eagle.Plane && ___aircraft.definition == Eagle.Plane)))
        {
            __instance.SetFullyCharged();
        }
    }

    private static void ProtectReserve(PowerSupply __instance, Aircraft ___aircraft, ref float powerRequested)
    {
        if ((powerRequested == 3000f || powerRequested == 300f) && (bool)Plane && (bool)___aircraft && !(___aircraft.definition != Plane))
        {
            float num = Mathf.Max(0f, __instance.GetChargeKJ() - 125f);
            powerRequested = Mathf.Min(3000f, num / Mathf.Max(Time.deltaTime, 1E-05f));
        }
    }

    private static void StopAtReserve(Laser __instance, PowerSupply ___powerSupply, ref bool ___fireCommanded, ref Transform ___hitTransform)
    {
        if ((bool)Mount && !(__instance.info != Mount.info))
        {
            ___hitTransform = null;
            if (___fireCommanded && __instance.GetComponent<BeamBalance>().NeedsRecharge(___powerSupply))
            {
                ___fireCommanded = false;
            }
        }
    }
}
