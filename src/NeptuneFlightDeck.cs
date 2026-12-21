using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace PoeingPack;

public sealed class NeptuneFlightDeck : MonoBehaviour
{
    public Aircraft aircraft;

    public Turbofan[] engines;

    public FuelTank[] tanks;

    public Transform[] columns;

    public Transform[] grips;

    public Transform[] throttles;

    public Transform[] pedals;

    public Vector3[] pedalCenters;

    public Transform speedBrake;

    public Transform aftThrottle;

    public Transform flapServo;

    public NeptuneSpoilers[] spoilerBanks;

    public Transform flaps;

    public Transform gearHandle;

    public NeptuneScreen[] screens;

    public bool interior;

    private float next;

    private static Transform Control(Aircraft ac, Model model, Transform parent, string name, float x, float y, float z)
    {
        Transform transform = Neptune.Pivot(ac.transform, parent, "P-5 control " + name, Neptune.Point(x, y, z));
        model.Install("$" + name, ac.transform, transform, name);
        return transform;
    }

    internal static Renderer[] Fit(Aircraft ac, Model model, Transform deck, Cockpit cockpit, Renderer donor)
    {
        NeptuneFlightDeck neptuneFlightDeck = deck.gameObject.AddComponent<NeptuneFlightDeck>();
        neptuneFlightDeck.aircraft = ac;
        model.Install("$rightCDU", ac.transform, deck, "fixed right CDU");
        neptuneFlightDeck.engines = (from f in ac.GetComponentsInChildren<Turbofan>(includeInactive: true)
                                     orderby f.name
                                     select f).ToArray();
        neptuneFlightDeck.tanks = ac.GetComponentsInChildren<FuelTank>(includeInactive: true);
        neptuneFlightDeck.columns = new Transform[2];
        neptuneFlightDeck.grips = new Transform[2];
        neptuneFlightDeck.throttles = new Transform[2];
        neptuneFlightDeck.pedals = new Transform[4];
        neptuneFlightDeck.pedalCenters = new Vector3[4];
        for (int num = 0; num < 2; num++)
        {
            string text = ((num == 0) ? "L" : "R");
            float num2 = ((num == 0) ? (-0.4629f) : 0.4981f);
            neptuneFlightDeck.columns[num] = Control(ac, model, deck, "column" + text, num2, 16.819f, 1.969f);
            neptuneFlightDeck.grips[num] = Control(ac, model, neptuneFlightDeck.columns[num], "wheelGrip" + text, num2, 16.965f, 2.7427f);
            // Center of the circular quadrant below the pedestal surface.
            neptuneFlightDeck.throttles[num] = Control(ac, model, deck, "throttle" + text, (num == 0) ? (-0.02f) : 0.052f, 16.818f, 2.371f);
            for (int num3 = 0; num3 < 2; num3++)
            {
                neptuneFlightDeck.pedals[num * 2 + num3] = Control(ac, model, deck, "pedal" + text + ((num3 == 0) ? "L" : "R"), num2 + ((num3 == 0) ? (-0.15f) : 0.15f), 17.105f, 2.13f);
                neptuneFlightDeck.pedalCenters[num * 2 + num3] = neptuneFlightDeck.pedals[num * 2 + num3].localPosition;
            }
        }
        neptuneFlightDeck.SetThrottle(0f);
        // The aft IDLE/CUTOFF handle is separate from the numbered levers.
        neptuneFlightDeck.aftThrottle = Control(ac, model, deck, "aftThrottle", 0.0175f, 16.7f, 2.357f);
        neptuneFlightDeck.speedBrake = Control(ac, model, deck, "brakeLever", -0.068f, 16.875f, 2.437f);
        neptuneFlightDeck.flaps = Control(ac, model, deck, "flapLever", 0.099f, 16.844f, 2.448f);
        neptuneFlightDeck.gearHandle = Control(ac, model, deck, "gearHandle", 0.174f, 17.146f, 2.772f);
        Material sharedMaterial = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Transparent"))
        {
            name = "P-5 avionics",
            mainTexture = Model.Texture("neptune-glyphs.png")
        };
        List<NeptuneScreen> list = new List<NeptuneScreen>();
        List<Renderer> list2 = new List<Renderer>();
        float[][] array = new float[8][]
        {
            new float[6] { -0.475f, 17.114f, 2.6945f, 0.171f, 0.167f, 0.287f },
            new float[6] { 0.512f, 17.114f, 2.6945f, 0.171f, 0.167f, 0.287f },
            new float[6] { 0.304f, 17.114f, 2.6945f, 0.171f, 0.167f, 0.287f },
            new float[6] { 0.037f, 17.114f, 2.6945f, 0.171f, 0.167f, 0.287f },
            new float[6] { 0.018f, 17.003f, 2.486f, 0.171f, 0.135f, 0.8f },
            new float[6] { -0.116f, 17.135f, 2.8205f, 0.073f, 0.072f, 0.287f },
            new float[6] { -0.116f, 17.11f, 2.738f, 0.073f, 0.072f, 0.287f },
            new float[6] { -0.116f, 17.088f, 2.657f, 0.073f, 0.072f, 0.287f }
        };
        for (int num4 = 0; num4 < array.Length; num4++)
        {
            float[] array2 = array[num4];
            Transform obj = Neptune.Pivot(ac.transform, deck, "P-5 live display " + num4, Neptune.Point(array2[0], array2[1] - 0.0015f, array2[2]));
            NeptuneScreen neptuneScreen = obj.gameObject.AddComponent<NeptuneScreen>();
            // Standby stack, top to bottom: airspeed, airframe condition, altitude.
            neptuneScreen.mode = num4 switch { 5 => 6, 6 => NeptuneScreen.Airframe, _ => num4 };
            neptuneScreen.width = array2[3];
            neptuneScreen.height = array2[4];
            neptuneScreen.slope = array2[5];
            obj.gameObject.AddComponent<MeshFilter>();
            MeshRenderer meshRenderer = obj.gameObject.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = sharedMaterial;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            if (neptuneScreen.mode == NeptuneScreen.Airframe)
                Displays.FitStandby(neptuneScreen, ac, eagle: false);
            list.Add(neptuneScreen);
            list2.Add(meshRenderer);
        }
        NeptuneScreen.FitMakoInstruments(ac, deck, sharedMaterial, list, list2);
        if ((bool)donor)
        {
            Transform transform = Neptune.Pivot(ac.transform, deck, "P-5 navigation MFD", Neptune.Point(-0.267f, 17.1125f, 2.6945f));
            transform.gameObject.layer = donor.gameObject.layer;
            Mesh mesh = new Mesh
            {
                name = "P-5 tactical display"
            };
            float num5 = 0.0855f;
            float num6 = 0.0835f;
            float num7 = num6 * 0.287f;
            mesh.vertices = new Vector3[4]
            {
                new Vector3(0f - num5, 0f - num6, 0f - num7),
                new Vector3(num5, 0f - num6, 0f - num7),
                new Vector3(num5, num6, num7),
                new Vector3(0f - num5, num6, num7)
            };
            mesh.uv = new Vector2[4]
            {
                Vector2.zero,
                Vector2.right,
                Vector2.one,
                Vector2.up
            };
            mesh.triangles = new int[6] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();
            transform.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer meshRenderer2 = transform.gameObject.AddComponent<MeshRenderer>();
            meshRenderer2.sharedMaterial = donor.sharedMaterial;
            Plugin.Set(cockpit, "tacScreenRender", meshRenderer2);
            MakoTacticalDisplay.Fit(ac, cockpit);
            list2.Add(meshRenderer2);
        }
        neptuneFlightDeck.screens = list.ToArray();
        foreach (var screen in list2)
            screen.enabled = false;
        return list2.ToArray();
    }

