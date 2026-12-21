using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace PoeingPack;

public sealed partial class NeptuneScreen : MonoBehaviour
{
    public int mode;

    public float width;

    public float height;

    public float slope;

    private Mesh mesh;

    private readonly List<Vector3> pos = new List<Vector3>(800);

    private readonly List<Vector2> uv = new List<Vector2>(800);

    private readonly List<Color32> colors = new List<Color32>(800);

    private readonly List<int> indices = new List<int>(1200);

    private static readonly Color32 White = new Color32(222, 239, 231, byte.MaxValue);

    private static readonly Color32 Green = new Color32(102, 238, 156, byte.MaxValue);

    private static readonly Color32 Cyan = new Color32(88, 208, 228, byte.MaxValue);

    private static readonly Color32 Amber = new Color32(byte.MaxValue, 195, 77, byte.MaxValue);

    private static readonly Color32 Black = new Color32(8, 19, 24, byte.MaxValue);

    private static readonly Color32 Sky = new Color32(52, 119, 164, byte.MaxValue);

    private static readonly Color32 Earth = new Color32(137, 90, 54, byte.MaxValue);

    private static readonly Vector2 Solid = new Vector2(0.022f, 0.075f);

    private static Vector2 P(float x, float y)
    {
        return new Vector2(x, y);
    }

    private void Vertex(Vector2 p, Vector2 t, Color col)
    {
        float num = (p.y * 0.01f - 0.5f) * height;
        pos.Add(new Vector3((p.x * 0.01f - 0.5f) * width, num, num * slope));
        uv.Add(t);
        colors.Add(col);
    }

