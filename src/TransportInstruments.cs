using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

namespace PoeingPack;

public sealed class TransportInstruments : MonoBehaviour
{
    public enum Measure
    {
        speed,
        alt,
        vsi,
        heading,
        pressure,
        hours,
        minutes,
        n1,
        ff,
        feed,
        track
    }

    [Serializable]
    public struct Pointer
    {
        public Transform pivot;

        public Quaternion home;

        public Measure measure;

        public int channel;
    }

    public Aircraft aircraft;

    public Renderer faces;

    public Transform[] hands;

    public Quaternion[] neutral;

    public int[] measures;

    public int[] channels;

    public Turbofan[] engines;

    public EngineFuelReading[] fuel;

    public FlightReadouts readouts;

    public Renderer[] trackMarks;

    private float nextUpdate;

    internal static void Fit(Aircraft ac, Model model, Transform deck, List<Renderer> renderers)
    {
        TransportInstruments transportInstruments = deck.gameObject.AddComponent<TransportInstruments>();
        transportInstruments.aircraft = ac;
        transportInstruments.faces = model.CabinPart("instrument housings", deck, deck);
        renderers.Add(transportInstruments.faces);
        transportInstruments.engines = (from e in ac.GetComponentsInChildren<Turbofan>(includeInactive: true)
                                        orderby e.name
                                        select e).ToArray();
        transportInstruments.fuel = transportInstruments.engines.Select((Turbofan e) => e.gameObject.AddComponent<EngineFuelReading>()).ToArray();
        List<Pointer> list = new List<Pointer>();
        List<Renderer> list2 = new List<Renderer>();
        using (StreamReader streamReader = new StreamReader(typeof(Model).Assembly.GetManifestResourceStream("gauges.txt")))
        {
            string text;
            while ((text = streamReader.ReadLine()) != null)
            {
                string[] f = text.Split('|');
                Func<int, float> func = (int i) => float.Parse(f[i], CultureInfo.InvariantCulture);
                Transform transform = new GameObject(f[0] + " pivot").transform;
                transform.SetParent(deck, worldPositionStays: false);
                transform.gameObject.layer = deck.gameObject.layer;
                transform.localPosition = new Vector3(func(2), func(3), func(4));
                Vector3 vector = new Vector3(func(5), func(6), func(7));
                transform.localRotation = Quaternion.LookRotation(Vector3.Cross(Vector3.right, vector), vector);
                list.Add(new Pointer
                {
                    pivot = transform,
                    home = transform.localRotation,
                    measure = (Measure)Enum.Parse(typeof(Measure), f[1]),
                    channel = (int)func(8)
                });
                Renderer item = model.CabinPart(f[0], deck, transform);
                renderers.Add(item);
                if (f[1] == "track")
                {
                    list2.Add(item);
                }
            }
        }
        transportInstruments.trackMarks = list2.ToArray();
        transportInstruments.hands = list.Select((Pointer p) => p.pivot).ToArray();
        transportInstruments.neutral = list.Select((Pointer p) => p.home).ToArray();
        transportInstruments.measures = list.Select((Pointer p) => (int)p.measure).ToArray();
        transportInstruments.channels = list.Select((Pointer p) => p.channel).ToArray();
        Renderer renderer = model.CabinPart("PFD readouts", deck, deck);
        renderers.Add(renderer);
        transportInstruments.readouts = renderer.gameObject.AddComponent<FlightReadouts>();
    }

    private static float Sweep(float value, float min, float max)
    {
        return -135f + 270f * Mathf.InverseLerp(min, max, value);
    }

    private void LateUpdate()
    {
        if (faces.enabled && (bool)aircraft && (bool)aircraft.cockpit && (bool)aircraft.cockpit.rb && !(Time.unscaledTime < nextUpdate))
        {
            nextUpdate = Time.unscaledTime + 0.033f;
            Refresh();
        }
    }

    public void Refresh()
    {
        Rigidbody rb = aircraft.cockpit.rb;
        LevelInfo i = NetworkSceneSingleton<LevelInfo>.i;
        Vector3 velocity = rb.linearVelocity;
        Vector3 vector = (i ? i.GetWind(aircraft.GlobalPosition()) : Vector3.zero);
        float magnitude = (velocity - vector).magnitude;
        float num = magnitude * 1.9438446f;
        float num2 = (rb.worldCenterOfMass.y - Datum.LocalSeaY) * 3.28084f;
        float value = velocity.y * 196.8504f;
        float value2 = 0.5f * aircraft.airDensity * magnitude * magnitude / 6894.757f;
        float num3 = (i ? i.timeOfDay : 0f);
        float y = aircraft.cockpit.transform.eulerAngles.y;
        float num4 = Mathf.DeltaAngle(y, Mathf.Atan2(velocity.x, velocity.z) * 57.29578f);
        bool flag = velocity.x * velocity.x + velocity.z * velocity.z > 1f && Mathf.Abs(num4) <= 60f;
        Renderer[] array = trackMarks;
        for (int j = 0; j < array.Length; j++)
        {
            array[j].forceRenderingOff = !flag;
        }
        for (int k = 0; k < hands.Length; k++)
        {
            int num5 = channels[k];
            float num6 = (Measure)measures[k] switch
            {
                Measure.speed => Sweep(num, 0f, 600f),
                Measure.alt => Sweep(num2, 0f, 50000f),
                Measure.vsi => Sweep(value, -6000f, 6000f),
                Measure.heading => y,
                Measure.pressure => Sweep(value2, 0f, 10f),
                Measure.hours => num3 * 30f,
                Measure.minutes => num3 * 360f,
                Measure.track => flag ? num4 : 0f,
                Measure.n1 => Sweep(engines[num5] ? (engines[num5].GetRPMRatio() * 100f) : 0f, 0f, 100f),
                _ => Sweep(fuel[num5] ? fuel[num5].Flow : 0f, 0f, 10f),
            };
            hands[k].localRotation = neutral[k] * Quaternion.AngleAxis(0f - num6, Vector3.forward);
        }
        if ((bool)readouts)
        {
            readouts.Show(Mathf.RoundToInt(num), Mathf.RoundToInt(num2));
        }
    }
}