    private void LateUpdate()
    {
        if (interior && (bool)aircraft && (bool)aircraft.cockpit && (bool)aircraft.cockpit.rb)
        {
            RefreshControls();
            if (!(Time.unscaledTime < next))
            {
                next = Time.unscaledTime + 0.06f;
                RefreshScreens();
            }
        }
    }

    internal void SetThrottle(float demand)
    {
        // Both forward handles are part of their respective main levers.
        Quaternion tilt = Quaternion.AngleAxis(Mathf.Lerp(-59f, -5f, demand), Vector3.right);
        foreach (Transform lever in throttles)
            lever.localRotation = tilt;
    }

    public void RefreshControls()
    {
        ControlInputs inputs = aircraft.GetInputs();
        for (int i = 0; i < 2; i++)
        {
            columns[i].localRotation = Quaternion.AngleAxis(-16f + inputs.pitch * 11f, Vector3.right);
            grips[i].localRotation = Quaternion.AngleAxis((0f - inputs.roll) * 66f, new Vector3(0f, -0.254f, 0.967f));
        }
        SetThrottle(inputs.throttle);
        for (int j = 0; j < pedals.Length; j++)
        {
            float num = Mathf.Clamp(inputs.yaw, -1f, 1f) * ((j % 2 == 0) ? (-1f) : 1f);
            pedals[j].localPosition = pedalCenters[j] + pedals[j].parent.InverseTransformVector(aircraft.cockpit.transform.TransformVector(new Vector3(0f, 0.013f * num, 0.064f * num)));
            pedals[j].localRotation = Quaternion.AngleAxis(7f * Mathf.Clamp01(inputs.brake), Vector3.right);
        }
        float num2 = 0f;
        NeptuneSpoilers[] array = spoilerBanks;
        foreach (NeptuneSpoilers neptuneSpoilers in array)
        {
            if ((bool)neptuneSpoilers && !neptuneSpoilers.section.IsDetached())
            {
                num2 = Mathf.Max(num2, neptuneSpoilers.fraction);
            }
        }
        speedBrake.localRotation = Quaternion.AngleAxis(-49f * num2, Vector3.right);
        bool flag = aircraft.gearState == LandingGear.GearState.LockedExtended || aircraft.gearState == LandingGear.GearState.Extending;
        float num3 = (flapServo ? Mathf.Clamp01((0f - Mathf.DeltaAngle(0f, flapServo.localEulerAngles.x)) / 18f) : 0f);
        flaps.localRotation = Quaternion.AngleAxis(-36f * num3, Vector3.right);
        gearHandle.localRotation = Quaternion.AngleAxis((float)(flag ? (-25) : 24), Vector3.right);
    }

