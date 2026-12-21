using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace PoeingPack;

public sealed class BeamBalance : MonoBehaviour
{
    private struct Exposure
    {
        public float seconds;

        public float lastHit;
    }

    private const float groundLimitKg = 5500f;

    private const float tick = 0.2f;

    private readonly Dictionary<Unit, Exposure> exposures = new Dictionary<Unit, Exposure>();

    private readonly List<Unit> expired = new List<Unit>();

    private float nextCleanup;

    private bool recharging;

    internal bool NeedsRecharge(PowerSupply supply)
    {
        float num = supply.GetChargeKJ() - 125f;
        if (recharging && supply.GetCharge() >= 0.999f)
        {
            recharging = false;
        }
        if (!recharging && num < 3000f * Time.fixedDeltaTime - 0.01f)
        {
            recharging = true;
        }
        return recharging;
    }

    private delegate void HitCallback(IDamageable target, float pierce, float blast, float affected, float fire, float impact, PersistentID owner);

    private static HitCallback forwardHit = GameHit;

    private static void GameHit(IDamageable target, float pierce, float blast, float affected, float fire, float impact, PersistentID owner)
    {
        target.TakeDamage(pierce, blast, affected, fire, impact, owner);
    }

    internal static void Install(Harmony h, HarmonyMethod prefix)
    {
        var update = typeof(Laser).GetMethod("FixedUpdate", BindingFlags.DeclaredOnly |
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
        if (update?.ReturnType != typeof(void))
        {
            Plugin.Log.LogWarning("Laser.FixedUpdate() is unavailable. Skipping the YAL-1 integration.");
            return;
        }

        // CWNP replaces the game's call site. Run after it in either plugin load order.
        var route = new HarmonyMethod(typeof(BeamBalance), nameof(RouteHit))
        {
            after = new[] { "no.cwnp.naval" },
            priority = Priority.Last
        };
        h.Patch(update, prefix, null, route);
    }

    private static IEnumerable<CodeInstruction> RouteHit(IEnumerable<CodeInstruction> input, MethodBase original)
    {
        var code = new List<CodeInstruction>(input);
        var hit = AccessTools.Method(typeof(IDamageable), nameof(IDamageable.TakeDamage));
        var command = AccessTools.Field(typeof(Laser), "fireCommanded");
        HitCallback callback = null;
        int commands = 0, calls = 0, site = -1;

        // Validate the entire input before changing instructions or moving branch labels.
        for (int i = 0; i < code.Count; i++)
        {
            var ins = code[i];
            if (ins.opcode == OpCodes.Ldfld && Equals(ins.operand, command))
                commands++;
            if (ins.Calls(hit))
                callback = GameHit;
            else if (ins.opcode == OpCodes.Call && ins.operand is MethodInfo method &&
                     method.DeclaringType?.FullName == "ColdWarNaval.BazaltLaser" && method.Name == "Apply")
                callback = (HitCallback)Delegate.CreateDelegate(typeof(HitCallback), method, false);
            else
                continue;
            calls++;
            site = i;
        }
        if (commands != 1 || calls != 1 || callback == null)
        {
            var patches = Harmony.GetPatchInfo(original);
            var owners = patches?.Transpilers.Select(p => p.owner)
                .Where(id => id != Plugin.Id && !string.IsNullOrEmpty(id)).Distinct().ToArray();
            string others = owners?.Length > 0 ? string.Join(", ", owners) : "none reported";
            Plugin.Log.LogWarning("Laser.FixedUpdate found. Skipping the YAL-1 transpiler because the method layout differs " +
                $"(command reads={commands}, callbacks={calls}). Other transpiler IDs: {others}.");
            return code;
        }

        // Bind once per patch, outside the update loop. Keep the existing callback for all emitters.
        forwardHit = callback;
        if (callback.Method.DeclaringType != typeof(BeamBalance))
            Plugin.Log.LogInfo("Cold War Naval Pack compatibility active.");
        var result = new List<CodeInstruction>(code.Count + 3);
        for (int i = 0; i < code.Count; i++)
        {
            var ins = code[i];
            if (i == site)
            {
                var loadEmitter = new CodeInstruction(OpCodes.Ldarg_0);
                loadEmitter.labels.AddRange(ins.labels);
                result.Add(loadEmitter);
                var call = new CodeInstruction(ins);
                call.labels.Clear();
                call.opcode = OpCodes.Call;
                call.operand = AccessTools.Method(typeof(BeamBalance), nameof(ApplyHit));
                result.Add(call);
                continue;
            }
            result.Add(ins);
            if (ins.opcode == OpCodes.Ldfld && Equals(ins.operand, command))
            {
                result.Add(new CodeInstruction(OpCodes.Ldarg_0));
                result.Add(new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(NoseGimbal), nameof(NoseGimbal.CanShowBeam))));
            }
        }
        return result;
    }

    internal static void ApplyHit(IDamageable target, float pierce, float blast, float affected, float fire, float impact, PersistentID owner, Laser emitter)
    {
        if (!emitter.TryGetComponent<BeamBalance>(out var component))
        {
            forwardHit(target, pierce, blast, affected, fire, impact, owner);
            return;
        }
        Unit unit = target.GetUnit();
        if (unit is Missile || (unit is Aircraft aircraft && !aircraft.IsLanded() && (!(aircraft.radarAlt < 0.4f) || aircraft.gearState != LandingGear.GearState.LockedExtended)))
        {
            forwardHit(target, pierce, blast, affected, fire, impact, owner);
        }
        else
        {
            if ((!(unit is GroundVehicle) && !(unit is Aircraft)) || !unit.definition || unit.definition.mass <= 0f || unit.definition.mass > 5500f || (fire <= 0f && blast <= 0f) || !component.Warmed(unit, Time.timeSinceLevelLoad))
            {
                return;
            }
            ArmorProperties armorProperties = target.GetArmorProperties();
            if (armorProperties != null)
            {
                float num = Mathf.Max(0f, fire - armorProperties.fireArmor) / Mathf.Max(0.01f, armorProperties.fireTolerance);
                float num2 = blast * Mathf.Clamp01(affected) / Mathf.Max(0.01f, armorProperties.blastTolerance);
                float num3 = Mathf.Min((num + num2) * 0.035f, 0.8f);
                if (num3 > 0f)
                {
                    forwardHit(target, 0f, 0f, 1f, armorProperties.fireArmor + num3 * Mathf.Max(0.01f, armorProperties.fireTolerance), 0f, owner);
                }
            }
        }
    }

    private bool Warmed(Unit unit, float now)
    {
        if (now >= nextCleanup)
        {
            expired.Clear();
            foreach (KeyValuePair<Unit, Exposure> exposure in exposures)
            {
                if (!exposure.Key || now - exposure.Value.lastHit > 120f)
                {
                    expired.Add(exposure.Key);
                }
            }
            foreach (Unit item in expired)
            {
                exposures.Remove(item);
            }
            nextCleanup = now + 15f;
        }
        exposures.TryGetValue(unit, out var value);
        if (now - value.lastHit > 120f)
        {
            value.seconds = 0f;
        }
        value.seconds += 0.2f;
        value.lastHit = now;
        exposures[unit] = value;
        return value.seconds >= 11.999f;
    }
}
