using UnityEngine;

namespace PoeingPack;

public sealed class NeptuneSpoilers : MonoBehaviour
{
    public Aircraft aircraft;

    public AeroPart section;

    public Transform[] leaves;

    public Transform[] basePins;

    public Transform[] movingPins;

    public Transform[] barrels;

    public Transform[] pistons;

    public Vector3[] axes;

    public float[] angles;

    public float[] barrelLengths;

    public float area;

    public float fraction;

    private float removedArea;

    internal static void Fit(Aircraft aircraft, AeroPart section, Model paint, Model fittings, bool outer, string side)
    {
        NeptuneSpoilers neptuneSpoilers = section.gameObject.AddComponent<NeptuneSpoilers>();
        neptuneSpoilers.aircraft = aircraft;
        neptuneSpoilers.section = section;
        Transform transform = aircraft.transform;
        int num = (outer ? 2 : 4);
        neptuneSpoilers.leaves = new Transform[num];
        neptuneSpoilers.basePins = new Transform[num];
        neptuneSpoilers.movingPins = new Transform[num];
        neptuneSpoilers.barrels = new Transform[num];
        neptuneSpoilers.pistons = new Transform[num];
        neptuneSpoilers.axes = new Vector3[num];
        neptuneSpoilers.angles = new float[num];
        neptuneSpoilers.barrelLengths = new float[num];
        fittings.Install("wing recess " + section.name, transform, section.transform, "spoiler wells " + side);
        for (int i = 0; i < num; i++)
        {
            int num2 = i + ((!outer) ? 1 : 5);
            string text = side + num2;
            Vector3[] array = fittings.Markers("spoiler rig " + text);
            Transform transform2 = Neptune.Pivot(transform, section.transform, "P-5 spoiler hinge " + text, array[0]);
            neptuneSpoilers.leaves[i] = transform2;
            Vector3 normalized = (array[1] - array[0]).normalized;
            neptuneSpoilers.axes[i] = ((normalized.x < 0f) ? (-normalized) : normalized);
            neptuneSpoilers.angles[i] = 56f - (float)(num2 - 1) * 1.5f;
            string key = "$lift" + text;
            Renderer renderer = paint.Install(key, transform, transform2, "spoiler " + text);
            paint.BindDamage(section, key, transform, renderer);
            string key2 = "spoiler back " + text;
            fittings.BindDamage(section, key2, transform, fittings.Install(key2, transform, transform2, key2));
            fittings.Install("spoiler inner " + text, transform, transform2, "spoiler stiffeners " + text);
            Transform transform3 = Neptune.Pivot(transform, section.transform, "P-5 actuator foot " + text, array[2]);
            neptuneSpoilers.basePins[i] = transform3;
            neptuneSpoilers.movingPins[i] = Neptune.Pivot(transform, transform2, "P-5 spoiler pin " + text, array[3]);
            neptuneSpoilers.barrels[i] = Neptune.Pivot(transform, transform3, "P-5 actuator housing " + text, array[2]);
            neptuneSpoilers.pistons[i] = Neptune.Pivot(transform, transform3, "P-5 actuator rod " + text, array[2]);
            fittings.Install("barrel " + text, neptuneSpoilers.barrels[i], neptuneSpoilers.barrels[i], "actuator housing " + text);
            fittings.Install("piston " + text, neptuneSpoilers.pistons[i], neptuneSpoilers.pistons[i], "actuator rod " + text);
            neptuneSpoilers.barrelLengths[i] = Vector3.Distance(array[2], array[3]) * 0.72f;
            neptuneSpoilers.area += array[4].x;
        }
        neptuneSpoilers.Pose();
    }

    private void Pose()
    {
        for (int i = 0; i < leaves.Length; i++)
        {
            leaves[i].localRotation = Quaternion.AngleAxis(angles[i] * fraction, axes[i]);
            Vector3 forward = movingPins[i].position - basePins[i].position;
            Quaternion rotation = Quaternion.LookRotation(forward, section.transform.up);
            Transform obj = barrels[i];
            obj.rotation = rotation;
            float num = Mathf.Min(barrelLengths[i], forward.magnitude * 0.94f);
            obj.localScale = new Vector3(1f, 1f, num);
            Transform obj2 = pistons[i];
            obj2.SetPositionAndRotation(basePins[i].position + forward.normalized * (num - 0.012f), rotation);
            obj2.localScale = new Vector3(1f, 1f, forward.magnitude - num + 0.012f);
        }
    }

    private void FixedUpdate()
    {
        if ((bool)aircraft && (bool)section && !section.IsDetached())
        {
            ControlInputs inputs = aircraft.GetInputs();
            float target = Mathf.Clamp01(inputs.brake);
            if (inputs.throttle <= 0.001f && aircraft.speed > 18f)
            {
                target = 1f;
            }
            float num = Mathf.MoveTowards(fraction, target, Time.fixedDeltaTime * 1.18f);
            if (num != fraction)
            {
                fraction = num;
                Pose();
                float num2 = Mathf.Min(area * 0.62f, (section.WingArea + removedArea) * 0.42f) * fraction;
                section.ModifyWingArea(removedArea - num2);
                removedArea = num2;
            }
            if (!(fraction <= 0f) && !aircraft.remoteSim && (bool)section.rb)
            {
                Vector3 vector = section.rb.linearVelocity - aircraft.GetWindVelocity();
                section.rb.AddForce(-vector * (vector.magnitude * aircraft.airDensity * area * 0.42f * fraction));
            }
        }
    }

    private void OnDisable()
    {
        if ((bool)section && removedArea > 0f)
        {
            section.ModifyWingArea(removedArea);
            removedArea = 0f;
            fraction = 0f;
            Pose();
        }
    }
}
