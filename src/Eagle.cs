using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Mirage;
using NuclearOption.SavedMission;
using UnityEngine;

namespace PoeingPack;

internal static class Eagle
{
    internal const string Key = "E9_Blackout";

    private const string DomeKey = "E9_AWACS";

    private const string JammerKey = "E9_InternalJammers";

    private const int Hash = 1161385797;

    internal static AircraftDefinition Plane;

    private static readonly Vector3 Station = new Vector3(0f, 5.92f, -7.8f);

    internal static void Install(Harmony harmony)
    {
        BlackoutSurfaceRadar.Install(harmony);
        BlackoutScope.Install(harmony);
        harmony.Patch(AccessTools.Method(typeof(CombatAI), "ChooseHQTarget"), null, new HarmonyMethod(typeof(BlackoutEscort), "ChoosePrimary"));
        harmony.Patch(AccessTools.Method(typeof(CombatAI), "LookForJammingTargets"), null, new HarmonyMethod(typeof(BlackoutEscort), "PreferThreats"));
        BlackoutJammerChannel.Install(harmony);
        harmony.Patch(AccessTools.Method(typeof(WeaponManager), "SpawnWeapons"), new HarmonyMethod(typeof(Eagle), "FitStandardRadar"));
    }

    private static void FitStandardRadar(Aircraft ___aircraft)
    {
        if ((bool)Plane && (bool)___aircraft && !(___aircraft.definition != Plane))
        {
            Loadout loadout = Plane.aircraftParameters.StandardLoadouts[0].loadout;
            var list = ___aircraft.loadout?.mounts;
            if (list == null || !list.SequenceEqual(loadout.mounts))
                ___aircraft.loadout = loadout.Clone();
        }
    }

    private static Vector3 Position(string name, Vector3 original)
    {
        int num = ((!name.EndsWith("_L")) ? 1 : (-1));
        return ((name.EndsWith("_L") || name.EndsWith("_R")) ? name.Substring(0, name.Length - 2) : name) switch
        {
            "engines" => new Vector3((float)num * 9.95f, -1.5f, 2.55f),
            "intake" => new Vector3((float)num * 15.75f, -0.79f, -1.9f),
            "pylonInner" => new Vector3((float)num * 9.91f, -0.32f, 0.5f),
            "pylonOuter" => new Vector3((float)num * 15.7f, 0.36f, -3.3f),
            "gearbay" => new Vector3((float)num * 3.4f, -0.95f, -1.02f),
            "rudder" => new Vector3(0f, (num < 0) ? 4.25f : 6.7f, (num < 0) ? (-19.3f) : (-20.1f)),
            "aileron" => new Vector3((float)num * 17.935f, 0.805f, -7.705f),
            "flap" => new Vector3((float)num * 9.2f, -0.13f, -3.65f),
            "elevator" => new Vector3((float)num * 3.8f, 1.58f, -20.4f),
            "stabilizer" => new Vector3((float)num * 3.2f, 1.4f, -18.95f),
            _ => Vector3.Scale(original, new Vector3(0.676f, 0.7f, 0.637f)),
        };
    }

