using UnityEngine;

// Loose sand drags the stream back. No water is lost, but the camera keeps moving,
// so staying here too long pushes the stream off screen.
public class SandSlide : HazardBase
{
    [Range(0.05f, 1f)] public float speedMultiplier = 0.35f;

    private float lastEnter = -10f;

    public override void OnStreamContact(Metaball2D droplet)
    {
        // count one "hit" when the stream arrives, not for every droplet
        if (Time.time - lastEnter > 1.5f)
            MetaballManager.ReportHazardHit("SandSlide", 0);
        lastEnter = Time.time;
    }

    protected override void OnStreamStay(Metaball2D droplet)
    {
        MetaballManager.ApplyDrag(speedMultiplier);
    }
}
