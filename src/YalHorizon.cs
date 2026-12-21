using UnityEngine;

namespace PoeingPack;

public sealed class YalHorizon : MonoBehaviour
{
    public Transform airframe;

    private Mesh mesh;

    private Vector2[] neutral;

    private Vector2[] current;

    private Renderer panel;

    private static readonly Vector2 Center = new Vector2(0.87890625f, 0.8095703f);

    private void Awake()
    {
        panel = GetComponent<Renderer>();
    }

    private void LateUpdate()
    {
        if (panel.enabled && (bool)airframe)
        {
            if (!mesh)
            {
                mesh = GetComponent<MeshFilter>().mesh;
                neutral = mesh.uv;
                current = new Vector2[neutral.Length];
            }
            float f = Mathf.Atan2(airframe.right.y, airframe.up.y);
            float value = Mathf.Asin(Mathf.Clamp(airframe.forward.y, -1f, 1f)) * 57.29578f;
            float num = Mathf.Cos(f);
            float num2 = Mathf.Sin(f);
            float num3 = Mathf.Clamp(value, -40f, 40f) * 2.6f / 2048f;
            for (int i = 0; i < current.Length; i++)
            {
                Vector2 vector = neutral[i] - Center;
                current[i] = Center + new Vector2(num * vector.x - num2 * vector.y, num2 * vector.x + num * vector.y + num3);
            }
            mesh.uv = current;
        }
    }

    private void OnDestroy()
    {
        if ((bool)mesh)
        {
            Object.Destroy(mesh);
        }
    }
}
