using UnityEngine;

namespace PoeingPack;

public sealed class NeptuneBayDoor : BayDoor
{
    public Transform carrier;

    public Transform leaf;

    public Transform fold;

    public int side;

    private static readonly Vector3 Axis = new Vector3(0f, -0.078f, 1f).normalized;

    private static readonly Vector3 FoldAxis = new Vector3(0f, -0.054f, 1f).normalized;

    internal static NeptuneBayDoor Fit(Aircraft ac, AeroPart owner, Model skin, Model fittings, int side)
    {
        Transform transform = ac.transform;
        string text = ((side < 0) ? "L" : "R");
        Vector3 station = new Vector3((float)side * 1.397f, -1.42f, -8.22f);
        NeptuneBayDoor neptuneBayDoor = Neptune.Pivot(transform, owner.transform, "P-5 bay drive " + text, station).gameObject.AddComponent<NeptuneBayDoor>();
        neptuneBayDoor.side = side;
        neptuneBayDoor.openSpeed = 1.22f;
        neptuneBayDoor.closeSpeed = 0.92f;
        neptuneBayDoor.carrier = Neptune.Pivot(transform, owner.transform, "P-5 bay hinge " + text, station);
        neptuneBayDoor.leaf = Neptune.Pivot(transform, neptuneBayDoor.carrier, "P-5 bay leaf " + text, new Vector3((float)side * 0.98f, -1.49f, -8.22f));
        neptuneBayDoor.fold = Neptune.Pivot(transform, neptuneBayDoor.leaf, "P-5 bay middle hinge " + text, new Vector3((float)side * 0.7f, -1.78f, -8.22f));
        fittings.Install("bay links " + text, transform, neptuneBayDoor.carrier, "bay links " + text);
        bool[] array = new bool[2] { false, true };
        foreach (bool num in array)
        {
            string text2 = (num ? " inner " : " outer ") + text;
            Transform parent = (num ? neptuneBayDoor.fold : neptuneBayDoor.leaf);
            skin.Install("$bay" + text2, transform, parent, "bay skin" + text2);
            fittings.Install("bay door back" + text2, transform, parent, "bay reinforcement" + text2);
        }
        return neptuneBayDoor;
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        UpdatePanels();
    }
    public override void SetOpenInstant(bool open)
    {
        base.SetOpenInstant(open);
        UpdatePanels();
    }
    private void UpdatePanels()
    {
        if (!carrier || !leaf || !fold)
            return;
        float num = Mathf.SmoothStep(0f, 1f, openAmount);
        carrier.localRotation = Quaternion.AngleAxis((float)side * 108f * num, Axis);
        leaf.localRotation = Quaternion.AngleAxis((float)(-side) * 22f * num, Axis);
        fold.localRotation = Quaternion.AngleAxis((float)(-side) * 154f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.21f, 1f, openAmount)), FoldAxis);
    }
}
