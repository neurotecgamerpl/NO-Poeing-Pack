using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace PoeingPack;

internal static class Fracture
{
    private static readonly Dictionary<string, int> masses = new Dictionary<string, int>
    {
        { "FastBomber1", 8200 },
        { "fuselage_F", 18900 },
        { "fuselage_FF", 25500 },
        { "fuselage_R", 8800 },
        { "cockpit", 8500 },
        { "nose", 2750 },
        { "tail", 4320 },
        { "tailcone", 1150 },
        { "fin", 1900 },
        { "finTip", 600 },
        { "rudder_L", 800 },
        { "rudder_R", 600 },
        { "cheek_F", 1250 },
        { "cheek_R", 1450 },
        { "gearbay", 3500 },
        { "wingroot", 4800 },
        { "wing1", 7500 },
        { "wing2", 3700 },
        { "wingtip", 950 },
        { "flap", 950 },
        { "aileron", 620 },
        { "pylonInner", 1200 },
        { "pylonOuter", 1150 },
        { "engines", 5550 },
        { "intake", 5550 },
        { "nozzles", 1150 },
        { "stabilizer", 2020 },
        { "elevator", 650 }
    };

    internal static void Fit(Dictionary<string, AeroPart> parts)
    {
        PhysicsMaterial sharedMaterial = new PhysicsMaterial("YAL-1 aircraft skin")
        {
            bounciness = 0f,
            bounceCombine = PhysicsMaterialCombine.Minimum,
            dynamicFriction = 0.52f,
            staticFriction = 0.64f,
            frictionCombine = PhysicsMaterialCombine.Average
        };
        foreach (KeyValuePair<string, AeroPart> part in parts)
        {
            AeroPart value = part.Value;
            string text = part.Key;
            if (!masses.ContainsKey(text))
            {
                text = (text.StartsWith("cheek_") ? text.Substring(0, text.Length - 1) : text.Substring(0, text.Length - 2));
            }
            value.mass = masses[text];
            Plugin.Set(value, "baseMass", value.mass);
            value.GetComponent<Collider>().sharedMaterial = sharedMaterial;
            Plugin.EmptyArray(value, "disintegrateObjects");
            FuelTank component = value.GetComponent<FuelTank>();
            if ((bool)component)
            {
                Plugin.EmptyArray(component, "connectedTanks");
            }
        }
        parts["FastBomber1"].GetComponent<Rigidbody>().mass = 166000f;
        if (parts.Values.Sum((AeroPart p) => p.mass) != 166000f)
        {
            throw new InvalidOperationException("Invalid YAL empty weight");
        }
    }

    internal static void Install(Harmony h)
    {
        h.Patch(AccessTools.Method(typeof(UnitPart), "ModifyMass"), new HarmonyMethod(typeof(Fracture), "ChangeMass"));
        h.Patch(AccessTools.Method(typeof(AeroPart), "CheckAttachment"), new HarmonyMethod(typeof(Fracture), "CheckJoint"));
        h.Patch(AccessTools.DeclaredMethod(typeof(AeroPart), "Break"), new HarmonyMethod(typeof(Fracture), "BeforeDetach"), new HarmonyMethod(typeof(Fracture), "Detached"));
    }

    private static bool IsPackAirframe(AeroPart p)
    {
        if ((bool)p.parentUnit && (bool)p.parentUnit.definition)
        {
            if (!(p.parentUnit.definition == Plugin.Plane))
            {
                if (!(p.parentUnit.definition == Neptune.Plane))
                {
                    return p.parentUnit.definition == Eagle.Plane;
                }
                return true;
            }
            return true;
        }
        return false;
    }

    private static bool ChangeMass(UnitPart __instance, float amount)
    {
        AeroPart aeroPart = __instance as AeroPart;
        if (!aeroPart || !IsPackAirframe(aeroPart) || !aeroPart.rb)
        {
            return true;
        }
        Aircraft aircraft = (Aircraft)aeroPart.parentUnit;
        if (aeroPart.rb.gameObject == aeroPart.gameObject && (!aircraft.simplePhysics || !(aeroPart.rb == aircraft.rb)) && (!aeroPart.TryGetComponent<DamageSkin>(out var component) || !component.compound))
        {
            return true;
        }
        aeroPart.mass += amount;
        aeroPart.rb.mass = Mathf.Max(1f, aeroPart.rb.mass + amount);
        return false;
    }

    private static bool CheckJoint(AeroPart __instance)
    {
        if (!IsPackAirframe(__instance) || __instance.Joints.Length != 1)
        {
            return true;
        }
        Joint joint = __instance.Joints[0].joint;
        if ((bool)joint && !(joint.breakForce <= 0f))
        {
            return joint.breakTorque <= 0f;
        }
        return true;
    }

    private static bool BeforeDetach(AeroPart __instance, ref Rigidbody __state)
    {
        if (!IsPackAirframe(__instance))
        {
            return true;
        }
        DamageSkin component = __instance.GetComponent<DamageSkin>();
        object info = Plugin.Get<object>(__instance, "attachInfo");
        if (!component || component.separated || !Plugin.Get<bool>(info, "Valid") || Plugin.Get<bool>(info, "Broken"))
        {
            return false;
        }
        Contacts.BeforeSplit((Aircraft)__instance.parentUnit);
        component.separated = true;
        __state = __instance.rb;
        return true;
    }

    private static void Detached(AeroPart __instance, Rigidbody __state)
    {
        if (!__state || !__instance.rb)
        {
            return;
        }
        Rigidbody rb = __instance.rb;
        if (rb != __state)
        {
            AeroPart[] componentsInChildren = __instance.GetComponentsInChildren<AeroPart>();
            __instance.GetComponent<DamageSkin>().compound = componentsInChildren.Length > 1;
            AeroPart[] array = componentsInChildren;
            foreach (AeroPart aeroPart in array)
            {
                if (aeroPart.GetComponentInParent<Rigidbody>() == rb)
                {
                    aeroPart.rb = rb;
                }
            }
        }
        else
        {
            PartJoint[] joints = __instance.Joints;
            foreach (PartJoint partJoint in joints)
            {
                if ((bool)partJoint.joint)
                {
                    partJoint.joint.breakForce = 0f;
                    partJoint.joint.breakTorque = 0f;
                    if (__instance.TryGetComponent<NeptuneImpact>(out var component) && (component.tailSurface || component.wingSurface))
                    {
                        UnityEngine.Object.Destroy(partJoint.joint);
                    }
                }
            }
        }
        rb.maxDepenetrationVelocity = 2f;
        rb.angularDamping = 0.55f;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
    }
}
