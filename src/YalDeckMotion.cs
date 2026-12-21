using System.Collections.Generic;
using UnityEngine;

namespace PoeingPack;

// Unity rebinds serialized cockpit references when it clones an aircraft.
public sealed class YalDeckMotion : MonoBehaviour
{
    public Aircraft aircraft;
    public Renderer readout;
    public Transform speedbrake, flaps, gear, flapServo;
    public Quaternion flapRest;
    float flapTravel = -1f;
    public TransportSpoilers[] spoilers;
    public Transform[] pedals;
    public Vector3[] rests;
    Mesh display;
    Vector2[] uv;
    int[] glyphs;
    float next;
    static readonly float[] footX = { -1.2303f, -.61435f, .624f, 1.24f };

    internal static void Fit(Aircraft ac, Model model, Transform deck, List<Renderer> parts)
    {
        var c = deck.gameObject.AddComponent<YalDeckMotion>();
        c.aircraft = ac;
        c.spoilers = ac.GetComponentsInChildren<TransportSpoilers>(true);
        foreach (var cs in ac.GetComponentsInChildren<ControlSurface>(true))
        {
            if (!Plugin.Get<bool>(cs, "flap"))
                continue;
            var target = Plugin.Get<GameObject>(cs, "visibleMesh");
            if (!target)
                continue;
            c.flapServo = target.transform;
            c.flapRest = c.flapServo.localRotation;
            break;
        }
        Transform Pivot(string label, Vector3 anchor)
        {
            var pivot = new GameObject(label + " hinge").transform;
            pivot.gameObject.layer = deck.gameObject.layer;
            pivot.SetParent(deck, false);
            pivot.localPosition = anchor;
            return pivot;
        }
        Transform Control(string name, Vector3 anchor)
        {
            var pivot = Pivot(name, anchor);
            parts.Add(model.CabinPart(name, deck, pivot));
            return pivot;
        }
        var gearHandle = parts.Find(r => r.name == "YAL-1 747 gear selector");
        if (gearHandle)
        {
            c.gear = Pivot("747 gear selector", new Vector3(.235f, -.575f, 1.04f));
            gearHandle.transform.SetParent(c.gear, true);
        }
        c.speedbrake = Control("747 speed brake", new Vector3(-.233f, -1.19f, .381f));
        c.flaps = Control("747 flap lever", new Vector3(.284f, -1.19f, .381f));
        c.pedals = new Transform[4];
        c.rests = new Vector3[4];
        for (int i = 0; i < 4; i++)
        {
            c.rests[i] = new Vector3(footX[i], -1.446f, 1.22f);
            c.pedals[i] = Control("747 pedal " + i, c.rests[i]);
        }
        c.readout = model.CabinPart("747 repeater", deck, deck);
        parts.Add(c.readout);
    }

    void LateUpdate()
    {
        if (!readout || !readout.enabled || !aircraft || !aircraft.cockpit || !aircraft.cockpit.rb)
            return;
        var inputs = aircraft.GetInputs();
        float yaw = Mathf.Clamp(inputs.yaw, -1f, 1f);
        var brake = Quaternion.AngleAxis(7f * Mathf.Clamp01(inputs.brake), Vector3.right);
        for (int i = 0; i < 4; i++)
        {
            float travel = (i % 2 == 0 ? -yaw : yaw);
            pedals[i].localPosition = rests[i] + new Vector3(0f, .011f, .057f) * travel;
            pedals[i].localRotation = brake;
        }
        float fraction = 0f;
        foreach (var bank in spoilers)
            if (bank && bank.part && !bank.part.IsDetached())
                fraction = Mathf.Max(fraction, bank.fraction);
        speedbrake.localRotation = Quaternion.AngleAxis(Mathf.Lerp(14f, -15f, fraction), Vector3.right);
        bool down = aircraft.gearState == LandingGear.GearState.Extending || aircraft.gearState == LandingGear.GearState.LockedExtended;
        // The 0.35 donor uses automatic flaps without a separate actuator.
        float command = down ? 1f : 0f;
        if (flapServo)
            flapTravel = Mathf.Clamp01(Quaternion.Angle(flapRest, flapServo.localRotation) / 18f);
        else
            flapTravel = flapTravel < 0f ? command : Mathf.MoveTowards(flapTravel, command, Time.deltaTime * 55f / 18f);
        flaps.localRotation = Quaternion.AngleAxis(Mathf.Lerp(14f, -15f, flapTravel), Vector3.right);
        if (gear)
            gear.localRotation = Quaternion.AngleAxis(down ? -16f : 33f, Vector3.right);
        if (Time.unscaledTime < next)
            return;
        next = Time.unscaledTime + .08f;
        if (!display)
        {
            display = readout.GetComponent<MeshFilter>().mesh;
            display.MarkDynamic();
            uv = display.uv;
            glyphs = new int[17];
            for (int j = 0; j < glyphs.Length; j++)
                glyphs[j] = -1;
        }
        Rigidbody rb = aircraft.cockpit.rb;
        var level = NetworkSceneSingleton<LevelInfo>.i;
        Vector3 wind = level ? level.GetWind(aircraft.GlobalPosition()) : Vector3.zero;
        int speed = Mathf.RoundToInt((rb.linearVelocity - wind).magnitude * 1.9438446f);
        int heading = Mathf.RoundToInt(aircraft.cockpit.transform.eulerAngles.y) % 360;
        int climb = Mathf.RoundToInt(rb.linearVelocity.y * 196.8504f);
        int altitude = Mathf.RoundToInt((rb.worldCenterOfMass.y - Datum.LocalSeaY) * 3.28084f);
        bool dirty = Write(0, 3, Mathf.Clamp(speed, 0, 999));
        dirty |= Write(3, 3, heading);
        dirty |= Set(6, climb < 0 ? 11 : 10);
        dirty |= Write(7, 5, Mathf.Clamp(Mathf.Abs(climb), 0, 99999));
        dirty |= Write(12, 5, Mathf.Clamp(altitude, 0, 99999));
        if (dirty)
            display.uv = uv;
    }

    bool Write(int start, int count, int value)
    {
        bool changed = false;
        while (count-- > 0)
        {
            changed |= Set(start + count, value % 10);
            value /= 10;
        }
        return changed;
    }

    bool Set(int slot, int value)
    {
        if (glyphs[slot] == value)
            return false;
        glyphs[slot] = value;
        int half = uv.Length / 2;
        for (int i = 0; i < 4; i++)
        {
            int idx = slot * 4 + i;
            // Each generated quad is BL, BR, TR, TL. Model.Build appends
            // back faces in the same vertex order.
            float u = (64 + 64 * value + (i == 1 || i == 2 ? 60 : 4)) / 6144f;
            uv[idx].x = u;
            uv[half + idx].x = u;
        }
        return true;
    }

    void OnDestroy()
    {
        if (display)
            Destroy(display);
    }
}
