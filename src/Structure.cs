using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PoeingPack;

internal static class Structure
{
    private static void Mount(AeroPart child, AeroPart parent, float force, float torque)
    {
        child.transform.SetParent(parent.transform, worldPositionStays: true);
        child.Joints = new PartJoint[1]
        {
            new PartJoint
            {
                connectedPart = parent,
                breakForce = force,
                breakTorque = torque,
                solverIterations = 18
            }
        };
    }

    private static AeroPart Add(string name, Aircraft plane, AeroPart parent, AeroPart donor, Vector3 station, float mass, float force)
    {
        GameObject gameObject = new GameObject(name);
        gameObject.layer = donor.gameObject.layer;
        gameObject.transform.SetParent(parent.transform, worldPositionStays: false);
        gameObject.transform.SetPositionAndRotation(plane.transform.TransformPoint(station), plane.transform.rotation);
        MeshCollider meshCollider = gameObject.AddComponent<MeshCollider>();
        meshCollider.convex = true;
        MeshCollider component = donor.GetComponent<MeshCollider>();
        if ((bool)component)
        {
            ((Collider)meshCollider).sharedMaterial = ((Collider)component).sharedMaterial;
        }
        AeroPart aeroPart = gameObject.AddComponent<AeroPart>();
        aeroPart.parentUnit = plane;
        string[] array = new string[6] { "armorProperties", "impactDamage", "hitSound", "structuralThreshold", "integrityThreshold", "airfoil" };
        foreach (string name2 in array)
        {
            Plugin.Set(aeroPart, name2, Plugin.Field(donor, name2).GetValue(donor));
        }
        Plugin.Set(aeroPart, "damageMaterial", new DamageMaterial
        {
            indices = new byte[0]
        });
        Plugin.Set(aeroPart, "disintegrationEffects", new GameObject[0]);
        Plugin.Set(aeroPart, "disintegrateObjects", new GameObject[0]);
        Plugin.Set(aeroPart, "centerOfMass", gameObject.transform);
        aeroPart.mass = mass;
        donor.mass -= mass;
        Mount(aeroPart, parent, force, force * 1.6f);
        return aeroPart;
    }

    internal static void Fit(Aircraft ac, Dictionary<string, AeroPart> parts)
    {
        AeroPart aeroPart = parts["tail"];
        AeroPart aeroPart2 = Add("fin", ac, aeroPart, aeroPart, new Vector3(0f, 6.6f, -29f), aeroPart.mass * 0.12f, 5600000f);
        parts.Add("fin", aeroPart2);
        parts["finTip"] = Add("finTip", ac, aeroPart2, aeroPart2, new Vector3(0f, 11.3f, -30f), 1f, 4100000f);
        parts["tailcone"] = Add("tailcone", ac, aeroPart, aeroPart, new Vector3(0f, 1.7f, -30.3f), 1f, 4500000f);
        string[] array = new string[2] { "_L", "_R" };
        foreach (string text in array)
        {
            float num = ((!(text == "_L")) ? 1 : (-1));
            AeroPart aeroPart3 = parts["engines" + text];
            AeroPart aeroPart4 = parts["intake" + text];
            AeroPart parent = parts["wing1" + text];
            AeroPart parent2 = parts["wing2" + text];
            AeroPart aeroPart5 = Add("pylonInner" + text, ac, parent, aeroPart3, new Vector3(num * 11.7f, -1.92f, 3.8f), aeroPart3.mass * 0.1f, 4200000f);
            AeroPart aeroPart6 = Add("pylonOuter" + text, ac, parent2, aeroPart4, new Vector3(num * 20.69f, -0.87f, -4.5f), aeroPart4.mass * 0.1f, 3800000f);
            parts.Add(aeroPart5.name, aeroPart5);
            parts.Add(aeroPart6.name, aeroPart6);
            Mount(aeroPart3, aeroPart5, 3200000f, 5100000f);
            Mount(aeroPart4, aeroPart6, 3000000f, 5100000f);
            AeroPart aeroPart7 = Add("stabilizer" + text, ac, aeroPart, aeroPart, new Vector3(num * 5f, 1.8f, -27.5f), 1f, 7200000f);
            parts.Add(aeroPart7.name, aeroPart7);
            Mount(parts["elevator" + text], aeroPart7, 6400000f, 8200000f);
            Mount(parts["rudder" + text], aeroPart2, 3800000f, 4500000f);
            Mount(parts["nozzles" + text], parts["fuselage_R"], 3000000f, 4500000f);
            Mount(parts["gearbay" + text], parts["FastBomber1"], 15000000f, 22000000f);
            Mount(parts["cheek_R" + text.Substring(1)], parts["fuselage_F"], 3500000f, 5000000f);
            Mount(parts["cheek_F" + text.Substring(1)], parts["fuselage_FF"], 3500000f, 5000000f);
            Mount(parts["flap" + text], parent, 6300000f, 7500000f);
        }
        foreach (AeroPart item in parts.Values.Where((AeroPart p) => p != parts["FastBomber1"]))
        {
            AeroPart parent3 = item.transform.parent.GetComponent<AeroPart>();
            PartJoint partJoint = item.Joints.FirstOrDefault((PartJoint x) => x.connectedPart == parent3 || x.connectedPart == null);
            if (!parent3 || partJoint == null)
            {
                throw new InvalidOperationException("Missing primary joint for " + item.name);
            }
            partJoint.connectedPart = parent3;
            partJoint.tensor = null;
            partJoint.anchor = null;
            item.Joints = new PartJoint[1] { partJoint };
        }
    }
}
