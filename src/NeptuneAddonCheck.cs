using System.Collections;
using UnityEngine;

namespace PoeingPack;

public sealed class NeptuneAddonCheck : MonoBehaviour
{
    private IEnumerator Start()
    {
        WaitForSecondsRealtime delay = new WaitForSecondsRealtime(0.75f);
        while (!Neptune.RefreshWhenReady())
        {
            yield return delay;
        }
        Object.Destroy(base.gameObject);
    }
}
