using System;
using UnityEngine;

// CRC card: RestlessBehaviour.
// Every 8 to 14 seconds the stream hops or surges by itself, so the player cannot memorise a route.
// Put this on the same object as MetaballManager (the "Metaballs Manager" object).
public class RestlessBehaviour : MonoBehaviour
{
    public MetaballManager stream;
    public float minInterval = 8f;
    public float maxInterval = 14f;
    [Range(0f, 1f)] public float hopChance = 0.5f;     // otherwise it surges
    public float surgeMultiplier = 1.6f;
    public float surgeSeconds = 1.5f;

    // Audio and VFX can subscribe to this later ("Hop" or "Surge")
    public static event Action<string> OnRestlessEvent;

    private float timer;

    void Start()
    {
        if (stream == null)
            stream = FindObjectOfType<MetaballManager>();
        ScheduleNext();
    }

    void Update()
    {
        // Wait until the water is moving and the player has control
        if (stream == null || !stream.control)
            return;

        timer -= Time.deltaTime;
        if (timer > 0f)
            return;
        ScheduleNext();

        // Never cancel an ability the player paid for
        if (MetaballManager.State == StreamState.Misting || MetaballManager.State == StreamState.Eroding)
            return;

        if (UnityEngine.Random.value < hopChance)
        {
            stream.Hop();
            if (OnRestlessEvent != null) OnRestlessEvent("Hop");
        }
        else
        {
            stream.Surge(surgeMultiplier, surgeSeconds);
            if (OnRestlessEvent != null) OnRestlessEvent("Surge");
        }
    }

    private void ScheduleNext()
    {
        timer = UnityEngine.Random.Range(minInterval, maxInterval);
    }
}
