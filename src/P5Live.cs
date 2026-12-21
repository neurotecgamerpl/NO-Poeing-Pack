using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;

namespace PoeingPack;

// Shares the Mako glyph atlas and mesh pool. Coordinates are local to the aircraft.
public sealed partial class NeptuneScreen
{
    private const int MakoStrip = 20;
    private const int MakoNavigation = 21;
    private const int MakoPerformance = 22;

    internal static void FitMakoInstruments(Aircraft ac, Transform deck, Material glyphs,
        List<NeptuneScreen> screens, List<Renderer> renderers)
    {
        void Install(int page, string title, Vector3 pos, float w, float h, float tilt)
        {
            Transform support = Neptune.Pivot(ac.transform, deck, title, pos);
            var view = support.gameObject.AddComponent<NeptuneScreen>();
            view.mode = page;
            view.width = w;
            view.height = h;
            view.slope = tilt;
            support.gameObject.AddComponent<MeshFilter>();
            var renderer = support.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = glyphs;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            screens.Add(view);
            renderers.Add(renderer);
        }
        // Six coplanar windows on one mesh. The strip uses millimetres as
        // text units, with the origin of its middle pair at (50,50).
        Install(MakoStrip, "P-5 flight data strip", new Vector3(.0035f, .54528f, 14.95050f), .1f, .09558f, .3077f);
        Install(MakoNavigation, "P-5 left CDU", new Vector3(-.171505f, .09147f, 15.03370f), .103f, .052f, .8079f);
        Install(MakoPerformance, "P-5 right CDU", new Vector3(.17755f, .09147f, 15.03370f), .103f, .052f, .8079f);
    }

    private static string MakoBearing(float deg) =>
        (Mathf.RoundToInt(Mathf.Repeat(deg, 360f)) % 360).ToString("000", CultureInfo.InvariantCulture);

    private void MakoValue(float x, string text)
    {
        const float h = 12.5f;
        Text(50f + x - h * (.559f * text.Length + .091f) * .5f, 50f - h * .5f, h, text, Amber);
    }

    private void MakoFlightStrip(NeptuneReadings s)
    {
        MakoValue(-190f, Number(s.knots));
        MakoValue(-114f, Number(s.ground));
        MakoValue(-38f, MakoBearing(s.heading));
        MakoValue(38f, Number(s.feet));
        MakoValue(114f, Number(s.climb));
        MakoValue(190f, s.ground > 1f ? MakoBearing(s.track) : "---");
    }

    private void MakoRow(float y, string label, string value, Color32 colour)
    {
        Text(4f, y, 9.2f, label, White);
        Text(96f - value.Length * 5.59f, y, 10f, value, colour);
    }

    private void MakoCdu(NeptuneReadings s, bool left)
    {
        Text(4f, 86f, 10f, left ? "NAV STATUS" : "PERFORMANCE", Cyan);
        Text(80f, 86f, 9f, left ? "L01" : "R01", White);
        Rect(4f, 81f, 92f, .8f, Cyan);
        if (left)
        {
            MakoRow(67f, "HDG", MakoBearing(s.heading), Green);
            MakoRow(51f, "TRK", s.ground > 1f ? MakoBearing(s.track) : "---", Green);
            MakoRow(35f, "GS", Number(s.ground) + " KT", Green);
            MakoRow(19f, "ALT", Number(s.feet) + " FT", Green);
        }
        else
        {
            MakoRow(67f, "N1 L", Number(s.left) + " %", Green);
            MakoRow(51f, "N1 R", Number(s.right) + " %", Green);
            MakoRow(35f, "THR", Number(s.throttle) + " %", Green);
            MakoRow(19f, "FUEL", Number(s.fuel) + " KG", Green);
        }
        Rect(4f, 15f, 92f, .6f, Cyan);
        Text(4f, 3f, 8.5f, "P-5", White);
        Text(69f, 3f, 8.5f, "MAKO", Cyan);
    }
}
