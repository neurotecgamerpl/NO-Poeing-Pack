using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PoeingPack;

internal static class NeptuneAirframe
{
    internal static void BalanceParts(Aircraft __instance)
    {
        if (!Neptune.Plane || __instance.definition != Neptune.Plane)
        {
            return;
        }
        foreach (UnitPart item in __instance.partLookup)
        {
            Rigidbody rb = item.rb;
            if ((bool)rb && !(rb.gameObject != item.gameObject))
            {
                rb.centerOfMass = ((item is AeroPart aeroPart && (bool)aeroPart.CenterOfMass) ? rb.transform.InverseTransformPoint(aeroPart.CenterOfMass.position) : Vector3.zero);
                Vector3 inertiaTensor = rb.inertiaTensor;
                float b = rb.mass * 0.65f;
                rb.inertiaTensor = new Vector3(Mathf.Max(inertiaTensor.x, b), Mathf.Max(inertiaTensor.y, b), Mathf.Max(inertiaTensor.z, b));
                rb.solverIterations = Mathf.Max(32, rb.solverIterations);
                rb.solverVelocityIterations = 6;
            }
        }
    }

    private static AnimationCurve AccelerationCurve(AnimationCurve donor)
    {
        SortedSet<float> sortedSet = new SortedSet<float>(donor.keys.Select((Keyframe k) => k.time));
        for (int num = 0; num <= 240; num += 10)
        {
            sortedSet.Add(num);
        }
        sortedSet.Add(245f);
        List<Keyframe> list = new List<Keyframe>();
        foreach (float t in sortedSet)
        {
            if (t > 245f || t < 0f)
            {
                list.Add(donor.keys.First((Keyframe k) => k.time == t));
            }
            else
            {
                list.Add(new Keyframe(t, At(t), (At(t) - At(t - 0.05f)) / 0.05f, (At(t + 0.05f) - At(t)) / 0.05f));
            }
        }
        return new AnimationCurve(list.ToArray())
        {
            preWrapMode = donor.preWrapMode,
            postWrapMode = donor.postWrapMode
        };
        float At(float v)
        {
            return donor.Evaluate(v) * Factor(v);
        }
        static float Factor(float v)
        {
            return 1.058f - 0.058f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(180f, 245f, v));
        }
    }

    private static Vector3 Position(string name)
    {
        int num = ((!name.EndsWith("_L")) ? 1 : (-1));
        switch (name.Split('_')[0])
        {
            case "fuselage":
                if (!name.EndsWith("_F"))
                {
                    return Neptune.Point(0f, -6.2f, 2.4f);
                }
                return Neptune.Point(0f, 9f, 2.4f);
            case "cockpit":
                return Neptune.Point(0f, 15.2f, 2.7f);
            case "nose":
                return Neptune.Point(0f, 18f, 2.35f);
            case "tail":
                return Neptune.Point(0f, -14.5f, 2.6f);
            case "hstab":
                return Neptune.Point(0f, -15.8f, 6f);
            case "rudder":
                return Neptune.Point((float)num * 0.07f, -17.8f, 6f);
            case "vstab1":
                return Neptune.Point((float)num * 4f, -16f, 3.8f);
            case "vstab2":
                return Neptune.Point((float)num * 4.65f, -17.4f, 3.85f);
            case "engine":
                return Neptune.Point((float)num * 4.9f, 3.55f, 0.72f);
            case "intake":
                return Neptune.Point((float)num * 4.9f, 5.25f, 0.69f);
            case "nozzle":
                return Neptune.Point((float)num * 4.9f, 1.35f, 0.71f);
            case "nacelle":
                return Neptune.Point((float)num * 4.86f, 3.1f, 1.75f);
            case "gearbay":
                return Neptune.Point((float)num * 3f, -0.5f, 1.06f);
            case "wing1a":
                return Neptune.Point((float)num * 6.4f, 0.55f, 1.95f);
            case "wing1b":
                return Neptune.Point((float)num * 6.9f, -1.7f, 1.84f);
            case "wing2":
                return Neptune.Point((float)num * 13f, -3.3f, 2.51f);
            case "wingtip":
                return Neptune.Point((float)num * 16.8f, -5.45f, 2.88f);
            case "aileron":
                return Neptune.Point((float)num * 13.4f, -4f, 2.52f);
            case "flap":
                return Neptune.Point((float)num * 6.8f, -2.17f, 1.82f);
            default:
                throw new ArgumentException("Unknown P-5 section " + name);
        }
    }

    private static void Link(AeroPart child, AeroPart parent)
    {
        child.transform.SetParent(parent.transform, worldPositionStays: true);
        child.Joints = new PartJoint[1]
        {
            new PartJoint
            {
                connectedPart = parent,
                breakForce = 9000000f,
                breakTorque = 13500000f,
                solverIterations = 18
            }
        };
    }

    private static void ShowSurface(Aircraft ac, Model model, AeroPart owner, string key, Vector3 station, Vector3 axis, int channel, float travel)
    {
        Transform transform = Neptune.Pivot(ac.transform, owner.transform, "P-5 hinge " + key, station);
        ControlSurface o = owner.GetComponent<ControlSurface>() ?? owner.gameObject.AddComponent<ControlSurface>();
        Vector3 rhs = ((channel == 2) ? Vector3.right : Vector3.up);
        transform.rotation = ac.transform.rotation * Quaternion.LookRotation(Vector3.Cross(axis, rhs), Vector3.Cross(Vector3.Cross(axis, rhs), axis));
        Transform transform2 = new GameObject("P-5 servo " + key).transform;
        transform2.SetParent(transform, worldPositionStays: false);
        Plugin.Set(o, "visibleMesh", transform2.gameObject);
        Plugin.Set(o, "attachedSurface", owner);
        Plugin.Set(o, "pitchRange", (channel == 1 || channel == 3) ? travel : 0f);
        Plugin.Set(o, "rollRange", (channel == 0) ? travel : 0f);
        Plugin.Set(o, "yawRange", (channel == 2) ? travel : 0f);
        Plugin.Set(o, "flap", channel == 3);
        Plugin.Set(o, "servoSpeed", 55f);
        Plugin.Set(o, "maxSplit", 0f);
        Plugin.Set(o, "splitDrag", 0f);
        Plugin.Set(o, "brakeRange", 0f);
        Transform transform3 = Neptune.Pivot(ac.transform, transform2, "P-5 surface normal", station);
        transform3.rotation = ac.transform.rotation * ((channel == 2) ? Quaternion.Euler(0f, 0f, -90f) : Quaternion.identity);
        Plugin.Set(owner, "liftNormal", transform3);
        Renderer renderer = model.Install(key, ac.transform, transform2, key.Substring(1));
        model.BindDamage(owner, key, ac.transform, renderer);
        model.InstallHull(key, ac.transform, owner);
    }

    internal static Dictionary<string, AeroPart> Fit(Aircraft ac, Model model, Model fittings)
    {
        Transform transform = ac.transform;
        AeroPart component = ac.GetComponent<AeroPart>();
        component.name = "Darkreach";
        Dictionary<string, AeroPart> parts = ac.GetComponentsInChildren<AeroPart>(includeInactive: true).ToDictionary((AeroPart p) => p.name);
        AeroPart[] componentsInChildren = ac.GetComponentsInChildren<AeroPart>(includeInactive: true);
        foreach (AeroPart aeroPart in componentsInChildren)
        {
            bool flag = aeroPart.name.StartsWith("wing1") || aeroPart.name.StartsWith("wing2") || aeroPart.name.StartsWith("flap_") || aeroPart.name.StartsWith("aileron_");
            Plugin.Set(aeroPart, "centerOfLift", flag ? (Vector3.forward * 2.35f) : Vector3.zero);
            if (aeroPart.name.StartsWith("engine_") || aeroPart.name.StartsWith("nacelle_") || aeroPart.name.StartsWith("intake_") || aeroPart.name.StartsWith("gearbay_"))
            {
                aeroPart.SetWingArea(aeroPart.WingArea * 0.14f);
            }
            if (aeroPart != component)
            {
                aeroPart.transform.position = transform.TransformPoint(Position(aeroPart.name));
            }
            if ((bool)aeroPart.CenterOfMass && aeroPart.CenterOfMass != aeroPart.transform)
            {
                aeroPart.CenterOfMass.position = aeroPart.transform.position;
            }
            if (aeroPart.name.StartsWith("wing1") || aeroPart.name.StartsWith("wing2") || aeroPart.name.StartsWith("wingtip"))
            {
                Transform transform2 = Neptune.Pivot(transform, aeroPart.transform, "P-5 wing incidence", Position(aeroPart.name));
                transform2.rotation = transform.rotation * Quaternion.Euler(-3.8f, 0f, 0f);
                Plugin.Set(aeroPart, "liftNormal", transform2);
                aeroPart.SetWingArea(aeroPart.WingArea * 1.14f);
            }
            if (aeroPart.name.StartsWith("vstab1_"))
            {
                Transform transform3 = Neptune.Pivot(transform, aeroPart.transform, "P-5 tailplane lift", Position(aeroPart.name));
                transform3.rotation = transform.rotation * Quaternion.Euler(2.4f, 0f, aeroPart.name.EndsWith("_L") ? (-5f) : 5f);
                Plugin.Set(aeroPart, "liftNormal", transform3);
            }
        }
        foreach (KeyValuePair<string, float> item in new Dictionary<string, float>
        {
            { "tail", -1680f },
            { "vstab1_L", -980f },
            { "vstab1_R", -980f },
            { "fuselage_F", 1940f },
            { "cockpit", 1400f },
            { "nose", 300f }
        })
        {
            AeroPart aeroPart2 = parts[item.Key];
            aeroPart2.mass += item.Value;
            Plugin.Set(aeroPart2, "baseMass", aeroPart2.mass);
        }
        foreach (KeyValuePair<string, AeroPart> item2 in parts)
        {
            AeroPart value = item2.Value;
            if (!value.GetComponent<DamageSkin>())
            {
                value.gameObject.AddComponent<DamageSkin>();
            }
            Plugin.EmptyArray(value, "disintegrateObjects");
        }
        Link(parts["hstab"], parts["tail"]);
        string[] array = new string[2] { "L", "R" };
        foreach (string side in array)
        {
            Func<string, AeroPart> func = (string text5) => parts[text5 + "_" + side];
            Link(func("wing1a"), component);
            Link(func("wing1b"), func("wing1a"));
            Link(func("wing2"), func("wing1a"));
            Link(func("wingtip"), func("wing2"));
            Link(func("aileron"), func("wing2"));
            Link(func("flap"), func("wing1b"));
            Link(func("nacelle"), func("wing1a"));
            Link(func("engine"), func("nacelle"));
            Link(func("intake"), func("engine"));
            Link(func("nozzle"), func("engine"));
            Link(func("gearbay"), component);
            Link(func("vstab1"), parts["tail"]);
            Link(func("vstab2"), func("vstab1"));
            Link(func("rudder"), parts["hstab"]);
        }
        array = new string[5] { "fuselage_F", "fuselage_R", "tail", "cockpit", "nose" };
        foreach (string key in array)
        {
            AeroPart aeroPart3 = parts[key];
            Link(aeroPart3, aeroPart3.transform.parent.GetComponent<AeroPart>());
        }
        foreach (KeyValuePair<string, AeroPart> item3 in parts)
        {
            AeroPart value2 = item3.Value;
            if (!(value2 == component))
            {
                PartJoint partJoint = value2.Joints[0];
                float num2;
                float num3;
                switch (item3.Key.Split('_')[0])
                {
                    case "fuselage":
                        num2 = 6050000f;
                        num3 = 9500000f;
                        break;
                    case "tail":
                        num2 = 2950000f;
                        num3 = 4550000f;
                        break;
                    case "cockpit":
                        num2 = 5900000f;
                        num3 = 8600000f;
                        break;
                    case "nose":
                        num2 = 5200000f;
                        num3 = 8500000f;
                        break;
                    case "wing1a":
                        num2 = 3900000f;
                        num3 = 8750000f;
                        break;
                    case "wing1b":
                        num2 = 700000f;
                        num3 = 1000000f;
                        break;
                    case "wing2":
                        num2 = 500000f;
                        num3 = 1060000f;
                        break;
                    case "wingtip":
                        num2 = 135000f;
                        num3 = 195000f;
                        break;
                    case "vstab1":
                    case "hstab":
                        num2 = 690000f;
                        num3 = 740000f;
                        break;
                    case "flap":
                    case "aileron":
                        num2 = 220000f;
                        num3 = 320000f;
                        break;
                    case "nacelle":
                    case "engine":
                        num2 = 1300000f;
                        num3 = 1850000f;
                        break;
                    default:
                        num2 = 1550000f;
                        num3 = 2450000f;
                        break;
                }
                if (item3.Key == "fuselage_R")
                {
                    num2 *= 0.85f;
                    num3 *= 0.85f;
                }
                partJoint.breakForce = num2;
                partJoint.breakTorque = num3;
                partJoint.solverIterations = 18;
                FuelTank component2 = value2.GetComponent<FuelTank>();
                if ((bool)component2)
                {
                    Plugin.EmptyArray(component2, "connectedTanks");
                }
            }
        }
        array = new string[23]
        {
            "Darkreach", "fuselage_F", "fuselage_R", "cockpit", "nose", "tail", "wing1a_L", "wing1a_R", "wing1b_L", "wing1b_R",
            "wing2_L", "wing2_R", "hstab", "vstab1_L", "vstab1_R", "nacelle_L", "nacelle_R", "engine_L", "engine_R", "intake_L",
            "intake_R", "wingtip_L", "wingtip_R"
        };
        foreach (string text in array)
        {
            AeroPart aeroPart4 = parts[text];
            NeptuneImpact neptuneImpact = aeroPart4.gameObject.AddComponent<NeptuneImpact>();
            neptuneImpact.section = aeroPart4;
            neptuneImpact.aftBarrel = text == "fuselage_R";
            if (text.StartsWith("wing"))
            {
                neptuneImpact.wingSurface = true;
                string text2 = text.Substring(text.Length - 1);
                if (text.StartsWith("wing1"))
                {
                    neptuneImpact.outboard = parts["wing2_" + text2];
                }
                if (text.StartsWith("wing2"))
                {
                    neptuneImpact.outboard = parts["wingtip_" + text2];
                }
            }
            neptuneImpact.aircraft = ac;
            neptuneImpact.forwardJoint = ((aeroPart4 == component) ? parts["fuselage_F"] : aeroPart4);
            if (text.StartsWith("nacelle_") || text.StartsWith("engine_") || text.StartsWith("intake_"))
            {
                neptuneImpact.supportedWing = parts["wing1a_" + text[text.Length - 1]];
            }
            else if (aeroPart4 == component)
            {
                neptuneImpact.aftJoint = parts["fuselage_R"];
                neptuneImpact.leftRoot = parts["wing1a_L"];
                neptuneImpact.rightRoot = parts["wing1a_R"];
            }
            else if (text == "tail")
            {
                neptuneImpact.leftRoot = parts["vstab1_L"];
                neptuneImpact.rightRoot = parts["vstab1_R"];
                neptuneImpact.fin = parts["hstab"];
                neptuneImpact.tailGroup = neptuneImpact;
            }
            else if (text == "fuselage_R")
            {
                neptuneImpact.aftJoint = parts["tail"];
            }
        }
        NeptuneImpact component3 = parts["tail"].GetComponent<NeptuneImpact>();
        parts["fuselage_R"].GetComponent<NeptuneImpact>().tailGroup = component3;
        array = new string[3] { "hstab", "vstab1_L", "vstab1_R" };
        foreach (string key2 in array)
        {
            parts[key2].GetComponent<NeptuneImpact>().tailSurface = true;
        }
        MeshFilter[] componentsInChildren2 = ac.GetComponentsInChildren<MeshFilter>(includeInactive: true);
        foreach (MeshFilter meshFilter in componentsInChildren2)
        {
            Renderer component4 = meshFilter.GetComponent<Renderer>();
            if ((bool)component4 && (bool)component4.sharedMaterial && !component4.sharedMaterial.name.Contains("parachute") && meshFilter.name != "chocks" && !meshFilter.name.StartsWith("navlight_") && meshFilter.name != "gearlight_F")
            {
                meshFilter.sharedMesh = null;
            }
        }
        foreach (KeyValuePair<string, AeroPart> item4 in parts)
        {
            AeroPart value3 = item4.Value;
            string key3 = item4.Key;
            if (model.Has("$structure_" + key3))
            {
                model.Install("$structure_" + key3, transform, value3.transform, "internal structure " + key3);
            }
            if (model.Has(key3))
            {
                Renderer renderer = model.Install(key3, transform, value3.transform, key3);
                model.InstallHull(key3, transform, value3);
                model.BindDamage(value3, key3, transform, renderer);
                continue;
            }
            MeshCollider component5 = value3.GetComponent<MeshCollider>();
            if ((bool)component5)
            {
                Mesh mesh = new Mesh
                {
                    name = "P-5 " + key3 + " fitting"
                };
                float num4 = (key3.StartsWith("gearbay") ? 0.23f : 0.12f);
                mesh.vertices = new Vector3[6]
                {
                    Vector3.up * num4,
                    Vector3.down * num4,
                    Vector3.right * num4,
                    Vector3.left * num4,
                    Vector3.forward * num4,
                    Vector3.back * num4
                };
                mesh.triangles = new int[24]
                {
                    0, 4, 2, 0, 3, 4, 0, 5, 3, 0,
                    2, 5, 1, 2, 4, 1, 4, 3, 1, 3,
                    5, 1, 5, 2
                };
                mesh.RecalculateBounds();
                component5.sharedMesh = mesh;
                component5.convex = true;
            }
        }
        Transform transform4 = parts["cockpit"].transform;
        model.Install("$deck", transform, transform4, "flight deck");
        var detail = new Model("neptune-deck.bin", "neptune-deck.png");
        detail.Install("$deckDetail", transform, transform4, "panel details");
        Renderer renderer2 = model.Install("$glass", transform, transform4, "windscreen");
        renderer2.sharedMaterials = FlightDeck.WindshieldMaterials(renderer2.sharedMaterial);
        transform4.gameObject.AddComponent<NeptuneWindscreen>().glass = renderer2;
        ac.cockpitViewPoint = Neptune.Pivot(transform, transform4, "P-5 pilot eye", Neptune.Point(-0.461f, 16.31f, 3.105f));
        for (int num5 = 0; num5 < ac.pilots.Length; num5++)
        {
            if ((bool)ac.pilots[num5])
            {
                ac.pilots[num5].transform.SetPositionAndRotation(transform.TransformPoint(Neptune.Point((num5 == 0) ? (-0.461f) : 0.501f, 16.21f, 2.43f)), transform.rotation);
            }
        }
        Cockpit componentInChildren = ac.cockpit.GetComponentInChildren<Cockpit>(includeInactive: true);
        Renderer donor = Plugin.Get<Renderer>(componentInChildren, "tacScreenRender");
        Plugin.Set(ac, "cockpitRenderers", NeptuneFlightDeck.Fit(ac, model, transform4, componentInChildren, donor));
        Turbofan[] componentsInChildren3 = ac.GetComponentsInChildren<Turbofan>(includeInactive: true);
        foreach (Turbofan turbofan in componentsInChildren3)
        {
            bool num6 = turbofan.name.EndsWith("_L");
            string text3 = (num6 ? "L" : "R");
            int num7 = ((!num6) ? 1 : (-1));
            AeroPart aeroPart5 = parts["engine_" + text3];
            Transform transform5 = Neptune.Pivot(transform, aeroPart5.transform, "P-5 fan shaft " + text3, Neptune.Point((float)num7 * 4.9f, 4.83f, 0.68f));
            transform5.gameObject.AddComponent<FanRotor>().engine = turbofan;
            model.Install("$fan" + text3, transform, transform5, "fan " + text3);
            turbofan.staticThrust = 142000f;
            Plugin.Set(turbofan, "spoolRate", Plugin.Get<float>(turbofan, "spoolRate") * 1.14f);
            Plugin.Set(turbofan, "speedThrust", AccelerationCurve(Plugin.Get<AnimationCurve>(turbofan, "speedThrust")));
            Plugin.Set(turbofan, "thrustVectoring", Vector3.zero);
            Plugin.EmptyArray(turbofan, "vectoringTransforms");
            Plugin.Set(turbofan, "throttleRemap", new Vector2(0f, 1f));
            JetNozzle[] array2 = Plugin.Get<JetNozzle[]>(turbofan, "nozzles");
            foreach (JetNozzle obj in array2)
            {
                obj.transform.position = transform.TransformPoint(Neptune.Point((float)num7 * 4.9f, 1.32f, 0.71f));
                Plugin.Get<Transform>(obj, "thrustTransform").rotation = transform.rotation;
            }
            ShowSurface(ac, model, parts["aileron_" + text3], "$aileron" + text3, Neptune.Point(0.015f + (float)(num7 * 12), -3.2536001f, 2.343f), new Vector3(1f, (float)num7 * 0.098f, (float)(-num7) * 0.3733f), 0, num7 * 21);
            ShowSurface(ac, model, parts["vstab2_" + text3], "$elevator" + text3, Neptune.Point(0.015f + (float)num7 * 3.45f, -18.300724f, 3.7959251f), new Vector3(1f, (float)num7 * 0.0765f, (float)(-num7) * 0.3885f), 1, -24f);
            ShowSurface(ac, model, parts["flap_" + text3], "$flap" + text3, Neptune.Point(0.015f + (float)num7 * 7.8f, -1.6857401f, 1.9314001f), new Vector3(1f, (float)num7 * 0.098f, (float)(-num7) * 0.3733f), 3, 18f);
        }
        ac.GetComponentInChildren<NeptuneFlightDeck>(includeInactive: true).flapServo = Plugin.Get<GameObject>(parts["flap_L"].GetComponent<ControlSurface>(), "visibleMesh").transform;
        bool[] array3 = new bool[2] { false, true };
        foreach (bool flag2 in array3)
        {
            AeroPart aeroPart6 = parts[flag2 ? "rudder_R" : "rudder_L"];
            ShowSurface(ac, model, aeroPart6, flag2 ? "$rudderUpper" : "$rudder", Neptune.Point(0.015f, -16.63f, 4.5f), new Vector3(0f, 1f, -0.411f), 2, -24f);
            aeroPart6.SetWingArea(flag2 ? 2.45f : 3.05f);
        }
        AeroPart aeroPart7 = parts["hstab"];
        Transform transform6 = Neptune.Pivot(transform, aeroPart7.transform, "P-5 fin normal", Position("hstab"));
        transform6.rotation = transform.rotation * Quaternion.Euler(0f, 0f, -90f);
        Plugin.Set(aeroPart7, "liftNormal", transform6);
        aeroPart7.SetWingArea(12f);
        parts["vstab2_L"].SetWingArea(9.5f);
        parts["vstab2_R"].SetWingArea(9.5f);
        Airbrake[] componentsInChildren4 = ac.GetComponentsInChildren<Airbrake>(includeInactive: true);
        for (int num9 = 0; num9 < componentsInChildren4.Length; num9++)
        {
            componentsInChildren4[num9].enabled = false;
        }
        array = new string[2] { "L", "R" };
        foreach (string text4 in array)
        {
            NeptuneSpoilers.Fit(ac, parts["wing1b_" + text4], model, fittings, outer: false, text4);
            NeptuneSpoilers.Fit(ac, parts["wing2_" + text4], model, fittings, outer: true, text4);
        }
        ac.GetComponentInChildren<NeptuneFlightDeck>(includeInactive: true).spoilerBanks = ac.GetComponentsInChildren<NeptuneSpoilers>(includeInactive: true);
        LandingGear[] componentsInChildren5 = ac.GetComponentsInChildren<LandingGear>(includeInactive: true);
        Model model2 = new Model("neptune-gear.bin", "neptune.jpg", model.SkinTexture);
        model2.Paint.name = "P-5 neptune gear covers";
        LandingGear[] array4 = componentsInChildren5;
        foreach (LandingGear native in array4)
        {
            NeptuneGear.Fit(ac, native, model, fittings, model2, parts);
        }
        FlareEjector[] componentsInChildren6 = ac.GetComponentsInChildren<FlareEjector>(includeInactive: true);
        for (int num10 = 0; num10 < componentsInChildren6.Length; num10++)
        {
            FlareEjector.EjectionPoint[] array5 = Plugin.Get<FlareEjector.EjectionPoint[]>(componentsInChildren6[num10], "ejectionPoints");
            for (int num11 = 0; num11 < array5.Length; num11++)
            {
                int num12 = ((num11 % 2 != 0) ? 1 : (-1));
                AeroPart aeroPart8 = parts["fuselage_R"];
                float num13 = -10.89f + Mathf.Lerp(-0.27f, 0.27f, ((float)(num11 / 2) + 0.5f) / Mathf.Ceil((float)array5.Length * 0.5f));
                float num14 = 0.983f - (num13 + 10.65f) * 0.209f;
                Transform transform7 = Neptune.Pivot(transform, aeroPart8.transform, "P-5 flare outlet " + num11, Neptune.Point(0.015f + (float)num12 * 1.03f, num13, num14 - 0.018f));
                transform7.rotation = transform.rotation * Quaternion.LookRotation(new Vector3((float)num12 * 0.45f, -1f, -0.28f), Vector3.forward);
                array5[num11].transform = transform7;
                array5[num11].part = aeroPart8;
            }
        }
        NavLights[] componentsInChildren7 = ac.GetComponentsInChildren<NavLights>(includeInactive: true);
        for (int num15 = 0; num15 < componentsInChildren7.Length; num15++)
        {
            foreach (object item5 in Plugin.Get<Array>(componentsInChildren7[num15], "navLights"))
            {
                Renderer renderer3 = Plugin.Get<Renderer>(item5, "renderer");
                if (!renderer3)
                {
                    continue;
                }
                if (renderer3.name == "gearlight_F")
                {
                    NeptuneGear neptuneGear = ac.GetComponentsInChildren<NeptuneGear>(includeInactive: true).Single((NeptuneGear g) => g.nose);
                    renderer3.transform.SetParent(neptuneGear.leg, worldPositionStays: true);
                    renderer3.transform.SetPositionAndRotation(transform.TransformPoint(Neptune.Point(0.015f, 15.1f, 0.32f)), transform.rotation);
                }
                if (!renderer3.name.StartsWith("navlight_"))
                {
                    continue;
                }
                bool flag3 = renderer3.name.EndsWith("_L");
                AeroPart aeroPart9 = parts["wingtip_" + (flag3 ? "L" : "R")];
                renderer3.transform.SetParent(aeroPart9.transform, worldPositionStays: true);
                renderer3.transform.position = transform.TransformPoint(model.SurfacePoint("wingtip_" + (flag3 ? "L" : "R"), Neptune.Point(flag3 ? (-18.35f) : 18.36f, -6.5f, 3.82f)));
                GameObject[] array6 = Plugin.Get<GameObject[]>(item5, "objects");
                foreach (GameObject gameObject in array6)
                {
                    if ((bool)gameObject)
                    {
                        gameObject.transform.SetParent(renderer3.transform, worldPositionStays: true);
                        gameObject.transform.localPosition = Vector3.zero;
                    }
                }
            }
        }
        foreach (KeyValuePair<string, AeroPart> item6 in parts)
        {
            AeroPart value4 = item6.Value;
            if (item6.Key == "cockpit")
            {
                Transform value5 = Neptune.Pivot(transform, value4.transform, "P-5 nose lift reference", transform.InverseTransformPoint(value4.transform.position));
                Plugin.Set(value4, "liftNormal", value5);
            }
            Transform value6 = Neptune.Pivot(transform, value4.transform, "P-5 physical mass centre", transform.InverseTransformPoint(value4.transform.position) + new Vector3((value4 == component) ? 0f : 0.015f, 0f, 0f));
            Plugin.Set(value4, "centerOfMass", value6);
        }
        return parts;
    }
}
