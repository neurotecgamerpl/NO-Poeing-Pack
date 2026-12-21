using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PoeingPack;

public sealed class FlightReadouts : MonoBehaviour
{
    private Mesh instance;

    private Vector2[] uv;

    private int[][] digits;

    private float[] horizontal;

    private int speed = -1;

    private int altitude = -1;

    public void Show(int kt, int ft)
    {
        kt = Mathf.Clamp(kt, 0, 999);
        ft = Mathf.Clamp(ft, 0, 99999);
        if (kt == speed && ft == altitude)
        {
            return;
        }
        if (!instance)
        {
            instance = GetComponent<MeshFilter>().mesh;
            uv = instance.uv;
            horizontal = new float[uv.Length];
            List<int>[] array = (from _ in Enumerable.Range(0, 16)
                                 select new List<int>()).ToArray();
            for (int num = 0; num < uv.Length; num++)
            {
                int num2 = Mathf.RoundToInt((uv[num].x * 2048f - 22f) / 42f);
                horizontal[num] = uv[num].x * 2048f - (float)(22 + 42 * num2);
                array[num2].Add(num);
            }
            digits = array.Select((List<int> l) => l.ToArray()).ToArray();
        }
        speed = kt;
        altitude = ft;
        for (int num3 = 0; num3 < 16; num3++)
        {
            int num4 = num3 % 8;
            int num5 = ((num4 < 3) ? (2 - num4) : (7 - num4));
            int num6 = ((num4 < 3) ? kt : ft);
            for (int num7 = 0; num7 < num5; num7++)
            {
                num6 /= 10;
            }
            int num8 = num6 % 10;
            int[] array2 = digits[num3];
            foreach (int num10 in array2)
            {
                uv[num10].x = (820f + (float)num8 * 42f + horizontal[num10]) / 2048f;
            }
        }
        instance.uv = uv;
    }

    private void OnDestroy()
    {
        if ((bool)instance)
        {
            Object.Destroy(instance);
        }
    }
}
