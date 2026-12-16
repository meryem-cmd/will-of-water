using UnityEngine;

// Shared part of all hazards: finds out when a droplet touches the hazard.
// The collider of a hazard must be a trigger, so the water flows through it and is hurt by it.
[RequireComponent(typeof(Collider2D))]
public abstract class HazardBase : MonoBehaviour, IHazard
{
    private const int MetaballLayer = 8;

    protected virtual void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    // First touch of a droplet
    public abstract void OnStreamContact(Metaball2D droplet);

    // A droplet is still inside (called many times per second). Most hazards do not need it.
    protected virtual void OnStreamStay(Metaball2D droplet) { }

    void OnTriggerEnter2D(Collider2D other)
    {
        Metaball2D droplet = GetDroplet(other);
        if (droplet != null)
            OnStreamContact(droplet);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        Metaball2D droplet = GetDroplet(other);
        if (droplet != null)
            OnStreamStay(droplet);
    }

    private Metaball2D GetDroplet(Collider2D other)
    {
        if (other.gameObject.layer != MetaballLayer)
            return null;
        // In Mist the stream is vapour: every hazard is ignored
        if (MetaballManager.State == StreamState.Misting)
            return null;
        return other.GetComponent<Metaball2D>();
    }
}
