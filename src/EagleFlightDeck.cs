using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace PoeingPack;

public sealed class EagleFlightDeck : MonoBehaviour
{
    public Aircraft aircraft;

    public Transform[] columns;

    public Transform[] grips;

    public Transform[] throttles;

    public Turbofan[] engines;

    public FuelTank[] tanks;

    public NeptuneScreen[] displays;

    private float next;

    private static readonly Vector3[] columnPins = new Vector3[2]
    {
        new Vector3(-0.466f, -0.083f, 18.513f),
        new Vector3(0.466f, -0.083f, 18.513f)
    };

    private static readonly Vector3[] gripPins = new Vector3[2]
    {
        new Vector3(-0.466f, 0.585f, 18.443f),
        new Vector3(0.466f, 0.585f, 18.443f)
    };

    // The exported arms sit near mid-travel. Anchor each one where its
    // stem crosses the recessed slot, so the scale reads the input directly.
    private static readonly float[] throttleLanes = { -.038f, .008f, .054f, .100f };

    private static readonly Vector3[] displayCenters = new Vector3[6]
    {
        new Vector3(-0.53584f, 0.561375f, 18.8813f),
        new Vector3(-0.30808f, 0.561375f, 18.8813f),
        new Vector3(0.02576f, 0.561375f, 18.8813f),
        new Vector3(0.3596f, 0.561375f, 18.8813f),
        new Vector3(0.58736f, 0.561375f, 18.8813f),
        new Vector3(-0.13544f, 0.64323f, 18.8966f)
    };

    private static readonly Vector3[] displaySizes = new Vector3[6]
    {
        new Vector3(0.19344f, 0.23861f, 0.2036796f),
        new Vector3(0.19344f, 0.23861f, 0.2036796f),
        new Vector3(0.19344f, 0.23861f, 0.2036796f),
        new Vector3(0.19344f, 0.23861f, 0.2036796f),
        new Vector3(0.19344f, 0.23861f, 0.2036796f),
        new Vector3(0.07488f, 0.07704f, 0.2128764f)
    };