    private static Renderer Surface(Aircraft ac, Model model, Model interior, string key, AeroPart owner)
    {
        Transform transform = ac.transform;
        Transform transform2 = owner.transform;
        ControlSurface component = owner.GetComponent<ControlSurface>();
        if (key.StartsWith("rudder"))
        {
            transform2 = Neptune.Pivot(transform, transform2, "E-9 rudder hinge", new Vector3(0f, 2.27f, -18.12f));
            TransportRudder transportRudder = transform2.gameObject.AddComponent<TransportRudder>();
            transportRudder.aircraft = ac;
            transportRudder.rest = transform2.localRotation;
        }
        else if ((bool)component && key.StartsWith("aileron"))
        {
            int num = ((!key.EndsWith("_L")) ? 1 : (-1));
            Transform transform3 = Neptune.Pivot(transform, transform2, "E-9 aileron bearing", new Vector3((float)num * 17.935f, 0.805f, -7.705f));
            Vector3 normalized = new Vector3(5.19f, (float)num * 0.55f, (float)(-num) * 2.57f).normalized;
            transform3.rotation = transform.rotation * Quaternion.FromToRotation(Vector3.right, normalized);
            Transform transform4 = new GameObject("E-9 aileron spindle").transform;
            transform4.SetParent(transform3, worldPositionStays: false);
            transform2 = transform4;
            Plugin.Set(component, "visibleMesh", transform4.gameObject);
            Plugin.Set(owner, "liftNormal", transform4);
            Plugin.Set(component, "rollRange", (float)num * 20f);
            Plugin.Set(component, "servoSpeed", 65f);
            string[] array = new string[4] { "pitchRange", "yawRange", "brakeRange", "maxSplit" };
            foreach (string name in array)
            {
                Plugin.Set(component, name, 0f);
            }
            Plugin.Set(component, "flap", false);
        }
        else if ((bool)component && (key.StartsWith("elevator") || key.StartsWith("flap")))
        {
            GameObject gameObject = Plugin.Get<GameObject>(component, "visibleMesh");
            if ((bool)gameObject)
            {
                Vector3 station = transform.InverseTransformPoint(transform2.position);
                transform2 = Neptune.Pivot(transform, transform2, "E-9 " + key + " hinge", station);
                float f = (key.StartsWith("elevator") ? 0.4f : 0.56f);
                transform2.rotation = transform.rotation * Quaternion.Euler(0f, (float)((!(station.x < 0f)) ? 1 : (-1)) * Mathf.Atan(f) * 57.29578f, 0f);
                Transform transform5 = new GameObject("surface").transform;
                transform5.SetParent(transform2, worldPositionStays: false);
                transform2 = transform5;
                MovingSurface movingSurface = transform5.gameObject.AddComponent<MovingSurface>();
                movingSurface.driver = gameObject.transform;
                movingSurface.neutral = gameObject.transform.localRotation;
                movingSurface.handedness = Mathf.Sign(Vector3.Dot(gameObject.transform.right, transform.right));
            }
        }
        if (interior.Has("cabin_" + key))
        {
            interior.Install("cabin_" + key, transform, transform2, "structure and interior " + key);
        }
        Renderer renderer = model.Install(key, transform, transform2, key);
        model.InstallHull(key, transform, owner);
        model.BindDamage(owner, key, transform, renderer);
        return renderer;
    }

