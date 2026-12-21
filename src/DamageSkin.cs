using System.Collections.Generic;
using UnityEngine;

namespace PoeingPack;

public sealed class DamageSkin : MonoBehaviour
{
    public MeshFilter[] filters = new MeshFilter[0];

    internal const int Grades = 7;

    public Mesh[] variants = new Mesh[0];

    public GameObject wreckDeck;

    private static readonly Dictionary<string, Texture2D> damagedPaint = new Dictionary<string, Texture2D>();

    private MaterialPropertyBlock surface;

    private int shown;

    internal bool separated;

    internal bool compound;

    private AeroPart owner;

    internal void UpdatePaint(Renderer renderer)
    {
        if (!renderer || !renderer.sharedMaterial)
        {
            return;
        }
        string text;
        switch (renderer.sharedMaterial.name)
        {
            default:
                return;
            case "YAL-1 paint.png":
                text = "wear-paint.jpg";
                break;
            case "YAL-1 eagle.jpg":
                text = "wear-eagle.jpg";
                break;
            case "YAL-1 neptune.jpg":
                text = "wear-neptune.jpg";
                break;
            case "neptune-naval.jpg":
                text = "wear-neptune-naval.jpg";
                break;
        }
        if (shown < 2)
        {
            if (surface != null)
            {
                renderer.SetPropertyBlock(null, 0);
            }
            return;
        }
        if (!damagedPaint.TryGetValue(text, out var value))
        {
            value = Model.Texture(text);
            damagedPaint.Add(text, value);
        }
        if (surface == null)
        {
            surface = new MaterialPropertyBlock();
        }
        renderer.GetPropertyBlock(surface, 0);
        surface.SetTexture("_BaseMap", value);
        surface.SetTexture("_MainTex", value);
        surface.SetFloat("_Smoothness", 0.22f - 0.024f * (float)shown);
        renderer.SetPropertyBlock(surface, 0);
    }

    private void OnCollisionEnter(Collision hit)
    {
        if (!owner || !owner.IsDetached() || !owner.rb || (bool)hit.rigidbody || hit.contactCount == 0)
        {
            return;
        }
        Vector3 normal = hit.GetContact(0).normal;
        float num = Mathf.Abs(Vector3.Dot(hit.relativeVelocity, normal));
        if (!(normal.y < 0.4f) && !(num < 3f))
        {
            Rigidbody rb = owner.rb;
            float num2 = Vector3.Dot(rb.linearVelocity, normal) - num * 0.025f;
            if (num2 > 0f)
            {
                rb.linearVelocity -= normal * num2;
            }
            rb.angularVelocity *= 0.7f;
        }
    }

    internal void State(int stage)
    {
        if (stage == shown)
        {
            return;
        }
        shown = stage;
        for (int i = 0; i < filters.Length; i++)
        {
            if ((bool)filters[i])
            {
                filters[i].sharedMesh = variants[i * 7 + stage];
                UpdatePaint(filters[i].GetComponent<Renderer>());
            }
        }
    }

    internal void ImpactStage(int stage)
    {
        State(Mathf.Max(shown, stage));
    }

    private void Fragments(UnitPart part)
    {
        State(Mathf.Max(2, shown));
        if ((bool)wreckDeck)
        {
            GetComponent<ExteriorFlightDeck>().SetDamaged(damaged: true);
        }
    }

    private void Awake()
    {
        AeroPart aeroPart = (owner = GetComponent<AeroPart>());
        aeroPart.onJointBroken += Fragments;
        aeroPart.OnDetach += Fragments;
    }

    private void OnDestroy()
    {
        AeroPart component = GetComponent<AeroPart>();
        if ((bool)component)
        {
            component.onJointBroken -= Fragments;
            component.OnDetach -= Fragments;
        }
    }

    internal static void Damage(AeroPart __instance)
    {
        if (__instance.TryGetComponent<DamageSkin>(out var component))
        {
            float num = Mathf.Max(0f, 100f - __instance.hitPoints);
            float num2 = num / Mathf.Max(1f, 100f - __instance.GetStructuralThreshold());
            int b = ((!(num < 0.45f)) ? ((num2 < 0.16f) ? 1 : ((num2 < 0.34f) ? 2 : ((num2 < 0.52f) ? 3 : ((num2 < 0.72f) ? 4 : ((num2 < 0.91f) ? 5 : 6))))) : 0);
            component.State(Mathf.Max(component.shown, b));
        }
    }

    internal static void Repair(AeroPart __instance)
    {
        if (__instance.TryGetComponent<DamageSkin>(out var component))
        {
            component.separated = false;
            component.State(0);
            if ((bool)component.wreckDeck)
            {
                component.GetComponent<ExteriorFlightDeck>().SetDamaged(damaged: false);
            }
        }
    }
}
