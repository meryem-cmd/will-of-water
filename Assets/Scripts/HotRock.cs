using UnityEngine;

// A hot rock turns the water that touches it into steam. Jump over it or Mist through it.
public class HotRock : HazardBase
{
    [Range(0f, 1f)] public float steamChance = 0.7f;   // chance that a touching droplet is lost

    public override void OnStreamContact(Metaball2D droplet)
    {
        if (Random.value > steamChance)
            return;
        if (MetaballManager.LoseDroplet(droplet))
            MetaballManager.ReportHazardHit("HotRock", 1);
    }
}
