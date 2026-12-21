using UnityEngine;

namespace PoeingPack;

public sealed class ExteriorFlightDeck : MonoBehaviour
{
    public GameObject shell;

    public Renderer[] closeDetails;

    private bool broken;

    internal void View(bool inside)
    {
        shell.SetActive(!inside);
        Renderer[] array = closeDetails;
        for (int i = 0; i < array.Length; i++)
        {
            array[i].enabled = broken;
        }
    }

    internal void SetDamaged(bool damaged)
    {
        broken = damaged;
        Renderer[] array = closeDetails;
        for (int i = 0; i < array.Length; i++)
        {
            array[i].enabled = damaged;
        }
    }
}
