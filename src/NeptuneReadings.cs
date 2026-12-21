using UnityEngine;

namespace PoeingPack;

public struct NeptuneReadings
{
    public float knots;

    public float ground;

    public float feet;

    public float climb;

    public float pitch;

    public float roll;

    public float heading;

    public float track;

    public float fuel;

    public Vector4 fourRPM;

    public float left;

    public float right;

    public float throttle;

    public LandingGear.GearState gear;
}