    internal static void Fit(Aircraft ac, Model model, Dictionary<string, AeroPart> parts)
    {
        ac.gameObject.AddComponent<BlackoutEscort>();
        ac.gameObject.AddComponent<AirframeAirspeed>().aircraft = ac;
        Transform root = ac.transform;
        AeroPart aeroPart = parts["nose"];
        aeroPart.transform.SetParent(parts["cockpit"].transform, worldPositionStays: true);
        aeroPart.Joints[0].connectedPart = parts["cockpit"];
        aeroPart.Joints[0].anchor = null;
        aeroPart.Joints[0].tensor = null;
        Dictionary<string, Vector3> dictionary = parts.ToDictionary((KeyValuePair<string, AeroPart> x) => x.Key, (KeyValuePair<string, AeroPart> x) => root.InverseTransformPoint(x.Value.transform.position));
        foreach (KeyValuePair<string, AeroPart> item in parts.OrderBy((KeyValuePair<string, AeroPart> k) => Depth(k.Value.transform)))
        {
            AeroPart value = item.Value;
            if (value.transform != root)
            {
                value.transform.position = root.TransformPoint(Position(item.Key, dictionary[item.Key]));
            }
            value.mass *= 0.47f;
            Plugin.Set(value, "baseMass", value.mass);
            value.SetWingArea(value.WingArea * 0.47f);
            value.dragArea *= 0.5f;
            PartJoint[] joints = value.Joints;
            foreach (PartJoint partJoint in joints)
            {
                bool flag = item.Key.StartsWith("wingroot_") || ((bool)partJoint.connectedPart && partJoint.connectedPart.name.StartsWith("wingroot_") && item.Key.StartsWith("wing1_"));
                partJoint.breakForce *= (flag ? 0.235f : 0.47f);
                partJoint.breakTorque *= (flag ? 0.168f : 0.42f);
            }
            if (!value.GetComponent<DamageSkin>())
            {
                value.gameObject.AddComponent<DamageSkin>();
            }
            if (!model.Has(item.Key))
            {
                MeshCollider component = value.GetComponent<MeshCollider>();
                if ((bool)component)
                {
                    component.enabled = false;
                }
            }
        }
        NeptuneImpact neptuneImpact = parts["FastBomber1"].gameObject.AddComponent<NeptuneImpact>();
        neptuneImpact.aircraft = ac;
        neptuneImpact.section = parts["FastBomber1"];
        neptuneImpact.leftRoot = parts["wingroot_L"];
        neptuneImpact.rightRoot = parts["wingroot_R"];
        string[] array = new string[2] { "_L", "_R" };
        foreach (string text in array)
        {
            AeroPart aeroPart2 = parts["wingroot" + text];
            AeroPart[] array2 = new AeroPart[2]
            {
                aeroPart2,
                parts["wing1" + text]
            };
            foreach (AeroPart aeroPart3 in array2)
            {
                NeptuneImpact neptuneImpact2 = aeroPart3.gameObject.AddComponent<NeptuneImpact>();
                neptuneImpact2.aircraft = ac;
                neptuneImpact2.section = (neptuneImpact2.forwardJoint = aeroPart3);
                neptuneImpact2.wingSurface = true;
                if (aeroPart3 != aeroPart2)
                {
                    neptuneImpact2.supportedWing = aeroPart2;
                }
            }
        }
        FuelTank[] componentsInChildren = ac.GetComponentsInChildren<FuelTank>(includeInactive: true);
        foreach (FuelTank fuelTank in componentsInChildren)
        {
            Plugin.Set(fuelTank, "fuelCapacity", fuelTank.FuelCapacity * 0.48f);
        }
        Turbofan[] componentsInChildren2 = ac.GetComponentsInChildren<Turbofan>(includeInactive: true);
        foreach (Turbofan turbofan in componentsInChildren2)
        {
            turbofan.staticThrust = 108675f;
            Plugin.Set(turbofan, "spoolRate", Plugin.Get<float>(turbofan, "spoolRate") * 1.12f);
            Plugin.Set(turbofan, "fuelConsumptionMax", Plugin.Get<float>(turbofan, "fuelConsumptionMax") * 0.46f);
            JetNozzle[] array3 = Plugin.Get<JetNozzle[]>(turbofan, "nozzles");
            for (int num2 = 0; num2 < array3.Length; num2++)
            {
                array3[num2].transform.position = turbofan.transform.position - root.forward * 2.35f;
            }
        }
        Model interior = new Model("eagle-cabin.bin", "eagle-cabin.png");
        foreach (KeyValuePair<string, AeroPart> part in parts)
        {
            if (model.Has(part.Key))
            {
                Surface(ac, model, interior, part.Key, part.Value);
            }
        }
        EagleGear[] source = (from g in ac.GetComponentsInChildren<LandingGear>(includeInactive: true)
                              select EagleGear.Fit(ac, model, g, parts)).ToArray();
        Cockpit componentInChildren = ac.cockpit.GetComponentInChildren<Cockpit>(includeInactive: true);
        model.Install("flightdeck", root, parts["cockpit"].transform, "Sentry flight deck");
        Renderer renderer = model.Install("glass", root, parts["cockpit"].transform, "flight deck windows");
        Plugin.Set(ac, "exteriorRenderers", new Renderer[1] { renderer });
        Renderer donor = Plugin.Get<Renderer>(componentInChildren, "tacScreenRender");
        EagleFlightDeck.Fit(ac, parts["cockpit"].transform, componentInChildren, donor);
        ac.cockpitViewPoint = Neptune.Pivot(root, ac.cockpit.transform, "E-9 pilot eye", new Vector3(-0.461f, 0.955f, 17.985f));
        for (int num3 = 0; num3 < ac.pilots.Length; num3++)
        {
            if ((bool)ac.pilots[num3])
            {
                ac.pilots[num3].transform.position = root.TransformPoint(new Vector3((num3 == 0) ? (-0.461f) : 0.469f, 0.31f, 17.89f));
            }
        }
        CrewDoors.FitBlackout(ac, model, parts["fuselage_FF"], parts["fuselage_R"]);
        LODGroup[] componentsInChildren3 = ac.GetComponentsInChildren<LODGroup>(includeInactive: true);
        for (int num = 0; num < componentsInChildren3.Length; num++)
        {
            UnityEngine.Object.DestroyImmediate(componentsInChildren3[num]);
        }
        NavLights[] componentsInChildren4 = ac.GetComponentsInChildren<NavLights>(includeInactive: true);
        for (int num = 0; num < componentsInChildren4.Length; num++)
        {
            foreach (object item2 in Plugin.Get<Array>(componentsInChildren4[num], "navLights"))
            {
                Renderer renderer2 = Plugin.Get<Renderer>(item2, "renderer");
                if (!renderer2)
                {
                    continue;
                }
                bool flag2 = renderer2.name.EndsWith("_L");
                if (renderer2.name == "navlight_L" || renderer2.name == "navlight_R")
                {
                    renderer2.transform.SetParent(parts[flag2 ? "wingtip_L" : "wingtip_R"].transform, worldPositionStays: true);
                    renderer2.transform.position = root.TransformPoint(new Vector3(flag2 ? (-21.87f) : 21.87f, 1.23f, -7.88f));
                }
                else
                {
                    if (!(renderer2.name == "gearlight_F"))
                    {
                        continue;
                    }
                    renderer2.transform.SetParent(source.Single((EagleGear g) => g.nose).leg, worldPositionStays: true);
                    renderer2.transform.SetPositionAndRotation(root.TransformPoint(new Vector3(0f, -2.16f, 16.16f)), root.rotation);
                }
                GameObject[] array4 = Plugin.Get<GameObject[]>(item2, "objects");
                foreach (GameObject gameObject in array4)
                {
                    if ((bool)gameObject && gameObject.transform != renderer2.transform)
                    {
                        gameObject.transform.SetParent(renderer2.transform, worldPositionStays: false);
                        gameObject.transform.localPosition = Vector3.zero;
                    }
                }
            }
        }
    }

