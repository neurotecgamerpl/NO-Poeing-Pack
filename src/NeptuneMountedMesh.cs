using UnityEngine;

namespace PoeingPack;

public sealed class NeptuneMountedMesh : MonoBehaviour
{
    public Weapon round;

    public Renderer original;

    public Renderer visible;

    private void LateUpdate()
    {
        visible.enabled = (bool)round && round.ammo > 0 && (bool)original && (!original.enabled || !original.gameObject.activeInHierarchy);
    }
}
