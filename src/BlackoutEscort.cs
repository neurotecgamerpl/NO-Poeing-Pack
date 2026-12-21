using System.Collections.Generic;
using UnityEngine;

namespace PoeingPack;

public sealed class BlackoutEscort : MonoBehaviour
{
    private readonly List<Unit> incoming = new List<Unit>(10);

    private readonly List<Unit> attackers = new List<Unit>(10);

    private static bool Allied(Unit ally, Aircraft owner)
    {
        if ((bool)ally && !ally.disabled && (bool)ally.NetworkHQ)
        {
            return ally.NetworkHQ == owner.NetworkHQ;
        }
        return false;
    }

    private static int MissionPriority(Unit contact, Aircraft owner)
    {
        if (contact is Missile missile)
        {
            if (!UnitRegistry.TryGetUnit(missile.targetID, out var unit) || !Allied(unit, owner))
            {
                return 0;
            }
            return 2;
        }
        if (contact is Aircraft { pilots: var pilots } aircraft)
        {
            foreach (Pilot pilot in pilots)
            {
                if ((bool)pilot && !pilot.ejected && !pilot.dead && Allied(pilot.GetPrimaryTarget(), owner))
                {
                    return 1;
                }
            }
            if ((bool)aircraft.weaponManager)
            {
                foreach (Unit target in aircraft.weaponManager.GetTargetList())
                {
                    if (Allied(target, owner))
                    {
                        return 1;
                    }
                }
            }
        }
        return 0;
    }

    private void ReadMissionContacts(Aircraft aircraft, WeaponStation weaponStation)
    {
        incoming.Clear();
        attackers.Clear();
        int count = weaponStation.Weapons.Count;
        GlobalPosition b = aircraft.GlobalPosition();
        foreach (TrackingInfo value in aircraft.NetworkHQ.trackingDatabase.Values)
        {
            if (!value.TryGetUnit(out var unit) || !unit || unit.disabled || !unit.NetworkHQ || unit.NetworkHQ == aircraft.NetworkHQ)
            {
                continue;
            }
            int num = MissionPriority(unit, aircraft);
            if (num != 0 && aircraft.NetworkHQ.IsTargetBeingTracked(unit) && FastMath.InRange(value.GetPosition(), b, weaponStation.WeaponInfo.targetRequirements.maxRange) && unit.LineOfSight(aircraft.transform.position, 1000f))
            {
                List<Unit> list = ((num == 2) ? incoming : attackers);
                if (list.Count < count)
                {
                    list.Add(unit);
                }
            }
        }
    }

    internal static void ChoosePrimary(Unit searcher, List<WeaponStation> stationList, ref CombatAI.TargetSearchResults __result)
    {
        if (!(searcher is Aircraft aircraft) || (bool)aircraft.Player || !aircraft.LocalSim || !aircraft.NetworkHQ || !aircraft.TryGetComponent<BlackoutEscort>(out var component) || aircraft.GetPowerSupply().GetCharge() < 0.6f)
        {
            return;
        }
        WeaponStation weaponStation = stationList.Find((WeaponStation item) => item.Ammo > 0 && item.WeaponInfo.jammer);
        if (weaponStation != null)
        {
            component.ReadMissionContacts(aircraft, weaponStation);
            List<Unit> list = ((component.incoming.Count > 0) ? component.incoming : component.attackers);
            if (list.Count > 0)
            {
                __result = new CombatAI.TargetSearchResults(list[0], weaponStation, 1f, outOfAmmo: false, waitingForAlliedAttacks: false);
            }
        }
    }

    internal static void PreferThreats(Aircraft aircraft, WeaponStation weaponStation, List<Unit> outTargets, ref int __result)
    {
        if (!aircraft || (bool)aircraft.Player || !aircraft.LocalSim || !aircraft.NetworkHQ || !weaponStation.WeaponInfo.jammer || !aircraft.TryGetComponent<BlackoutEscort>(out var component))
        {
            return;
        }
        component.ReadMissionContacts(aircraft, weaponStation);
        List<Unit> missiles = component.incoming;
        List<Unit> fighters = component.attackers;
        int count = weaponStation.Weapons.Count;
        if (missiles.Count + fighters.Count != 0)
        {
            outTargets.RemoveAll((Unit unit) => missiles.Contains(unit) || fighters.Contains(unit));
            outTargets.InsertRange(0, fighters);
            outTargets.InsertRange(0, missiles);
            if (outTargets.Count > count)
            {
                outTargets.RemoveRange(count, outTargets.Count - count);
            }
            __result = outTargets.Count;
        }
    }
}