    private static WeaponMount InternalJammers(Encyclopedia book, Transform holder, Aircraft aircraft)
    {
        WeaponMount weaponMount = book.weaponMounts.Single((WeaponMount w) => (bool)w && w.jsonKey == "JammingPod1");
        WeaponMount weaponMount2 = UnityEngine.Object.Instantiate(weaponMount);
        weaponMount2.name = (weaponMount2.jsonKey = "E9_InternalJammers");
        weaponMount2.info = UnityEngine.Object.Instantiate(weaponMount.info);
        weaponMount2.info.name = "E9_InternalJammers_Info";
        weaponMount2.info.weaponName = "Internal Radar Jammers";
        weaponMount2.info.shortName = "JAM";
        weaponMount2.info.effectiveness.antiMissile = 1f;
        weaponMount2.info.effectiveness.antiAir = 0.65f;
        weaponMount2.info.targetRequirements.minRadar = 0f;
        weaponMount2.mountName = "10 Internal Radar Jammers";
        weaponMount2.prefab = new GameObject("E9_InternalJammers");
        weaponMount2.prefab.transform.SetParent(holder, worldPositionStays: false);
        weaponMount2.ammo = 10;
        weaponMount2.emptyMass = weaponMount.emptyMass * 10f;
        weaponMount2.mass = weaponMount2.emptyMass;
        weaponMount2.emptyDrag = (weaponMount2.drag = (weaponMount2.emptyRCS = (weaponMount2.RCS = 0f)));
        weaponMount2.colorable = false;
        float num = 0f;
        for (int num2 = 0; num2 < 10; num2++)
        {
            GameObject gameObject = UnityEngine.Object.Instantiate(weaponMount.prefab, weaponMount2.prefab.transform, worldPositionStays: false);
            gameObject.name = "Internal jammer " + (num2 + 1);
            Renderer[] componentsInChildren = gameObject.GetComponentsInChildren<Renderer>(includeInactive: true);
            for (int num3 = 0; num3 < componentsInChildren.Length; num3++)
            {
                componentsInChildren[num3].enabled = false;
            }
            Collider[] componentsInChildren2 = gameObject.GetComponentsInChildren<Collider>(includeInactive: true);
            for (int num3 = 0; num3 < componentsInChildren2.Length; num3++)
            {
                componentsInChildren2[num3].enabled = false;
            }
            JammingPod componentInChildren = gameObject.GetComponentInChildren<JammingPod>(includeInactive: true);
            componentInChildren.info = weaponMount2.info;
            componentInChildren.gameObject.AddComponent<BlackoutJammerChannel>();
            num += Plugin.Get<float>(componentInChildren, "power");
        }
        PowerSupply powerSupply = aircraft.GetPowerSupply();
        Plugin.Set(powerSupply, "maxCharge", 50000f);
        RadarJammer[] componentsInChildren3 = aircraft.GetComponentsInChildren<RadarJammer>(includeInactive: true);
        for (int num3 = 0; num3 < componentsInChildren3.Length; num3++)
        {
            Plugin.Set(componentsInChildren3[num3], "capacitance", 0f);
        }
        Plugin.Set(powerSupply, "maxPower", num + 200f);
        Plugin.Set(powerSupply, "supplyAtCharge", AnimationCurve.Linear(0f, 1f, 1f, 1f));
        Plugin.Set(powerSupply, "chargePerRPM", 0.55f * num / aircraft.GetComponentsInChildren<Turbofan>(includeInactive: true).Sum((Turbofan e) => e.GetMaxRPM()));
        return weaponMount2;
    }

