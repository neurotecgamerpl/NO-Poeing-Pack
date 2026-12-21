using System;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace PoeingPack;

internal static class Hangars
{
    // This is the building key in Nuclear Option 0.35. Both medium hangars
    // also list Darkreach, so their aircraft lists cannot serve as a size test.
    private const string LargeKey = "hangar_large1";
    private const float FloorClearance = 0.4f;

    private static bool IsLarge(Hangar hangar) =>
        hangar.attachedUnit is Building building && building.definition &&
        building.definition.jsonKey == LargeKey;

    private static bool IsPack(AircraftDefinition plane) =>
        plane && (plane.jsonKey == Plugin.PlaneKey || plane.jsonKey == Neptune.Key || plane.jsonKey == Eagle.Key);

    internal static void Install(Harmony h)
    {
        h.Patch(AccessTools.Method(typeof(Hangar), "Awake"),
            postfix: new HarmonyMethod(typeof(Hangars), nameof(SetRoster)) { priority = Priority.Last });
        h.Patch(AccessTools.Method(typeof(Hangar), nameof(Hangar.CanSpawnAircraft)),
            postfix: new HarmonyMethod(typeof(Hangars), nameof(CheckHangar)) { priority = Priority.Last });
        h.Patch(AccessTools.Method(typeof(Hangar), nameof(Hangar.TrySpawnAircraft)),
            prefix: new HarmonyMethod(typeof(Hangars), nameof(PrepareSpawn)),
            finalizer: new HarmonyMethod(typeof(Hangars), nameof(FinishSpawn)));
        h.Patch(AccessTools.Method(typeof(Spawner), nameof(Spawner.SpawnAircraft)),
            prefix: new HarmonyMethod(typeof(Hangars), nameof(ApplyApronPosition)));
    }

    private static void SetRoster(Hangar __instance, ref AircraftDefinition[] ___availableAircraft)
    {
        var roster = ___availableAircraft ?? Array.Empty<AircraftDefinition>();
        bool large = IsLarge(__instance);
        if (!large && !roster.Any(IsPack))
            return;

        var updated = roster.Where(d => !IsPack(d)).ToList();
        if (large)
        {
            if (Plugin.Plane) updated.Add(Plugin.Plane);
            if (Neptune.Plane) updated.Add(Neptune.Plane);
            if (Eagle.Plane) updated.Add(Eagle.Plane);
        }
        ___availableAircraft = updated.ToArray();
    }

    private static void CheckHangar(Hangar __instance, AircraftDefinition definition, ref bool __result)
    {
        if (__result && IsPack(definition) && !IsLarge(__instance))
            __result = false;
    }

    // Half-length and fore/aft centre relative to each aircraft pivot, measured
    // from the assembled meshes at rest. The Mako pivot sits forward of centre.
    private static bool TryPlace(Hangar hangar, AircraftDefinition plane, out Vector3 shift)
    {
        shift = Vector3.zero;
        Transform marker = hangar.GetSpawnTransform();
        if (!marker)
            return false;

        (float halfLength, float centreZ) = plane.jsonKey switch
        {
            Neptune.Key => (19.55f, -2.55f),
            Eagle.Key => (22.0f, -1.1f),
            _ => (35.8f, -0.2f)
        };
        float height = plane.height;
        Vector3 half = new Vector3(plane.width * 0.5f + 0.5f, (height - FloorClearance) * 0.5f,
            Mathf.Max(halfLength, plane.length * 0.5f) + 0.5f);
        Vector3 forward = marker.forward;
        Vector3 origin = marker.position + forward * plane.spawnOffset.z;
        Vector3 centre = origin + forward * centreZ;
        Transform building = hangar.attachedUnit.transform;
        var scale = building.lossyScale;

        // The large prefab has an 80 x 20 m opening. Check the actual shell,
        // closed doors and other occupants at the native spawn pose.
        bool Clear(Vector3 floor) => !Physics.CheckBox(
            floor + marker.up * (FloorClearance + half.y), half, marker.rotation,
            Physics.AllLayers, QueryTriggerInteraction.Ignore);

        if (half.x <= 40f * Mathf.Abs(scale.x) && height <= 20f * Mathf.Abs(scale.y) &&
            Mathf.Abs(Vector3.Dot(centre - building.position, forward)) + half.z <=
                hangar.attachedUnit.definition.length * 0.5f * Mathf.Abs(scale.z) && Clear(centre))
            return true;

        // Align the back of the clearance box with the outside of the doors.
        // Shift along this hangar's axis only, never sideways into another bay.
        float front = hangar.attachedUnit.definition.length * 0.5f * Mathf.Abs(scale.z)
            + Vector3.Dot(building.position - centre, forward);
        for (int step = 0; step < 3; step++)
        {
            Vector3 candidate = centre + forward * (front + half.z + 4f + step * 5f);
            if (!Ground(candidate, out var floor) || !Clear(floor))
                continue;
            // Keep the main and nose gear on the same flat apron.
            Vector3 side = marker.right * (half.x * 0.21f);
            Vector3 rear = forward * (half.z * 0.2f);
            if (!Supported(floor - rear + side) || !Supported(floor - rear - side) ||
                !Supported(floor + forward * (half.z * 0.72f)))
                continue;
            shift = floor - centre;
            return true;
        }
        return false;
    }

    private static bool Ground(Vector3 sample, out Vector3 floor)
    {
        floor = sample;
        if (!Physics.Raycast(sample + Vector3.up * 3f, Vector3.down, out var hit, 6f,
                Physics.AllLayers, QueryTriggerInteraction.Ignore) ||
            hit.normal.y < 0.98f || hit.collider.GetComponentInParent<Unit>())
            return false;
        floor = hit.point;
        return true;
    }

    private static bool Supported(Vector3 sample) =>
        Ground(sample, out var floor) && Mathf.Abs(sample.y - floor.y) < 0.45f;

    // hangar_large1 spawns synchronously in 0.35. Scope the alternate position
    // to this request without moving the shared marker or changing the prefab.
    private sealed class Apron
    {
        public Hangar hangar;
        public GameObject prefab;
        public Vector3 shift;
        public Apron previous;
    }

    [ThreadStatic] private static Apron pending;

    private static bool PrepareSpawn(Hangar __instance, AircraftDefinition definition,
        bool ___waitForOpenBeforeSpawn, ref Airbase.TrySpawnResult __result, ref Apron __state)
    {
        if (!IsPack(definition))
            return true;

        // Fail before the game consumes a plane or reserves the hangar.
        // Airbase.TrySpawnAircraft can then continue to the next hangar.
        __result = default;
        if (!IsLarge(__instance) || !__instance.CanSpawnAircraft(definition) ||
            !TryPlace(__instance, definition, out var shift))
            return false;

        if (shift == Vector3.zero)
            return true;
        if (___waitForOpenBeforeSpawn)
            return false;
        __state = pending = new Apron
        {
            hangar = __instance, prefab = definition.unitPrefab, shift = shift, previous = pending
        };
        return true;
    }

    private static void ApplyApronPosition(GameObject prefab, ref GlobalPosition globalPosition, ref Hangar spawningHangar)
    {
        var plan = pending;
        if (plan == null || !spawningHangar || plan.hangar != spawningHangar || plan.prefab != prefab)
            return;
        globalPosition += plan.shift;
        // A remote client would otherwise snap back to the interior marker
        // in Aircraft.OnStartClient. Keep the server's replicated apron pose.
        spawningHangar = null;
        pending = plan.previous;
    }

    private static void FinishSpawn(Apron __state)
    {
        if (__state != null && pending == __state)
            pending = __state.previous;
    }
}
