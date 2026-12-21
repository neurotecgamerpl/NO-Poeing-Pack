using UnityEngine;

namespace PoeingPack;

public sealed class BlackoutDome : MonoBehaviour
{
    public Transform spinner;

    private Aircraft owner;

    private UnitPart mount;

    private UnitPart fuselage;

    private bool stopped;

    private float restAngle;

    internal bool Running
    {
        get
        {
            if ((bool)owner && !stopped && !owner.disabled && (!mount || !mount.IsDetached()) && (!owner.cockpit || !owner.cockpit.IsDetached()))
            {
                if ((bool)fuselage)
                {
                    return !fuselage.IsDetached();
                }
                return true;
            }
            return false;
        }
    }

    internal float Bearing => Mathf.Repeat(spinner.localEulerAngles.y - restAngle, 360f);

    internal void Attach(Aircraft aircraft)
    {
        if (owner == aircraft)
        {
            return;
        }
        Unbind();
        owner = aircraft;
        mount = GetComponentInParent<AeroPart>();
        stopped = false;
        restAngle = spinner.localEulerAngles.y;
        if ((bool)owner)
        {
            owner.onDisableUnit += Crash;
            fuselage = owner.weaponManager.hardpointSets[0].hardpoints[0].part;
            if ((bool)fuselage)
            {
                fuselage.OnDetach += Separate;
            }
        }
        if ((bool)mount)
        {
            mount.OnDetach += Separate;
        }
    }

    private void Crash(Unit unused)
    {
        stopped = true;
    }

    private void Separate(UnitPart unused)
    {
        stopped = true;
    }

    private void Unbind()
    {
        if ((bool)owner)
        {
            owner.onDisableUnit -= Crash;
        }
        if ((bool)mount)
        {
            mount.OnDetach -= Separate;
        }
        if ((bool)fuselage)
        {
            fuselage.OnDetach -= Separate;
        }
    }

    private void OnDestroy()
    {
        Unbind();
    }
}