    private static int Depth(Transform t)
    {
        int num = 0;
        while ((bool)t.parent)
        {
            num++;
            t = t.parent;
        }
        return num;
    }

    internal static void Register(Encyclopedia book)
    {
        if (book.aircraft.Any((AircraftDefinition a) => (bool)a && a.jsonKey == "E9_Blackout"))
        {
            return;
        }
        AircraftDefinition aircraftDefinition = book.aircraft.SingleOrDefault((AircraftDefinition x) => (bool)x && x.jsonKey == "FastBomber1");
        AircraftDefinition aircraftDefinition2 = book.aircraft.SingleOrDefault((AircraftDefinition x) => (bool)x && x.jsonKey == "EW1");
        if (!aircraftDefinition || !aircraftDefinition2)
        {
            return;
        }
        GameObject gameObject = null;
        try
        {
            WeaponMount weaponMount = aircraftDefinition2.unitPrefab.GetComponent<Aircraft>().weaponManager.hardpointSets.SelectMany((HardpointSet s) => s.weaponOptions).First((WeaponMount w) => (bool)w && w.jsonKey == "Radome1" && w.radar);
            if (Encyclopedia.WeaponLookup.ContainsKey("E9_AWACS") || Encyclopedia.WeaponLookup.ContainsKey("E9_InternalJammers") || Encyclopedia.Lookup.Values.Any((UnitDefinition x) => (bool)x.unitPrefab && x.unitPrefab.TryGetComponent<NetworkIdentity>(out var component4) && component4.PrefabHash == 1161385797))
            {
                throw new InvalidOperationException("E-9 ID already in use");
            }
            gameObject = new GameObject("E-9 templates");
            gameObject.SetActive(value: false);
            UnityEngine.Object.DontDestroyOnLoad(gameObject);
            AircraftDefinition aircraftDefinition3 = UnityEngine.Object.Instantiate(aircraftDefinition);
            aircraftDefinition3.name = (aircraftDefinition3.jsonKey = (aircraftDefinition3.WorkshopTag = "E9_Blackout"));
            aircraftDefinition3.unitName = "E-9 Blackout";
            aircraftDefinition3.bogeyName = "Blackout";
            aircraftDefinition3.code = "E9";
            aircraftDefinition3.description = "Four-engine airborne early warning and control aircraft. Its dorsal radar covers air, ground and maritime contacts (400, 50 and 200 km). Ten internal jammers can cover ten selected contacts.";
            aircraftDefinition3.roleIdentity = aircraftDefinition2.roleIdentity;
            aircraftDefinition3.friendlyIcon = aircraftDefinition2.friendlyIcon;
            aircraftDefinition3.hostileIcon = aircraftDefinition2.hostileIcon;
            aircraftDefinition3.width = 44.2f;
            aircraftDefinition3.length = 43.65f;
            aircraftDefinition3.height = 12.68f;
            aircraftDefinition3.spawnOffset = new Vector3(0f, 3.27f, aircraftDefinition.spawnOffset.z);
            aircraftDefinition3.aircraftParameters = UnityEngine.Object.Instantiate(aircraftDefinition.aircraftParameters);
            AircraftParameters aircraftParameters = aircraftDefinition3.aircraftParameters;
            aircraftParameters.name = "E9_Blackout_Parameters";
            aircraftParameters.aircraftName = aircraftDefinition3.unitName;
            aircraftParameters.aircraftGLimit = 2.8f;
            aircraftParameters.rankRequired = 0;
            aircraftParameters.verticalLanding = false;
            aircraftParameters.maxSpeed = 280.55557f;
            aircraftParameters.takeoffSpeed = 76f;
            aircraftParameters.approachSpeed = 73f;
            aircraftParameters.landingSpeed = 68f;
            aircraftParameters.HUDExtras = book.aircraft.Single((AircraftDefinition x) => x.jsonKey == "trainer").aircraftParameters.HUDExtras;
            aircraftParameters.physicalHUDExtras = book.aircraft.Single((AircraftDefinition x) => x.jsonKey == "trainer").aircraftParameters.physicalHUDExtras;
            aircraftParameters.liveries = new List<AircraftParameters.Livery>
            {
                new AircraftParameters.Livery
                {
                    name = "Boscali Defense Force | 79-0001"
                }
            };
            aircraftDefinition3.unitPrefab = UnityEngine.Object.Instantiate(aircraftDefinition.unitPrefab, gameObject.transform, worldPositionStays: false);
            Aircraft component = aircraftDefinition3.unitPrefab.GetComponent<Aircraft>();
            ((Unit)component).definition = aircraftDefinition3;
            Plugin.Set(component.GetComponent<NetworkIdentity>(), "_prefabHash", 1161385797);
            Displays.PrepareEagle(aircraftParameters, gameObject.transform);
            Model model = new Model("eagle.bin", "eagle.jpg");
            model.Insignia = BdfInsignia.ForEagle(book, model.Paint);
            PatrolPaint.Register(aircraftParameters.liveries[0], "0ced9ad69491498c92f0000000000004", model.Paint, new Color32(166, 172, 177, byte.MaxValue));
            aircraftDefinition3.roleIdentity.antiAir = 0.65f;
            aircraftDefinition3.roleIdentity.antiMissile = 1f;
            Dictionary<string, AeroPart> dictionary = Airframe.Fit(component, model, eagle: true);
            PackDamage.Fit(dictionary, aircraftDefinition);
            WeaponMount weaponMount2 = UnityEngine.Object.Instantiate(weaponMount);
            weaponMount2.name = (weaponMount2.jsonKey = "E9_AWACS");
            weaponMount2.info = UnityEngine.Object.Instantiate(weaponMount.info);
            weaponMount2.info.name = "E9_AWACS_Info";
            weaponMount2.mountName = (weaponMount2.info.weaponName = "E-9 AWACS Radome");
            weaponMount2.info.shortName = "AWACS 400";
            weaponMount2.info.description = "Dorsal early-warning radar. Air 400 km, land 50 km, maritime 200 km.";
            weaponMount2.prefab = UnityEngine.Object.Instantiate(weaponMount.prefab, gameObject.transform, worldPositionStays: false);
            weaponMount2.prefab.name = "E9_AWACS";
            weaponMount2.prefab.transform.localPosition = Station;
            MeshFilter[] componentsInChildren = weaponMount2.prefab.GetComponentsInChildren<MeshFilter>(includeInactive: true);
            for (int num = 0; num < componentsInChildren.Length; num++)
            {
                componentsInChildren[num].sharedMesh = null;
            }
            Radar componentInChildren = weaponMount2.prefab.GetComponentInChildren<Radar>(includeInactive: true);
            componentInChildren.RadarParameters.maxRange = 400000f;
            componentInChildren.gameObject.AddComponent<BlackoutSurfaceRadar>();
            ColorableMount component2 = weaponMount2.prefab.GetComponent<ColorableMount>();
            if ((bool)component2)
            {
                UnityEngine.Object.DestroyImmediate(component2);
            }
            object obj = Plugin.Get<Array>(componentInChildren, "rotators").Cast<object>().FirstOrDefault((object o) => Mathf.Abs(Plugin.Get<Vector3>(o, "axis").y) > 0f);
            Transform transform = ((obj == null) ? Plugin.Get<Transform>(componentInChildren, "scanner") : Plugin.Get<Transform>(obj, "transform"));
            Plugin.Set(componentInChildren, "radarCone", 0f);
            componentInChildren.gameObject.AddComponent<BlackoutDome>().spinner = transform;
            // The braces meet the fixed bearing. Only the outer shell follows the spinner.
            model.Install("radomeBearing", gameObject.transform, weaponMount2.prefab.transform, "fixed radome hub");
            model.Install("radome", gameObject.transform, transform, "rotating surveillance antenna");
            AeroPart component3 = weaponMount2.prefab.GetComponent<AeroPart>();
            if ((bool)component3)
            {
                if (!component3.GetComponent<DamageSkin>())
                {
                    component3.gameObject.AddComponent<DamageSkin>();
                }
                Collider[] componentsInChildren2 = component3.GetComponentsInChildren<Collider>(includeInactive: true);
                for (int num = 0; num < componentsInChildren2.Length; num++)
                {
                    componentsInChildren2[num].enabled = false;
                }
                MeshCollider obj2 = component3.gameObject.GetComponent<MeshCollider>() ?? component3.gameObject.AddComponent<MeshCollider>();
                obj2.convex = true;
                obj2.enabled = true;
                model.InstallHull("radome", gameObject.transform, component3);
            }
            weaponMount2.prefab.transform.localPosition = Vector3.zero;
            Hardpoint hardpoint = new Hardpoint
            {
                part = dictionary["fuselage_R"],
                transform = Neptune.Pivot(component.transform, dictionary["fuselage_R"].transform, "E-9 dorsal mount", Station),
                HardpointIndex = 0,
                bayDoors = Array.Empty<BayDoor>(),
                BuiltInTurrets = Array.Empty<Turret>(),
                BuiltInWeapons = Array.Empty<Weapon>()
            };
            Plugin.EmptyArray(hardpoint, "pylonOptions");
            WeaponMount weaponMount3 = InternalJammers(book, gameObject.transform, component);
            Hardpoint hardpoint2 = new Hardpoint
            {
                part = dictionary["FastBomber1"],
                transform = Neptune.Pivot(component.transform, dictionary["FastBomber1"].transform, "Internal ECM rack", Vector3.zero),
                HardpointIndex = 1,
                bayDoors = Array.Empty<BayDoor>(),
                BuiltInTurrets = Array.Empty<Turret>(),
                BuiltInWeapons = Array.Empty<Weapon>()
            };
            Plugin.EmptyArray(hardpoint2, "pylonOptions");
            component.weaponManager.hardpointSets = new HardpointSet[2]
            {
                new HardpointSet
                {
                    name = "Dorsal surveillance radar",
                    hardpoints = new List<Hardpoint> { hardpoint },
                    weaponOptions = new List<WeaponMount> { weaponMount2 },
                    precludingHardpointSets = new List<byte>()
                },
                new HardpointSet
                {
                    name = "Internal ECM",
                    hardpoints = new List<Hardpoint> { hardpoint2 },
                    weaponOptions = new List<WeaponMount> { weaponMount3 },
                    precludingHardpointSets = new List<byte>()
                }
            };
            Loadout loadout = Neptune.Load(weaponMount2, weaponMount3);
            component.loadout = loadout;
            aircraftParameters.DefaultPlayerLoadout = Neptune.Load(weaponMount2, weaponMount3);
            aircraftParameters.StandardLoadouts = new StandardLoadout[1]
            {
                new StandardLoadout
                {
                    Name = "Airborne Early Warning",
                    FuelRatio = 0.75f,
                    loadout = loadout
                }
            };
            aircraftDefinition3.unitPrefab.name = "E9_Blackout";
            aircraftDefinition3.mass = dictionary.Values.Sum((AeroPart x) => x.mass);
            aircraftDefinition3.aircraftInfo = JsonUtility.FromJson<AircraftInfo>(JsonUtility.ToJson(aircraftDefinition.aircraftInfo));
            aircraftDefinition3.aircraftInfo.emptyWeight = aircraftDefinition3.mass;
            aircraftDefinition3.aircraftInfo.maxWeight = aircraftDefinition3.mass + component.GetComponentsInChildren<FuelTank>(includeInactive: true).Sum((FuelTank t) => t.FuelCapacity) + weaponMount2.emptyMass + weaponMount3.emptyMass;
            aircraftDefinition3.aircraftInfo.maxSpeed = aircraftParameters.maxSpeed * 3.6f;
            aircraftDefinition3.aircraftInfo.stallSpeed = 212f;
            aircraftDefinition3.aircraftInfo.maneuverability = 2.8f;
            Texture2D texture2D = Model.Texture("eagle-icon.png");
            aircraftDefinition3.mapIcon = Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f));
            aircraftDefinition3.mapIcon.name = "E-9 planform";
            weaponMount3.Initialize();
            book.weaponMounts.Add(weaponMount3);
            Encyclopedia.WeaponLookup.Add("E9_InternalJammers", weaponMount3);
            weaponMount2.Initialize();
            book.aircraft.Add(aircraftDefinition3);
            book.weaponMounts.Add(weaponMount2);
            Encyclopedia.WeaponLookup.Add("E9_AWACS", weaponMount2);
            Encyclopedia.Lookup.Add("E9_Blackout", aircraftDefinition3);
            INetworkDefinition[] array = new INetworkDefinition[3] { aircraftDefinition3, weaponMount2, weaponMount3 };
            foreach (INetworkDefinition networkDefinition in array)
            {
                networkDefinition.LookupIndex = book.IndexLookup.Count;
                book.IndexLookup.Add(networkDefinition);
            }
            Plugin.Set(book, "aircraftAndVehiclesCache", null);
            Plane = aircraftDefinition3;
            Plugin.Log.LogInfo("Registered E-9 Blackout with a 400 km Medusa-derived AWACS radar.");
        }
        catch (Exception ex)
        {
            if ((bool)gameObject)
            {
                UnityEngine.Object.Destroy(gameObject);
            }
            Plugin.Log.LogError("E-9 registration failed: " + ex);
        }
    }
}