    private void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color col)
    {
        int count = pos.Count;
        Vertex(a, Solid, col);
        Vertex(b, Solid, col);
        Vertex(c, Solid, col);
        Vertex(d, Solid, col);
        Indices(count);
    }

    private void Indices(int n)
    {
        indices.Add(n);
        indices.Add(n + 2);
        indices.Add(n + 1);
        indices.Add(n);
        indices.Add(n + 3);
        indices.Add(n + 2);
    }

    private void Rect(float x, float y, float w, float h, Color c)
    {
        Quad(P(x, y), P(x + w, y), P(x + w, y + h), P(x, y + h), c);
    }

    private void Line(Vector2 a, Vector2 b, float w, Color c)
    {
        Vector2 normalized = (b - a).normalized;
        Vector2 vector = P(0f - normalized.y, normalized.x) * w * 0.5f;
        Quad(a - vector, b - vector, b + vector, a + vector, c);
    }

    private void Text(float x, float y, float h, string s, Color c)
    {
        float num = h * 0.65f;
        foreach (char c2 in s)
        {
            int num2 = c2 - 32;
            if (num2 >= 0 && num2 < 95 && c2 != ' ')
            {
                float num3 = (float)(num2 % 16 * 64 + 9) / 1024f;
                float num4 = 1f - (float)(num2 / 16 * 64 + 60) / 512f;
                float x2 = num3 + 0.044921875f;
                float y2 = num4 + 7f / 64f;
                int count = pos.Count;
                Vertex(P(x, y), P(num3, num4), c);
                Vertex(P(x + num, y), P(x2, num4), c);
                Vertex(P(x + num, y + h), P(x2, y2), c);
                Vertex(P(x, y + h), P(num3, y2), c);
                Indices(count);
            }
            x += num * 0.86f;
        }
    }

    private static string Number(float f)
    {
        return Mathf.RoundToInt(f).ToString(CultureInfo.InvariantCulture);
    }

    private static Vector2 Rad(float deg)
    {
        float f = deg * (MathF.PI / 180f);
        return P(Mathf.Sin(f), Mathf.Cos(f));
    }

    private void Arc(Vector2 c, float r, float a, float b, float w, Color color)
    {
        int num = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(b - a) / 10f));
        Vector2 a2 = c + r * Rad(a);
        for (int i = 1; i <= num; i++)
        {
            Vector2 vector = c + r * Rad(Mathf.Lerp(a, b, (float)i / (float)num));
            Line(a2, vector, w, color);
            a2 = vector;
        }
    }

    private void Horizon(NeptuneReadings s, float l, float r, float bot, float top)
    {
        Vector2 vector = Rad(s.roll);
        Vector2 vector2 = P(vector.y, 0f - vector.x);
        Vector2 vector3 = P((l + r) * 0.5f, (bot + top) * 0.5f);
        Vector2 vector4 = vector3 - vector * Mathf.Clamp(s.pitch, -55f, 55f) * 0.88f;
        Rect(l, bot, r - l, top - bot, Sky);
        Vector2[] array = new Vector2[4]
        {
            P(l, bot),
            P(r, bot),
            P(r, top),
            P(l, top)
        };
        int count = pos.Count;
        int num = 0;
        for (int i = 0; i < 4; i++)
        {
            Vector2 vector5 = array[i];
            Vector2 vector6 = array[(i + 1) % 4];
            float num2 = Vector2.Dot(vector5 - vector4, vector);
            float num3 = Vector2.Dot(vector6 - vector4, vector);
            if (num2 <= 0f)
            {
                Vertex(vector5, Solid, Earth);
                num++;
            }
            if (num2 < 0f != num3 < 0f)
            {
                Vertex(Vector2.Lerp(vector5, vector6, num2 / (num2 - num3)), Solid, Earth);
                num++;
            }
        }
        for (int j = 1; j < num - 1; j++)
        {
            indices.Add(count);
            indices.Add(count + j + 1);
            indices.Add(count + j);
        }
        for (int k = -3; k <= 3; k++)
        {
            Vector2 vector7 = vector4 + vector * ((float)k * 8.8f);
            float num4 = ((k == 0) ? 19 : ((k % 2 == 0) ? 7 : 4));
            Vector2 a = vector7 - vector2 * num4;
            Vector2 b = vector7 + vector2 * num4;
            if (Mathf.Min(a.x, b.x) >= l && Mathf.Max(a.x, b.x) <= r && Mathf.Min(a.y, b.y) >= bot && Mathf.Max(a.y, b.y) <= top)
            {
                Line(a, b, 0.85f, White);
            }
        }
        Line(vector3 - P(14f, 0f), vector3 - P(4f, 0f), 1.9f, Amber);
        Line(vector3 + P(4f, 0f), vector3 + P(14f, 0f), 1.9f, Amber);
        Rect(vector3.x - 1f, vector3.y - 1f, 2f, 2f, Amber);
    }

    // Primary, navigation, engine and airframe pages for the square Mako units.
    private static readonly Color32 MakoTapeBackground = new Color32(27, 47, 57, 255);
    private static readonly Color32 MakoGuide = new Color32(72, 115, 124, 255);

    private void MakoCenter(float x, float y, float size, string value, Color32 color)
    {
        Text(x - (value.Length * .559f + .091f) * size * .5f, y - size * .5f, size, value, color);
    }

    private void MakoTape(float value, bool speed)
    {
        float start = speed ? 0f : 78f;
        float width = speed ? 18f : 22f;
        float middle = start + width * .5f;
        int step = speed ? 10 : 100;
        Rect(start, 21f, width, 59f, MakoTapeBackground);
        int nearest = Mathf.RoundToInt(value / step);
        for (int i = nearest - 5; i <= nearest + 5; ++i)
        {
            if (speed && i < 0)
                continue;
            float y = 50.5f + (i * step - value) * 6.5f / step;
            if (y < 23f || y > 78f || Mathf.Abs(y - 50.5f) < 7f)
                continue;
            bool major = (i & 1) == 0;
            float tick = major ? 2.8f : 1.4f;
            Rect(speed ? width - tick : start, y - .23f, tick, .46f, White);
            if (major)
                MakoCenter(middle + (speed ? -1.3f : 1.4f), y, speed ? 5.2f : 4.65f, Number(i * step), White);
        }
        Rect(start, 45f, width, 11f, White);
        Rect(start + .5f, 45.5f, width - 1f, 10f, Black);
        string current = Number(value);
        MakoCenter(middle, 50.5f, speed ? 7.6f : (current.Length > 5 ? 5.5f : 6.7f), current, Green);
        MakoCenter(middle, 84f, 5.5f, speed ? "TAS" : "ALT", Cyan);
        MakoCenter(middle, 17f, 4.8f, speed ? "KT" : "FT", Cyan);
    }

    private void Pfd(NeptuneReadings s)
    {
        Text(2f, 92f, 5.6f, "GS " + Number(s.ground), White);
        MakoCenter(49f, 94.8f, 5.7f, "HDG " + MakoBearing(s.heading), Green);
        Text(70f, 92f, 5.1f, "VS " + Number(s.climb), White);
        Rect(1f, 89f, 98f, .5f, MakoGuide);
        Horizon(s, 18f, 78f, 21f, 80f);
        var center = P(48f, 50.5f);
        for (int a = -60; a <= 60; a += 10)
        {
            if (Mathf.Abs(a) > 30 && Mathf.Abs(a) < 60)
                continue;
            Vector2 tick = Rad(a);
            Line(center + tick * 27.1f, center + tick * (a % 30 == 0 ? 31f : 29.5f), .7f, White);
        }
        Vector2 bank = Rad(Mathf.Clamp(-s.roll, -60f, 60f));
        Line(center + bank * 24f, center + bank * 26.4f, 1.6f, Amber);
        MakoTape(s.knots, true);
        MakoTape(s.feet, false);
        Rect(1f, 13f, 98f, .5f, MakoGuide);
        int nearest = Mathf.RoundToInt(s.heading / 5f);
        for (int i = nearest - 8; i <= nearest + 8; i++)
        {
            float x = 48f + Mathf.DeltaAngle(s.heading, i * 5f) * 1.2f;
            if (x < 4.5f || x > 95.5f)
                continue;
            bool major = (i & 1) == 0;
            Rect(x - .25f, major ? 8.5f : 10.5f, .5f, major ? 4.5f : 2.5f, White);
            if (major)
                MakoCenter(x, 4.5f, 5.1f, MakoBearing(i * 5f).Substring(0, 2), White);
        }
        Line(P(46f, 17f), P(48f, 13f), 1.25f, Amber);
        Line(P(50f, 17f), P(48f, 13f), 1.25f, Amber);
    }

    private void Navigation(NeptuneReadings s)
    {
        Text(2f, 92f, 5.5f, "GS " + Number(s.ground), Cyan);
        MakoCenter(50f, 95f, 6.6f, "HDG " + MakoBearing(s.heading), Green);
        Text(71f, 92f, 5.5f, "TAS " + Number(s.knots), Cyan);
        Rect(1f, 89f, 98f, .45f, MakoGuide);
        Vector2 c = P(50f, 44f);
        Arc(c, 39f, 0f, 360f, .55f, White);
        Arc(c, 19.5f, 0f, 360f, .4f, MakoGuide);
        for (int degrees = 0; degrees < 360; degrees += 5)
        {
            var tick = Rad(degrees - s.heading);
            Line(c + tick * 39f, c + tick * (degrees % 30 == 0 ? 35f : (degrees % 10 == 0 ? 36.5f : 37.5f)), .53f, White);
            if (degrees % 30 != 0)
                continue;
            Vector2 label = c + 31f * tick;
            bool cardinal = degrees % 90 == 0;
            MakoCenter(label.x, label.y, cardinal ? 6.6f : 5.1f, cardinal ? "NESW"[degrees / 90].ToString() : Number(degrees / 10), cardinal ? Cyan : White);
        }
        if (s.ground > 1f)
        {
            Vector2 tr = Rad(s.track - s.heading);
            Line(c + tr * 7f, c + tr * 26f, .93f, Green);
            Line(c + tr * 36f, c + tr * 40f, 1.6f, Green);
            Text(2f, 2f, 4.9f, "TRK " + MakoBearing(s.track), Green);
        }
        Line(P(47.8f, 87f), P(50f, 83f), 1.35f, Amber);
        Line(P(52.2f, 87f), P(50f, 83f), 1.35f, Amber);
        Line(P(50f, 50f), P(50f, 38f), 1.25f, White);
        Line(P(43.2f, 43f), P(56.8f, 43f), 1.25f, White);
        Line(P(47f, 39f), P(53f, 39f), 1f, White);
        Text(78f, 2f, 4.9f, "HDG UP", Cyan);
    }

    private void Engines(NeptuneReadings s)
    {
        Text(3f, 91f, 6f, "ENGINE", White);
        Text(78f, 91f, 6f, "N1 %", Cyan);
        Rect(2f, 88f, 96f, .5f, MakoGuide);
        for (int i = 0; i < 2; ++i)
        {
            float x = i == 0 ? 25f : 75f;
            float value = i == 0 ? s.left : s.right;
            MakoCenter(x, 82.4f, 5.3f, i == 0 ? "LEFT" : "RIGHT", Cyan);
            Vector2 c = P(x, 58f);
            Arc(c, 18.5f, -130f, 130f, .8f, White);
            float angle = Mathf.Lerp(-130f, 130f, Mathf.Clamp01(value * .01f));
            if (angle > -129.9f)
                Arc(c, 12.7f, -130f, angle, 1.6f, MakoGuide);
            for (int j = 0; j <= 10; j++)
            {
                var tick = Rad(-130f + j * 26f);
                Line(c + tick * 18.5f, c + tick * (j % 5 == 0 ? 14.6f : 16.4f), .75f, White);
            }
            Line(c, c + Rad(angle) * 15f, 1.45f, Green);
            Rect(x - 9f, 40.1f, 18f, 9.9f, MakoTapeBackground);
            MakoCenter(x, 45f, 7.3f, Number(value), Green);
        }
        Rect(2f, 36f, 96f, .5f, MakoGuide);
        Text(3f, 26f, 5.6f, "THROTTLE", Cyan);
        Rect(33f, 26.6f, 43f, 4f, MakoTapeBackground);
        if (s.throttle > 0)
            Rect(33f, 26.6f, 43f * Mathf.Clamp01(s.throttle * .01f), 4f, Green);
        MakoCenter(88f, 28.7f, 5.5f, Number(s.throttle) + "%", White);
        Rect(2f, 20.5f, 96f, .5f, MakoGuide);
        Text(3f, 7f, 6.2f, "TOTAL FUEL", Cyan);
        MakoCenter(73f, 10f, 7.4f, Number(s.fuel) + " KG", Green);
    }

    private void Systems(NeptuneReadings s)
    {
        Text(3f, 89f, 7.5f, "AIRFRAME", White);
        Text(78f, 90f, 6.3f, "P-5", Cyan);
        Rect(3f, 85f, 94f, .55f, MakoGuide);
        bool down = s.gear == LandingGear.GearState.LockedExtended;
        bool up = s.gear == LandingGear.GearState.LockedRetracted;
        Color32 color = down || up ? Green : Amber;
        Text(3f, 68f, 6.4f, "LANDING GEAR", Cyan);
        Rect(53f, 63f, 44f, 16f, color);
        Rect(53.8f, 63.8f, 42.4f, 14.4f, Black);
        MakoCenter(75f, 71f, 8.6f, down ? "DOWN" : up ? "UP" : "TRANSIT", color);
        Text(3f, 45f, 6.4f, "THROTTLE", Cyan);
        MakoCenter(75f, 48f, 8.6f, Number(s.throttle) + " %", Green);
        Text(3f, 26f, 6.4f, "V/S FPM", Cyan);
        MakoCenter(75f, 29f, 8.6f, Number(s.climb), Green);
        Text(3f, 7f, 6.4f, "FUEL KG", Cyan);
        MakoCenter(75f, 10f, 8.6f, Number(s.fuel), Green);
    }

    private void Standby(NeptuneReadings s)
    {
        bool flag = mode == 6;
        Vector2 vector = P(50f, 52f);
        Arc(vector, 41f, -135f, 135f, 1.5f, White);
        for (int i = 0; i <= 10; i++)
        {
            Vector2 vector2 = Rad(-135 + i * 27);
            Line(vector + vector2 * 40f, vector + vector2 * ((i % 2 == 0) ? 33 : 36), 2f, White);
        }
        float num = (flag ? Mathf.Clamp01(s.knots / 500f) : (Mathf.Repeat(s.feet, 1000f) / 1000f));
        Line(vector, vector + Rad(-135f + 270f * num) * 34f, 2.7f, White);
        MakoCenter(50f, 16f, 9.5f, Number(flag ? s.knots : s.feet) + (flag ? " KT" : " FT"), Green);
    }

    private static string EagleCourse(float course)
    {
        return (Mathf.RoundToInt(Mathf.Repeat(course, 360f)) % 360).ToString("000", CultureInfo.InvariantCulture);
    }

    private void EagleCenter(float x, float y, float size, string value, Color32 color)
    {
        Text(x - (value.Length * 0.559f + 0.091f) * size * 0.5f, y, size, value, color);
    }

    // A nearby graduation keeps the tape motion continuous.
    private void EagleTape(float value, bool speed)
    {
        int step = speed ? 10 : 100;
        float x = speed ? 0f : 80f;
        Rect(x, 27f, 20f, 49f, new Color32(30, 48, 57, 255));
        int centerTick = Mathf.RoundToInt(value / step);
        for (int offset = -5; offset <= 5; ++offset)
        {
            int tick = centerTick + offset;
            if (speed && tick < 0)
                continue;
            float y = 51.5f + ((tick * step - value) / step) * 5.2f;
            if (y < 29f || y > 74f || Mathf.Abs(y - 51.5f) < 6.4f)
                continue;
            bool major = tick % 2 == 0;
            float length = major ? 3f : 1.65f;
            Rect(speed ? 20f - length : x, y - 0.17f, length, 0.34f, White);
            if (major)
            {
                EagleCenter(speed ? 8.5f : 91.5f, y - 1.7f, speed ? 3.9f : 3.55f, Number(tick * step), White);
            }
        }
        Rect(x, 46.7f, 20f, 9.6f, Green);
        Rect(x + 0.45f, 47.15f, 19.1f, 8.7f, Black);
        EagleCenter(x + 10f, 48.8f, speed ? 5.7f : 5.1f, Number(value), Green);
    }

    private void EaglePrimary(NeptuneReadings s)
    {
        EagleCenter(10f, 92f, 4.7f, "TAS", Cyan);
        EagleCenter(50f, 92f, 4.7f, "ATTITUDE", White);
        EagleCenter(90f, 92f, 4.7f, "ALT", Cyan);
        Rect(1f, 89f, 98f, 0.35f, Cyan);
        EagleCenter(10f, 79f, 4.6f, "KT", White);
        EagleCenter(90f, 79f, 4.6f, "FT", White);
        Horizon(s, 20f, 80f, 27f, 76f);
        Vector2 pivot = P(50f, 51.5f);
        for (int angle = -60; angle <= 60; angle += 10)
        {
            if (Mathf.Abs(angle) == 40 || Mathf.Abs(angle) == 50)
                continue;
            Vector2 direction = Rad(angle);
            direction.y *= 0.80f;
            Line(pivot + direction * 34f, pivot + direction * (angle % 30 == 0 ? 38.5f : 36.3f), 0.62f, White);
        }
        Vector2 bank = Rad(Mathf.Clamp(-s.roll, -60f, 60f));
        bank.y *= 0.8f;
        Line(pivot + bank * 30f, pivot + bank * 33.2f, 1.6f, Amber);
        EagleTape(s.knots, true);
        EagleTape(s.feet, false);
        Rect(0f, 26.4f, 100f, 0.6f, White);
        for (int i = -4; i <= 4; ++i)
        {
            float course = (Mathf.RoundToInt(s.heading / 10f) + i) * 10f;
            float x = 50f + Mathf.DeltaAngle(s.heading, course) * 1.12f;
            if (x < 6f || x > 94f || Mathf.Abs(x - 50f) < 14.5f)
                continue;
            Rect(x - 0.22f, 23f, 0.44f, 3f, White);
            EagleCenter(x, 17.8f, 4.4f, EagleCourse(course).Substring(0, 2), White);
        }
        Rect(39f, 16.9f, 22f, 9.5f, Black);
        EagleCenter(50f, 18f, 6.5f, EagleCourse(s.heading), Green);
        EagleCenter(50f, 11.6f, 4.4f, "HDG", Cyan);
        Rect(1f, 9.5f, 98f, 0.3f, Cyan);
        Text(2f, 2.2f, 5f, "V/S", Cyan);
        EagleCenter(50f, 1.9f, 5.9f, Number(s.climb), White);
        Text(85f, 2.2f, 5f, "FPM", Cyan);
    }

    private void EagleNavigation(NeptuneReadings s)
    {
        const float aspect = 0.80f;
        Vector2 center = P(50f, 43f);
        Text(2f, 92f, 5.1f, "GS " + Number(s.ground), White);
        Text(67f, 92f, 5.1f, "TAS " + Number(s.knots), White);
        EagleCenter(50f, 91f, 5.8f, "HDG " + EagleCourse(s.heading), Green);
        Rect(1f, 88f, 98f, 0.35f, Cyan);
        for (int i = 0; i < 360; i += 5)
        {
            Vector2 direction = Rad(i - s.heading);
            Vector2 end = Rad(i + 5 - s.heading);
            direction.y *= aspect;
            end.y *= aspect;
            Line(center + direction * 47f, center + end * 47f, 0.55f, White);
            if (i % 10 == 0)
                Line(center + direction * 23.5f, center + end * 23.5f, 0.35f, Cyan);
            Line(center + direction * 47f, center + direction * (i % 30 == 0 ? 42f : (i % 10 == 0 ? 44f : 45.4f)), 0.55f, White);
            if (i % 30 != 0)
                continue;
            Vector2 label = center + direction * 37f;
            string text = i % 90 == 0 ? "NESW"[i / 90].ToString() : Number(i / 10);
            EagleCenter(label.x, label.y - 2.3f, 4.9f, text, i % 90 == 0 ? Cyan : White);
        }
        if (s.ground > 1f)
        {
            Vector2 track = Rad(s.track - s.heading);
            track.y *= aspect;
            Line(center + track * 8.5f, center + track * 31f, 0.95f, Green);
            Text(2f, 1.6f, 4.8f, "TRK " + EagleCourse(s.track), Green);
        }
        Line(P(50f, 47f), P(50f, 38f), 1.15f, White);
        Line(P(44f, 42.6f), P(56f, 42.6f), 1.05f, White);
        Line(P(47f, 39f), P(53f, 39f), 0.95f, White);
        Line(P(48f, 84f), P(50f, 81f), 1f, Amber);
        Line(P(52f, 84f), P(50f, 81f), 1f, Amber);
        Text(76f, 1.6f, 4.8f, "HDG UP", Cyan);
    }

    private void EagleEngines(NeptuneReadings s)
    {
        var steel = new Color32(40, 60, 68, 255);
        Text(2f, 91.8f, 5.6f, "ENGINE", White);
        Text(80f, 91.8f, 5.6f, "N1 %", Cyan);
        Rect(1f, 89f, 98f, 0.35f, Cyan);
        for (int i = 0; i < 4; ++i)
        {
            float x = 12.5f + i * 25f;
            float n = s.fourRPM[i];
            EagleCenter(x, 81f, 5.7f, Number(i + 1), Cyan);
            Rect(x - 8.8f, 69.7f, 17.6f, 9f, steel);
            EagleCenter(x, 71f, 6.1f, Number(n), White);
            Rect(x - 2.5f, 32f, 5f, 34f, steel);
            float amount = Mathf.Clamp01(n * 0.01f) * 34f;
            if (amount > 0)
                Rect(x - 2.5f, 32f, 5f, amount, Green);
            for (int tick = 0; tick <= 10; ++tick)
            {
                float width = (tick % 5 == 0) ? 4.5f : 2f;
                Rect(x + 3.7f, 31.85f + 3.4f * tick, width, 0.33f, White);
            }
            Rect(x - 4.3f, 31.45f + amount, 8.6f, 1.1f, White);
        }
        Rect(1f, 27f, 98f, 0.35f, Cyan);
        Text(2f, 17f, 5.8f, "TOTAL FUEL", White);
        Text(51f, 17f, 6f, Number(s.fuel), Green);
        Text(89f, 17f, 5.8f, "KG", Cyan);
        Text(2f, 4f, 5.8f, "LANDING GEAR", White);
        bool down = s.gear == LandingGear.GearState.LockedExtended;
        bool up = s.gear == LandingGear.GearState.LockedRetracted;
        Text(68f, 4f, 5.8f, down ? "DOWN" : up ? "UP" : "TRANSIT", up ? White : down ? Green : Amber);
    }


    public void Draw(NeptuneReadings state)
    {
        if (mode == Airframe)
        {
            RefreshAirframe();
            return;
        }
        if (!mesh)
        {
            mesh = new Mesh
            {
                name = "P-5 live symbology"
            };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }
        pos.Clear();
        uv.Clear();
        colors.Clear();
        indices.Clear();
        if (mode != MakoStrip)
            Rect(0f, 0f, 100f, 100f, Black);
        switch (mode)
        {
            case MakoStrip:
                MakoFlightStrip(state);
                break;
            case MakoNavigation:
            case MakoPerformance:
                MakoCdu(state, mode == MakoNavigation);
                break;
            case 10:
                EaglePrimary(state);
                break;
            case 11:
                EagleNavigation(state);
                break;
            case 12:
                EagleEngines(state);
                break;
            case 0:
            case 1:
                Pfd(state);
                break;
            case 2:
                Navigation(state);
                break;
            case 3:
                Engines(state);
                break;
            case 4:
                Systems(state);
                break;
            default:
                Standby(state);
                break;
        }
        mesh.Clear();
        mesh.SetVertices(pos);
        mesh.SetColors(colors);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(indices, 0);
        mesh.RecalculateBounds();
    }

    private void OnDestroy()
    {
        if ((bool)mesh)
        {
            UnityEngine.Object.Destroy(mesh);
        }
    }
}
