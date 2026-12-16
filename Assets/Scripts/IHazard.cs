// CRC card: IHazard. Everything that harms the stream implements this.
// HotRock, ThornCrack, SandSlide and SunZone are the four hazards.
// A new hazard is a new class like these. No stream code has to change.
public interface IHazard
{
    // Called when a droplet of the stream touches the hazard (never while the stream is Misting)
    void OnStreamContact(Metaball2D droplet);
}
