using UnityEngine;

namespace PoeingPack;

public sealed class NeptuneImpact : MonoBehaviour
{
    public Aircraft aircraft;

    public AeroPart section;

    public AeroPart forwardJoint;

    public AeroPart aftJoint;

    public AeroPart leftRoot;

    public AeroPart rightRoot;

    public AeroPart fin;

    public AeroPart supportedWing;

    public NeptuneImpact tailGroup;

    public bool tailSurface;

    public bool wingSurface;

    public bool aftBarrel;

    public AeroPart outboard;

    private float lastRequest = -10f;

    private void OnCollisionEnter(Collision hit)
    {
        Impact(hit);
    }

    private void OnCollisionStay(Collision hit)
    {
        if (hit.relativeVelocity.sqrMagnitude > 144f)
        {
            Impact(hit);
        }
    }

    private void Impact(Collision hit)
    {
        if (!aircraft || !aircraft.LocalSim || !section.rb || hit.contactCount == 0 || ((bool)hit.rigidbody && hit.rigidbody.TryGetComponent<UnitPart>(out var component) && component.parentUnit == aircraft))
        {
            return;
        }
        for (int i = 0; i < hit.contactCount; i++)
        {
            ContactPoint contact = hit.GetContact(i);
            AeroPart componentInParent = contact.thisCollider.GetComponentInParent<AeroPart>();
            if ((bool)componentInParent && componentInParent.TryGetComponent<NeptuneImpact>(out var component2) && (bool)componentInParent.rb)
            {
                float normalSpeed = Mathf.Abs(Vector3.Dot(hit.relativeVelocity, contact.normal));
                float impulseSpeed = hit.impulse.magnitude / Mathf.Max(1f, componentInParent.rb.mass);
                component2.ApplyContact(contact.point, normalSpeed, impulseSpeed);
            }
        }
    }

    private void ApplyContact(Vector3 point, float normalSpeed, float impulseSpeed)
    {
        if (normalSpeed < 12f)
        {
            return;
        }
        float num = normalSpeed * impulseSpeed;
        if (tailSurface && impulseSpeed >= 2.5f && num >= 72f)
        {
            Open(section);
        }
        if ((bool)tailGroup && normalSpeed >= 16f && impulseSpeed >= 3f && num >= 105f)
        {
            float z = section.transform.InverseTransformPoint(point).z;
            if (this == tailGroup || (z < 0.5f && tailGroup.StillConnectedTo(section)))
            {
                tailGroup.LoadTail(point, normalSpeed, num);
            }
        }
        if (aftBarrel && impulseSpeed >= 4.5f && num >= 152f)
        {
            section.GetComponent<DamageSkin>().ImpactStage((num >= 340f) ? 5 : 3);
            BreakAt(point, normalSpeed, impulseSpeed);
            return;
        }
        bool num2;
        if (!wingSurface)
        {
            if (!(impulseSpeed >= 5f))
            {
                return;
            }
            num2 = num >= 180f;
        }
        else
        {
            if (!(impulseSpeed >= 4.5f))
            {
                return;
            }
            num2 = num >= 158f;
        }
        if (num2)
        {
            BreakAt(point, normalSpeed, impulseSpeed);
        }
    }

    private void BreakAt(Vector3 point, float speed, float impulseSpeed)
    {
        Vector3 vector = section.transform.InverseTransformPoint(point);
        if ((bool)outboard && speed >= 18f && speed * impulseSpeed >= 385f)
        {
            Open(outboard);
        }
        if ((bool)supportedWing && speed >= 17f && speed * impulseSpeed >= 780f && StillConnectedTo(supportedWing))
        {
            Open(supportedWing);
        }
        Open(((bool)aftJoint && vector.z < 0f) ? aftJoint : forwardJoint);
        bool flag = (bool)leftRoot && leftRoot.name.StartsWith("wing");
        if (speed >= (flag ? 16f : 17f) && speed * impulseSpeed >= (flag ? 280f : 300f))
        {
            if (vector.x < 0.85f)
            {
                Open(leftRoot);
            }
            if (vector.x > -0.85f)
            {
                Open(rightRoot);
            }
            Open(fin);
        }
    }

    private void LoadTail(Vector3 point, float speed, float work)
    {
        if (this != tailGroup)
        {
            return;
        }
        Vector3 vector = section.transform.InverseTransformPoint(point);
        Open(fin);
        int num;
        if (!(Mathf.Abs(vector.x) < 1.1f))
        {
            if (speed >= 22f)
            {
                num = ((work >= 230f) ? 1 : 0);
                if (num != 0)
                {
                    goto IL_008a;
                }
            }
            else
            {
                num = 0;
            }
            if (!(vector.x < 0f))
            {
                goto IL_006d;
            }
        }
        else
        {
            num = 1;
        }
        goto IL_008a;
    IL_006d:
        if (num != 0 || vector.x > 0f)
        {
            Open(rightRoot);
        }
        return;
    IL_008a:
        Open(leftRoot);
        goto IL_006d;
    }

    private bool StillConnectedTo(AeroPart root)
    {
        AeroPart aeroPart = section;
        while ((bool)aeroPart && aeroPart != root)
        {
            if (aeroPart.Joints.Length == 0 || !(aeroPart.Joints[0].connectedPart is AeroPart aeroPart2))
            {
                return false;
            }
            object obj = Plugin.Get<object>(aeroPart, "attachInfo");
            if (!Plugin.Get<bool>(obj, "Valid") || Plugin.Get<bool>(obj, "Broken"))
            {
                return false;
            }
            Vector3 vector = Plugin.Get<Vector3>(obj, "LocalPosition");
            if ((aeroPart2.transform.InverseTransformPoint(aeroPart.transform.position) - vector).sqrMagnitude > 0.45f)
            {
                return false;
            }
            aeroPart = aeroPart2;
        }
        return aeroPart == root;
    }

    private void Open(AeroPart part)
    {
        if (!part || !part.rb || part.Joints.Length == 0)
        {
            return;
        }
        PartJoint partJoint = part.Joints[0];
        if (!(partJoint.connectedPart is AeroPart aeroPart) || !aeroPart || !aeroPart.rb)
        {
            return;
        }
        NeptuneImpact component = part.GetComponent<NeptuneImpact>();
        bool flag = (bool)component && (component.tailSurface || component.wingSurface);
        if ((bool)partJoint.joint && !flag)
        {
            part.BreakJointsToPart(aeroPart);
        }
        else
        {
            if ((!flag && part.rb != aeroPart.rb) || !component || Time.fixedTime - component.lastRequest < 0.25f)
            {
                return;
            }
            object obj = Plugin.Get<object>(part, "attachInfo");
            if (Plugin.Get<bool>(obj, "Valid") && !Plugin.Get<bool>(obj, "Broken"))
            {
                component.lastRequest = Time.fixedTime;
                Vector3 pointVelocity = part.rb.GetPointVelocity(part.transform.position);
                Vector3 relativePos = part.transform.position - aircraft.transform.position;
                if (aircraft.networked)
                {
                    aircraft.BreakPart(part.id, pointVelocity, relativePos);
                }
                if (!aircraft.networked || flag)
                {
                    part.Break(pointVelocity, relativePos);
                }
            }
        }
    }
}
