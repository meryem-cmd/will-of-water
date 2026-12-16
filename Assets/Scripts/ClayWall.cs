using System.Collections.Generic;
using UnityEngine;

// CRC card: ClayWall (implements IBreakable).
// A dry clay wall that blocks the stream. Hold E near it to wear it away.
// Put it on the Default layer (NOT Environment), so the old Plumbing "on ground" code ignores it.
[RequireComponent(typeof(BoxCollider2D))]
public class ClayWall : MonoBehaviour, IBreakable
{
    // Every wall in the scene (MetaballManager uses this to find the wall in front of the water)
    public static readonly List<ClayWall> All = new List<ClayWall>();

    [Tooltip("How many seconds of Erode it takes to break the wall (3 s x 8 Will = 24 Will)")]
    public float secondsToErode = 3f;
    public Color freshColor = new Color(0.72f, 0.45f, 0.25f, 1f);
    public Color crackedColor = new Color(0.40f, 0.24f, 0.13f, 1f);
    public float fadeOutTime = 0.4f;

    private float integrity = 1f;
    private bool broken = false;
    private float fadeTimer = 0f;
    private BoxCollider2D box;
    private SpriteRenderer sr;

    public bool IsIntact { get { return !broken; } }
    public float Integrity01 { get { return integrity; } }
    public float LeftEdge { get { return box.bounds.min.x; } }

    void Awake()
    {
        box = GetComponent<BoxCollider2D>();
        sr = GetComponent<SpriteRenderer>();
    }

    void OnEnable()
    {
        if (!All.Contains(this))
            All.Add(this);
        ResetState();
    }

    void OnDisable()
    {
        All.Remove(this);
    }

    public void Erode(float deltaTime)
    {
        if (broken)
            return;
        integrity -= deltaTime / Mathf.Max(0.01f, secondsToErode);
        if (integrity <= 0f)
        {
            integrity = 0f;
            Break();
            return;
        }
        if (sr != null)
            sr.color = Color.Lerp(crackedColor, freshColor, integrity);
    }

    private void Break()
    {
        broken = true;
        fadeTimer = fadeOutTime;
        box.enabled = false;                // the path is open now
    }

    void Update()
    {
        if (broken && fadeTimer > 0f && sr != null)
        {
            fadeTimer -= Time.deltaTime;
            Color c = crackedColor;
            c.a = Mathf.Clamp01(fadeTimer / Mathf.Max(0.01f, fadeOutTime));
            sr.color = c;
            if (fadeTimer <= 0f)
                sr.enabled = false;
        }
    }

    // Used when the segment is returned to the pool and used again
    public void ResetState()
    {
        integrity = 1f;
        broken = false;
        fadeTimer = 0f;
        if (box == null) box = GetComponent<BoxCollider2D>();
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        box.enabled = true;
        if (sr != null)
        {
            sr.enabled = true;
            sr.color = freshColor;
        }
    }

    // Nearest intact wall that is just ahead of the front droplet
    public static ClayWall FindAhead(float fromX, float range)
    {
        ClayWall best = null;
        float bestLeft = float.MaxValue;
        foreach (ClayWall wall in All)
        {
            if (!wall.IsIntact)
                continue;
            float left = wall.box.bounds.min.x;
            if (left < fromX - 0.5f || left > fromX + range)
                continue;
            if (left < bestLeft)
            {
                bestLeft = left;
                best = wall;
            }
        }
        return best;
    }

    // In Mist the droplets are triggers and would pass through. A wall must still stop them.
    public static bool BlocksMistAt(float x)
    {
        foreach (ClayWall wall in All)
        {
            if (!wall.IsIntact)
                continue;
            Bounds b = wall.box.bounds;
            if (x > b.min.x - 0.7f && x < b.max.x)
                return true;
        }
        return false;
    }
}
