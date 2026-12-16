// A thorny crack in the floor swallows every droplet that falls into it.
// Jump over it or Mist across it.
public class ThornCrack : HazardBase
{
    public override void OnStreamContact(Metaball2D droplet)
    {
        if (MetaballManager.LoseDroplet(droplet))
            MetaballManager.ReportHazardHit("ThornCrack", 1);
    }
}
