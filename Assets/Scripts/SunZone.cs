using UnityEngine;

// A zone in the sun. The water evaporates slowly while the stream is inside.
// Mist (vapour) is not hurt by the sun.
public class SunZone : HazardBase
{
    [Tooltip("One droplet evaporates every this many seconds while the stream is inside")]
    public float secondsPerDroplet = 0.4f;

    private float lastContact = -10f;
    private float timer = 0f;

    public override void OnStreamContact(Metaball2D droplet)
    {
        lastContact = Time.time;
    }

    protected override void OnStreamStay(Metaball2D droplet)
    {
        lastContact = Time.time;
    }

    void Update()
    {
        bool inside = Time.time - lastContact < 0.15f;
        if (!inside)
        {
            timer = 0f;
            return;
        }
        timer += Time.deltaTime;
        while (timer >= secondsPerDroplet)
        {
            timer -= secondsPerDroplet;
            int lost = MetaballManager.LoseRandomDroplets(1);
            if (lost > 0)
                MetaballManager.ReportHazardHit("SunZone", lost);
        }
    }
}
