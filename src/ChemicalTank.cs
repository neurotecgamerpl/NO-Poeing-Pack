using UnityEngine;

namespace PoeingPack;

public sealed class ChemicalTank : MonoBehaviour
{
    public const float ExtraKJ = 3000f;

    private PowerSupply supply;

    private UnitPart owner;

    internal void Connect(PowerSupply power, UnitPart wing)
    {
        if (!supply && (bool)power && !wing.IsDetached())
        {
            supply = power;
            owner = wing;
            owner.OnDetach += WingLost;
            Resize(3000f);
        }
    }

    private void WingLost(UnitPart wing)
    {
        Disconnect();
    }

    private void OnDestroy()
    {
        Disconnect();
    }

    internal void Disconnect()
    {
        if ((bool)owner)
        {
            owner.OnDetach -= WingLost;
        }
        owner = null;
        if ((bool)supply)
        {
            Resize(-3000f);
        }
        supply = null;
    }

    private void Resize(float delta)
    {
        float num = Mathf.Clamp01(supply.GetCharge());
        supply.ModifyCapacitance(delta);
        Plugin.Set(supply, "charge", num * Plugin.Get<float>(supply, "maxCharge"));
    }
}