    internal static void Fit(Aircraft ac, Transform parent, Cockpit cockpit, Renderer donor)
    {
        Transform root = ac.transform;
        Model model = new Model("eagle-deck.bin", "eagle-deck.jpg");
        EagleFlightDeck eagleFlightDeck = Neptune.Pivot(root, parent, "E-9 glass flight deck", Vector3.zero).gameObject.AddComponent<EagleFlightDeck>();
        eagleFlightDeck.aircraft = ac;
        eagleFlightDeck.engines = (from t in ac.GetComponentsInChildren<Turbofan>(includeInactive: true)
                                   orderby t.name
                                   select t).ToArray();
        eagleFlightDeck.tanks = ac.GetComponentsInChildren<FuelTank>(includeInactive: true);
        model.Install("panel", root, eagleFlightDeck.transform, "E-9 instrument panel and pedestal");
        model.Install("seatR", root, eagleFlightDeck.transform, "E-9 first officer seat");
        eagleFlightDeck.columns = new Transform[2];
        eagleFlightDeck.grips = new Transform[2];
        eagleFlightDeck.throttles = new Transform[throttleLanes.Length];
        for (int num = 0; num < 2; num++)
        {
            string text = ((num == 0) ? "L" : "R");
            eagleFlightDeck.columns[num] = Control("column" + text, eagleFlightDeck.transform, columnPins[num]);
            eagleFlightDeck.grips[num] = Control("yoke" + text, eagleFlightDeck.columns[num], gripPins[num]);
        }
        for (int num2 = 0; num2 < throttleLanes.Length; num2++)
        {
            Vector3 stem = new Vector3(throttleLanes[num2], .395f, 18.4425f);
            eagleFlightDeck.throttles[num2] = Control("throttle" + num2, eagleFlightDeck.transform, stem);
        }
        eagleFlightDeck.SetThrottle(0f);
        Material sharedMaterial = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Transparent"))
        {
            mainTexture = Model.Texture("neptune-glyphs.png")
        };
        List<Renderer> list = new List<Renderer>();
        List<NeptuneScreen> list2 = new List<NeptuneScreen>();
        for (int num3 = 0; num3 < 6; num3++)
        {
            Transform transform = Neptune.Pivot(root, eagleFlightDeck.transform, "E-9 display " + num3, displayCenters[num3]);
            MeshFilter meshFilter = transform.gameObject.AddComponent<MeshFilter>();
            MeshRenderer meshRenderer = transform.gameObject.AddComponent<MeshRenderer>();
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            list.Add(meshRenderer);
            Vector3 vector = displaySizes[num3];
            transform.gameObject.layer = donor.gameObject.layer;
            if (num3 == 1)
            {
                Mesh mesh = new Mesh
                {
                    name = "E-9 navigation display"
                };
                float num4 = vector.x * 0.5f;
                float num5 = vector.y * 0.5f;
                float num6 = num5 * vector.z;
                mesh.vertices = new Vector3[4]
                {
                    new Vector3(0f - num4, 0f - num5, 0f - num6),
                    new Vector3(num4, 0f - num5, 0f - num6),
                    new Vector3(num4, num5, num6),
                    new Vector3(0f - num4, num5, num6)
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
                meshFilter.sharedMesh = mesh;
                GameObject gameObject = Object.Instantiate(Plugin.Get<GameObject>(cockpit, "tacScreenUIPrefab"), ac.transform.parent, worldPositionStays: false);
                gameObject.name = "Blackout navigation layout";
                BlackoutScope.Fit(gameObject);
                Plugin.Set(cockpit, "tacScreenUIPrefab", gameObject);
                Material material = new Material(donor.sharedMaterial)
                {
                    name = "Blackout matte navigation display"
                };
                material.SetColor("_BaseColor", Color.black);
                material.SetColor("_Color", Color.black);
                material.SetFloat("_Metallic", 0f);
                material.SetFloat("_Smoothness", 0f);
                material.SetFloat("_SpecularHighlights", 0f);
                material.SetFloat("_EnvironmentReflections", 0f);
                material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                material.EnableKeyword("_EMISSION");
                Plugin.Set(gameObject.GetComponent<TacScreen>(), "screenMaterial", material);
                meshRenderer.lightProbeUsage = LightProbeUsage.Off;
                meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                meshRenderer.sharedMaterial = material;
                Plugin.Set(cockpit, "tacScreenRender", meshRenderer);
            }
            else
            {
                meshRenderer.sharedMaterial = sharedMaterial;
                NeptuneScreen neptuneScreen = transform.gameObject.AddComponent<NeptuneScreen>();
                neptuneScreen.mode = num3 switch
                {
                    5 => NeptuneScreen.Airframe,
                    3 => 11,
                    2 => 12,
                    _ => 10,
                };
                neptuneScreen.width = vector.x;
                neptuneScreen.height = vector.y;
                neptuneScreen.slope = vector.z;
                if (neptuneScreen.mode == NeptuneScreen.Airframe)
                    Displays.FitStandby(neptuneScreen, ac, eagle: true);
                list2.Add(neptuneScreen);
            }
        }
        eagleFlightDeck.displays = list2.ToArray();
        foreach (var screen in list)
            screen.enabled = false;
        Plugin.Set(ac, "cockpitRenderers", list.ToArray());
        Transform Control(string name, Transform carrier, Vector3 station)
        {
            Transform transform2 = Neptune.Pivot(root, carrier, name + " hinge", station);
            model.Install(name, root, transform2, "E-9 " + name);
            return transform2;
        }
    }

    internal void SetThrottle(float demand)
    {
        // The ticks are evenly spaced along Z. Follow the curved, 7 mm
        // recessed guides in eagle-deck.bin with the pre-tilted handles.
        float z = Mathf.Lerp(18.3027f, 18.5445f, demand);
        float offset = z - 18.455f;
        const float curvature = 2.035f;
        float y = .39047f - curvature * offset * offset;
        float angle = 29.5f + Mathf.Atan(2f * curvature * offset) * Mathf.Rad2Deg;
        Quaternion tilt = Quaternion.AngleAxis(angle, Vector3.right);
        for (int i = 0; i < throttles.Length; i++)
            throttles[i].SetLocalPositionAndRotation(new Vector3(throttleLanes[i], y, z), tilt);
    }

    private void LateUpdate()
    {
        if (!aircraft || !aircraft.gameObject.activeInHierarchy)
        {
            return;
        }
        ControlInputs inputs = aircraft.GetInputs();
        for (int i = 0; i < columns.Length; i++)
        {
            columns[i].localRotation = Quaternion.AngleAxis(inputs.pitch * 10f, Vector3.right);
            grips[i].localRotation = Quaternion.AngleAxis((0f - inputs.roll) * 65f, Vector3.forward);
        }
        SetThrottle(inputs.throttle);
        if (!displays[0].GetComponent<Renderer>().enabled || !aircraft.cockpit.rb || Time.unscaledTime < next)
        {
            return;
        }
        next = Time.unscaledTime + 0.08f;
        Rigidbody rb = aircraft.cockpit.rb;
        Transform transform = aircraft.cockpit.transform;
        Vector3 velocity = rb.linearVelocity;
        Vector3 vector = velocity - aircraft.GetWindVelocity();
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
            gear = aircraft.gearState,
            fourRPM = new Vector4(Rpm(0), Rpm(1), Rpm(2), Rpm(3))
        };
        FuelTank[] array2 = tanks;
        foreach (FuelTank fuelTank in array2)
        {
            if ((bool)fuelTank)
            {
                state.fuel += fuelTank.fuelMass;
            }
        }
        NeptuneScreen[] array3 = displays;
        for (int j = 0; j < array3.Length; j++)
        {
            array3[j].Draw(state);
        }
    }

    private float Rpm(int i)
    {
        if (engines == null || i >= engines.Length || !engines[i])
        {
            return 0f;
        }
        return 100f * engines[i].GetRPMRatio();
    }
}