    public void RefreshScreens()
    {
        Rigidbody rb = aircraft.cockpit.rb;
        Transform transform = aircraft.cockpit.transform;
        Vector3 velocity = rb.linearVelocity;
        LevelInfo i = NetworkSceneSingleton<LevelInfo>.i;
        Vector3 vector = (i ? (velocity - i.GetWind(aircraft.GlobalPosition())) : velocity);
        float num = 0f;
        FuelTank[] array = tanks;
        foreach (FuelTank fuelTank in array)
        {
            if ((bool)fuelTank)
            {
                num += fuelTank.fuelMass;
            }
        }
        NeptuneReadings state = new NeptuneReadings
        {
            knots = vector.magnitude * 1.943844f,
            ground = new Vector2(velocity.x, velocity.z).magnitude * 1.943844f,
            feet = (transform.position.y - Datum.LocalSeaY) * 3.28084f,
            climb = velocity.y * 196.8504f,
            pitch = 0f - Mathf.DeltaAngle(0f, transform.eulerAngles.x),
            roll = Mathf.DeltaAngle(0f, transform.eulerAngles.z),
            heading = transform.eulerAngles.y,
            track = Mathf.Repeat(Mathf.Atan2(velocity.x, velocity.z) * 57.29578f, 360f),
            fuel = num,
            left = (engines != null && engines.Length > 0 && engines[0] ? (engines[0].GetRPMRatio() * 100f) : 0f),
            right = (engines != null && engines.Length > 1 && engines[1] ? (engines[1].GetRPMRatio() * 100f) : 0f),
            throttle = Mathf.Clamp01(aircraft.GetInputs().throttle) * 100f,
            gear = aircraft.gearState
        };
        NeptuneScreen[] array2 = screens;
        for (int k = 0; k < array2.Length; k++)
        {
            array2[k].Draw(state);
        }
    }
}
