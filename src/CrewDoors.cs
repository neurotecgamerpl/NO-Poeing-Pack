using HarmonyLib;
using UnityEngine;

namespace PoeingPack;

public sealed class CrewDoors : MonoBehaviour
{
    internal sealed class SeatPose
    {
        public Transform pilot;

        public Vector3 localPosition;

        public Quaternion localRotation;
    }

    public Transform[] exits;

    public Transform[] hatches;

    private bool opening;

    private float travel;

    public bool blackout;

    internal static void Fit(Aircraft ac, Model shape, AeroPart forward)
    {
        EscapeCapsule component = ac.cockpit.GetComponent<EscapeCapsule>();
        if ((bool)component)
        {
            Object.DestroyImmediate(component);
        }
        Plugin.EmptyArray(ac, "canopies");
        CrewDoors crewDoors = ac.gameObject.AddComponent<CrewDoors>();
        crewDoors.exits = new Transform[2];
        crewDoors.hatches = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            int num = i * 2 - 1;
            Pilot pilot = ac.pilots[i];
            Plugin.Set(pilot, "ejectionSeat", false);
            pilot.exitDirection = ((i != 0) ? Pilot.ExitDirection.Right : Pilot.ExitDirection.Left);
            Transform transform = new GameObject("Crew exit " + pilot.exitDirection).transform;
            transform.SetParent(forward.transform, worldPositionStays: false);
            transform.SetPositionAndRotation(ac.transform.TransformPoint(new Vector3((float)num * 4.12f, 0.15f, 24.5f)), ac.transform.rotation * Quaternion.LookRotation(Vector3.right * num));
            crewDoors.exits[i] = transform;
            Transform transform2 = new GameObject("Forward door track " + pilot.exitDirection).transform;
            transform2.SetParent(forward.transform, worldPositionStays: false);
            transform2.rotation = ac.transform.rotation;
            crewDoors.hatches[i] = transform2;
            string text = "$bailDoor" + ((i == 0) ? "L" : "R");
            string[] array = new string[2]
            {
                text,
                "$liner_" + text
            };
            foreach (string text2 in array)
            {
                Renderer renderer = shape.Install(text2, ac.transform, transform2, text2);
                shape.Exterior.Add(renderer);
                shape.BindDamage(forward, text2, ac.transform, renderer);
            }
        }
    }

    internal static void FitBlackout(Aircraft ac, Model shape, AeroPart forward, AeroPart aft)
    {
        EscapeCapsule component = ac.cockpit.GetComponent<EscapeCapsule>();
        if ((bool)component)
        {
            Object.DestroyImmediate(component);
        }
        Plugin.EmptyArray(ac, "canopies");
        CrewDoors crewDoors = ac.gameObject.AddComponent<CrewDoors>();
        crewDoors.blackout = true;
        crewDoors.exits = new Transform[ac.pilots.Length];
        crewDoors.hatches = new Transform[ac.pilots.Length];
        for (int i = 0; i < ac.pilots.Length; i++)
        {
            int num = ((i == 0) ? 1 : (-1));
            AeroPart aeroPart = ((i == 0) ? forward : aft);
            Pilot.ExitDirection exitDirection = ((i == 0) ? Pilot.ExitDirection.Right : Pilot.ExitDirection.Left);
            Plugin.Set(ac.pilots[i], "ejectionSeat", false);
            ac.pilots[i].exitDirection = exitDirection;
            Transform transform = Neptune.Pivot(ac.transform, aeroPart.transform, "E-9 crew exit " + exitDirection, new Vector3((float)num * ((i == 0) ? 2.16f : 2.27f), 0.5f, (i == 0) ? 16f : (-11.62f)));
            transform.rotation = ac.transform.rotation * Quaternion.LookRotation(Vector3.right * num);
            crewDoors.exits[i] = transform;
            Transform transform2 = Neptune.Pivot(ac.transform, aeroPart.transform, "E-9 exit door " + exitDirection, ac.transform.InverseTransformPoint(aeroPart.transform.position));
            crewDoors.hatches[i] = transform2;
            shape.Install((i == 0) ? "crewDoorR" : "crewDoorL", ac.transform, transform2, "crew door " + exitDirection);
        }
    }

    private void LateUpdate()
    {
        if (!opening || travel == 1f)
        {
            return;
        }
        travel = Mathf.MoveTowards(travel, 1f, 2.9f * Time.deltaTime);
        for (int i = 0; i < hatches.Length; i++)
        {
            if (!hatches[i])
                continue;
            if (blackout)
            {
                hatches[i].localPosition = new Vector3(((i == 0) ? (-1f) : 1f) * 0.18f * Mathf.Clamp01(travel * 4f), 0f, -0.89f * Mathf.InverseLerp(0.16f, 1f, travel));
            }
            else
            {
                hatches[i].localPosition = new Vector3((float)((i == 0) ? 1 : (-1)) * 0.26f * Mathf.Clamp01(travel * 4f), 0f, -1.45f * Mathf.InverseLerp(0.2f, 1f, travel));
            }
        }
    }

    internal static void Install(Harmony h)
    {
        h.Patch(AccessTools.PropertyGetter(typeof(Aircraft), "MeanOpening"), null, new HarmonyMethod(typeof(CrewDoors), nameof(Opening)));
        h.Patch(AccessTools.Method(typeof(Aircraft), "RpcJettisonCanopy"), new HarmonyMethod(typeof(CrewDoors), "Open"));
        h.Patch(AccessTools.Method(typeof(PilotDismounted), "SetCollidable"), null, new HarmonyMethod(typeof(CrewDoors), "LeaveDoor"));
        h.Patch(AccessTools.Method(typeof(Aircraft), "UserCode_RpcJettisonCanopy_1196305304"), null, new HarmonyMethod(typeof(CrewDoors), "Open"));
        h.Patch(AccessTools.Method(typeof(Aircraft), "SpawnEjectingPilot"), new HarmonyMethod(typeof(CrewDoors), "AtDoor"), null, null, new HarmonyMethod(typeof(CrewDoors), "ReturnToSeat"), null);
        h.Patch(AccessTools.Method(typeof(PilotDismounted), "FindDismountSpot"), new HarmonyMethod(typeof(CrewDoors), "Jump"));
        h.Patch(AccessTools.Method(typeof(EjectionSeat), "BailOut"), null, new HarmonyMethod(typeof(CrewDoors), "HideSeat"));
    }

    private static void Opening(Aircraft __instance, ref float __result)
    {
        if (__instance.TryGetComponent<CrewDoors>(out var doors) && doors.opening)
            __result = doors.travel;
    }
    private static void Open(Aircraft __instance)
    {
        if (__instance.TryGetComponent<CrewDoors>(out var component))
        {
            component.opening = true;
        }
    }

    private static void AtDoor(Aircraft __instance, PilotIndex pilotNumber, ref SeatPose __state)
    {
        if (__instance.TryGetComponent<CrewDoors>(out var component))
        {
            if (!pilotNumber.InRange(__instance.pilots.Length) || !pilotNumber.InRange(component.exits.Length) || !component.exits[pilotNumber.Index] || !__instance.pilots[pilotNumber.Index])
                return;
            Transform transform = __instance.pilots[pilotNumber.Index].transform;
            Transform transform2 = component.exits[pilotNumber.Index];
            __state = new SeatPose
            {
                pilot = transform,
                localPosition = transform.localPosition,
                localRotation = transform.localRotation
            };
            transform.SetPositionAndRotation(transform2.position, transform2.rotation);
        }
    }

    private static void ReturnToSeat(SeatPose __state)
    {
        if (__state != null && (bool)__state.pilot)
        {
            __state.pilot.SetLocalPositionAndRotation(__state.localPosition, __state.localRotation);
        }
    }

    private static bool Jump(PilotDismounted __instance, Aircraft aircraft, ref Vector3 __result)
    {
        if (!aircraft.TryGetComponent<CrewDoors>(out var component))
        {
            return true;
        }
        if (!__instance.pilotNumber.InRange(component.exits.Length))
            return true;
        Transform transform = component.exits[__instance.pilotNumber.Index];
        if (!transform || !transform.GetComponentInParent<AeroPart>() || !transform.GetComponentInParent<AeroPart>().rb)
            return true;
        __result = transform.position;
        if (!aircraft.IsLanded())
        {
            __instance.gameObject.AddComponent<AirborneDoorExit>().exit = transform;
        }
        AeroPart componentInParent = transform.GetComponentInParent<AeroPart>();
        __instance.rb.linearVelocity = componentInParent.rb.GetPointVelocity(transform.position) + transform.forward * 2.9f;
        return false;
    }

    private static void LeaveDoor(PilotDismounted __instance, bool enabled)
    {
        if (enabled && __instance.TryGetComponent<AirborneDoorExit>(out var component) && (bool)component.exit)
        {
            Transform exit = component.exit;
            component.exit = null;
            __instance.transform.SetPositionAndRotation(exit.position, exit.rotation);
            __instance.rb.Move(exit.position, exit.rotation);
            Object.Destroy(component);
        }
    }

    private static void HideSeat(EjectionSeat __instance, Rigidbody cockpit)
    {
        if (cockpit.TryGetComponent<AeroPart>(out var component) && (bool)component.parentUnit && component.parentUnit.TryGetComponent<CrewDoors>(out var _))
        {
            __instance.gameObject.SetActive(value: false);
        }
    }
}
