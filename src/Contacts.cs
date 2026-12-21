using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace PoeingPack;

public sealed class Contacts : MonoBehaviour
{
    private sealed class Pair
    {
        public Collider a;

        public Collider b;

        public UnitPart left;

        public UnitPart right;
    }

    private readonly List<Pair> pairs = new List<Pair>();

    private readonly List<Pair> separating = new List<Pair>();

    private readonly Dictionary<UnitPart, UnitPart> parents = new Dictionary<UnitPart, UnitPart>();

    internal static void Install(Harmony h)
    {
        h.Patch(AccessTools.Method(typeof(Aircraft), "SetComplexPhysics"), null, new HarmonyMethod(typeof(Contacts), "Assemble"));

    }

    private static void Assemble(Aircraft __instance)
    {
        if ((bool)__instance.definition && (!(__instance.definition != Plugin.Plane) || __instance.definition == Neptune.Plane || __instance.definition == Eagle.Plane))
        {
            (__instance.GetComponent<Contacts>() ?? __instance.gameObject.AddComponent<Contacts>()).Bind(__instance);
        }
    }

    internal static void BeforeSplit(Aircraft ac)
    {
        Contacts contacts = ac.GetComponent<Contacts>() ?? ac.gameObject.AddComponent<Contacts>();
        if (contacts.parents.Count == 0)
        {
            contacts.Bind(ac);
        }
    }

    private static long Key(Collider a, Collider b)
    {
        int instanceID = a.GetInstanceID();
        int instanceID2 = b.GetInstanceID();
        return ((long)Math.Min(instanceID, instanceID2) << 32) | (uint)Math.Max(instanceID, instanceID2);
    }

    private void Bind(Aircraft ac)
    {
        List<KeyValuePair<UnitPart, Collider>> list = new List<KeyValuePair<UnitPart, Collider>>();
        HashSet<long> hashSet = new HashSet<long>(from x in pairs
                                                  where (bool)x.a && (bool)x.b
                                                  select Key(x.a, x.b));
        foreach (UnitPart item in ac.partLookup)
        {
            if ((bool)item && (bool)item.rb)
            {
                object obj = Plugin.Get<object>(item, "attachInfo");
                if (!parents.ContainsKey(item))
                {
                    item.OnDetach += Detach;
                }
                parents[item] = ((!Plugin.Get<bool>(obj, "Valid") || Plugin.Get<bool>(obj, "Broken")) ? null : Plugin.Get<UnitPart>(obj, "ParentPart"));
            }
        }
        foreach (UnitPart key in parents.Keys)
        {
            if (!key)
            {
                continue;
            }
            UnitPart unitPart = RootOf(key);
            Collider[] componentsInChildren = key.GetComponentsInChildren<Collider>(includeInactive: true);
            foreach (Collider collider in componentsInChildren)
            {
                if (collider.isTrigger || collider.GetComponentInParent<UnitPart>() != key || !collider.enabled || !collider.gameObject.activeInHierarchy)
                {
                    continue;
                }
                foreach (KeyValuePair<UnitPart, Collider> item2 in list)
                {
                    if (!(item2.Key == key) && !(RootOf(item2.Key) != unitPart) && !Physics.GetIgnoreCollision(collider, item2.Value))
                    {
                        Physics.IgnoreCollision(collider, item2.Value, ignore: true);
                        if (hashSet.Add(Key(collider, item2.Value)))
                        {
                            pairs.Add(new Pair
                            {
                                a = collider,
                                b = item2.Value,
                                left = key,
                                right = item2.Key
                            });
                        }
                    }
                }
                list.Add(new KeyValuePair<UnitPart, Collider>(key, collider));
            }
        }
    }

    private UnitPart RootOf(UnitPart part)
    {
        UnitPart value;
        while (parents.TryGetValue(part, out value) && (bool)value)
        {
            part = value;
        }
        return part;
    }

    private void Detach(UnitPart part)
    {
        parents[part] = null;
        for (int num = pairs.Count - 1; num >= 0; num--)
        {
            Pair pair = pairs[num];
            if (!(RootOf(pair.left) == RootOf(pair.right)))
            {
                if (Overlaps(pair))
                {
                    separating.Add(pair);
                }
                else
                {
                    Restore(pair);
                }
                pairs.RemoveAt(num);
            }
        }
    }

    private static bool Overlaps(Pair p)
    {
        if (!p.a || !p.b || !p.a.enabled || !p.b.enabled || !p.a.bounds.Intersects(p.b.bounds))
        {
            return false;
        }
        Vector3 direction;
        float distance;
        return Physics.ComputePenetration(p.a, p.a.transform.position, p.a.transform.rotation, p.b, p.b.transform.position, p.b.transform.rotation, out direction, out distance);
    }

    private void FixedUpdate()
    {
        for (int num = separating.Count - 1; num >= 0; num--)
        {
            Pair p = separating[num];
            if (!Overlaps(p))
            {
                Restore(p);
                separating.RemoveAt(num);
            }
        }
    }

    private static void Restore(Pair p)
    {
        if ((bool)p.a && (bool)p.b && p.a.enabled && p.b.enabled)
        {
            Physics.IgnoreCollision(p.a, p.b, ignore: false);
        }
    }

    private void Clear()
    {
        foreach (UnitPart key in parents.Keys)
        {
            if ((bool)key)
            {
                key.OnDetach -= Detach;
            }
        }
        foreach (Pair pair in pairs)
        {
            Restore(pair);
        }
        foreach (Pair item in separating)
        {
            Restore(item);
        }
        separating.Clear();
        pairs.Clear();
        parents.Clear();
    }

    private void OnDestroy()
    {
        Clear();
    }
}
