using UnityEngine;

namespace PoeingPack;

public sealed class TransportSpoilers : MonoBehaviour
{
    public Transform[] panels;

    public Transform[] pins;

    public Transform[] links;

    public float[] linkLengths;

    public AeroPart part;

    public Aircraft aircraft;

    public float fraction;

    private void FixedUpdate()
    {
        if (!aircraft || !part || part.IsDetached())
        {
            return;
        }
        ControlInputs inputs = aircraft.GetInputs();
        float value = Mathf.Max(inputs.brake, (inputs.throttle <= 0.001f && aircraft.speed > 18f) ? 1f : 0f);
        float a = fraction;
        fraction = Mathf.MoveTowards(fraction, Mathf.Clamp01(value), Time.fixedDeltaTime * 1.25f);
        if (!Mathf.Approximately(a, fraction))
        {
            for (int i = 0; i < panels.Length; i++)
            {
                panels[i].localRotation = Quaternion.AngleAxis(fraction * (48f - (float)i * 1.5f), Vector3.right);
                Vector3 forward = pins[i].position - links[i].position;
                links[i].rotation = Quaternion.LookRotation(forward, part.transform.up);
                links[i].localScale = new Vector3(1f, 1f, forward.magnitude / linkLengths[i]);
            }
        }
        if (!(fraction <= 0f) && !aircraft.remoteSim && (bool)part.rb)
        {
            Vector3 vector = part.rb.linearVelocity - aircraft.GetWindVelocity();
            part.rb.AddForce(-vector * (vector.magnitude * aircraft.airDensity * (3.25f * fraction)));
        }
    }
}
