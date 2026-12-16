using System.Collections.Generic;
using UnityEngine;

// Turns the game world into a Dune-style desert: desert-only terrain, a golden-hour / dusk sky with a huge sun
// and god rays, five layers of parallax dunes and mesas with sun-lit faces, haze, stars and a distant sandworm.
public class DuneWorld : MonoBehaviour
{
    const int WorldLayer = 9;   // same layer the terrain chunks use, so the main camera draws it
    const float DayLength = 90f;

    class Layer { public Transform[] copies = new Transform[3]; public float factor, yOff; }

    Camera cam; float h, w, ws;
    Transform lockRoot;
    List<Layer> layers = new List<Layer>();
    SpriteRenderer dusk, glow, core, rays; Transform sunT, raysT;
    SpriteRenderer[] stars; float[] starPh;
    Transform[] worm; Transform mouth; const int WormN = 16;
    float t0, nextTint;

    // Must run before EnvironmentGenerator.Start: keep only the Desert terrain group (on a copy of the asset).
    void Awake()
    {
        EnvironmentGenerator eg = FindObjectOfType<EnvironmentGenerator>();
        if (eg == null || eg.chunks == null) return;
        ChunksData copy = Instantiate(eg.chunks);
        List<ChunkGroup> desert = copy.chunkGroups.FindAll(g => g.name == "Desert");
        if (desert.Count > 0) { copy.chunkGroups = desert; eg.chunks = copy; }
    }

    void Start()
    {
        cam = Camera.main; if (cam == null) { enabled = false; return; }
        h = cam.orthographic ? cam.orthographicSize : 5f; w = h * Mathf.Max(cam.aspect, 1.5f); ws = Mathf.Max(2.3f * w, 16f);
        foreach (SpriteRenderer sr in FindObjectsOfType<SpriteRenderer>())
        {
            string n = sr.gameObject.name;
            if (n == "Sky Background" || n == "Sky Top Background" || n == "timecyc" || n == "timecyc (1)") sr.enabled = false;
        }
        Build();
    }

    // ---------- helpers ----------
    static Color C(int r, int g, int b, int a = 255) { return new Color32((byte)r, (byte)g, (byte)b, (byte)a); }
    static Color Dark(Color c, float k) { return new Color(c.r * k, c.g * k, c.b * k, c.a); }
    Sprite Finish(Texture2D t) { t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Bilinear; t.Apply(); return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f); }
    SpriteRenderer Make(string n, Sprite sp, int order, Transform parent)
    {
        GameObject g = new GameObject(n); g.layer = WorldLayer; g.transform.SetParent(parent, false);
        SpriteRenderer sr = g.AddComponent<SpriteRenderer>(); sr.sprite = sp; sr.sortingOrder = order; return sr;
    }
    Sprite Gradient(params Color[] bottomToTop)
    {
        Texture2D t = new Texture2D(1, 256); int n = bottomToTop.Length - 1;
        for (int y = 0; y < 256; y++) { float f = y / 255f * n; int a = Mathf.Min((int)f, n - 1); t.SetPixel(0, y, Color.Lerp(bottomToTop[a], bottomToTop[a + 1], f - a)); }
        return Finish(t);
    }
    Sprite Radial(int s, Color inner, Color outer, float hard, float power)
    {
        Texture2D t = new Texture2D(s, s); Color32[] px = new Color32[s * s];
        for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
        {
            float d = Vector2.Distance(new Vector2(x, y), new Vector2(s / 2f, s / 2f)) / (s / 2f);
            Color c = d < hard ? Color.Lerp(inner, inner, 0f) : outer;
            float a = d < hard ? 1f : Mathf.Pow(Mathf.Clamp01(1f - (d - hard) / (1f - hard)), power);
            px[y * s + x] = new Color(c.r, c.g, c.b, a * c.a);
        }
        t.SetPixels32(px); return Finish(t);
    }
    Sprite Rays()
    {
        int s = 512; Texture2D t = new Texture2D(s, s); Color32[] px = new Color32[s * s];
        for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
        {
            Vector2 d = new Vector2(x - s / 2f, y - s / 2f); float r = d.magnitude / (s / 2f); float ang = Mathf.Atan2(d.y, d.x);
            float wedge = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(ang * 7f) * 0.6f + Mathf.Sin(ang * 13f + 1f) * 0.4f), 2f);
            float a = wedge * Mathf.Pow(Mathf.Clamp01(1f - r), 1.6f);
            px[y * s + x] = new Color(1f, 0.8f, 0.45f, a);
        }
        t.SetPixels32(px); return Finish(t);
    }
    Sprite Orb(Color dark, Color lit)
    {
        int s = 64; Texture2D t = new Texture2D(s, s); Color32[] px = new Color32[s * s];
        for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
        {
            Vector2 d = new Vector2((x - s / 2f) / (s / 2f), (y - s / 2f) / (s / 2f)); float r = d.magnitude;
            float a = Mathf.Clamp01((1f - r) * 14f); Color c = Color.Lerp(dark, lit, Mathf.Clamp01(d.x * 0.6f + d.y * 0.3f + 0.35f));
            if ((int)(r * 6f) % 2 == 0 && r > 0.3f) c = Dark(c, 0.88f);   // ring ridges
            px[y * s + x] = new Color(c.r, c.g, c.b, a);
        }
        t.SetPixels32(px); return Finish(t);
    }
    // Seamlessly tiling dune / mesa strip. Faces that look toward the sun (right) are lit, crests get a rim light.
    Sprite Strip(Color rim, Color light, Color shade, float seed, float baseFrac, float ampFrac, bool mesa)
    {
        int W = 1024, H = 512; Color32[] px = new Color32[W * H]; float[] top = new float[W];
        int[] ks = { 1, 2, 3, 5, 8 }; float[] amps = { 0.55f, 0.3f, 0.22f, 0.12f, 0.06f };
        for (int x = 0; x < W; x++)
        {
            float v = 0f; for (int i = 0; i < ks.Length; i++) v += amps[i] * Mathf.Sin(Mathf.PI * 2f * ks[i] * x / W + seed * ks[i]);
            v /= 1.1f;
            if (mesa) v = Mathf.Clamp01(v * 3.2f + 0.35f) * 1.6f - 0.6f;
            top[x] = (baseFrac + ampFrac * v) * H;
        }
        Color clear = new Color(0, 0, 0, 0);
        for (int x = 0; x < W; x++)
        {
            float slope = top[(x + 1) % W] - top[(x + W - 1) % W]; float lit = Mathf.Clamp01(0.5f - slope * 0.30f);
            for (int y = 0; y < H; y++)
            {
                if (y > top[x]) { px[y * W + x] = clear; continue; }
                float depth = Mathf.Clamp01((top[x] - y) / Mathf.Max(1f, top[x]));
                Color c = Color.Lerp(shade, light, lit); c = Color.Lerp(c, Dark(shade, 0.55f), depth * 0.85f);
                if (top[x] - y < 4f) c = Color.Lerp(c, rim, 0.65f);
                px[y * W + x] = c;
            }
        }
        Texture2D t = new Texture2D(W, H); t.SetPixels32(px); return Finish(t);
    }

    // ---------- build ----------
    void Build()
    {
        GameObject lr = new GameObject("Dune Backdrop"); lr.layer = WorldLayer; lockRoot = lr.transform; lockRoot.SetParent(cam.transform, false); lockRoot.localPosition = new Vector3(0, 0, 12f);

        // sky: golden hour, plus a dusk layer that fades in and out
        Sprite day = Gradient(C(255, 214, 130), C(255, 205, 120), C(255, 196, 108), C(255, 186, 96), C(240, 130, 50), C(190, 70, 38), C(96, 38, 70), C(36, 22, 92));
        Sprite dsk = Gradient(C(214, 84, 40), C(206, 76, 44), C(190, 66, 52), C(150, 46, 60), C(88, 30, 78), C(44, 22, 92), C(24, 14, 74), C(10, 6, 40));
        SpriteRenderer sky = Make("Sky", day, -100, lockRoot); sky.transform.localScale = new Vector3(2f * w * 1.4f / 0.01f, 2.15f * h / 2.56f, 1f);
        dusk = Make("Dusk", dsk, -99, lockRoot); dusk.transform.localScale = sky.transform.localScale;

        // stars
        Sprite star = Radial(16, Color.white, new Color(1f, 0.95f, 0.85f, 1f), 0.15f, 1.5f);
        stars = new SpriteRenderer[80]; starPh = new float[80];
        for (int i = 0; i < stars.Length; i++)
        {
            stars[i] = Make("star", star, -98, lockRoot); float sc = Random.Range(0.6f, 1.6f); stars[i].transform.localScale = new Vector3(sc, sc, 1);
            stars[i].transform.localPosition = new Vector3(Random.Range(-w, w), Random.Range(0.25f * h, 0.98f * h), 0); starPh[i] = Random.Range(0f, 6.28f);
        }

        // sun, glow and god rays
        raysT = Make("Rays", Rays(), -97, lockRoot).transform; rays = raysT.GetComponent<SpriteRenderer>(); raysT.localScale = Vector3.one * (h * 2.6f / 5.12f);
        glow = Make("Glow", Radial(256, Color.white, new Color(1f, 0.55f, 0.18f, 1f), 0.0f, 2.2f), -96, lockRoot); glow.transform.localScale = Vector3.one * (h * 2.2f / 2.56f);
        core = Make("Sun", Radial(256, new Color(1f, 0.96f, 0.8f, 1f), new Color(1f, 0.85f, 0.5f, 1f), 0.9f, 4f), -95, lockRoot); core.transform.localScale = Vector3.one * (h * 0.62f / 2.56f);
        sunT = core.transform;

        // distant sandworm (behind the mesas)
        Sprite orb = Orb(C(70, 30, 14), C(214, 120, 64)); worm = new Transform[WormN];
        for (int i = 0; i < WormN; i++) worm[i] = Make("worm", orb, -92, lockRoot).transform;
        mouth = Make("mouth", Radial(64, C(255, 214, 150), C(120, 40, 18), 0.45f, 1.2f), -91, lockRoot).transform;

        // haze bands
        Sprite haze = Gradient(new Color(1f, 0.75f, 0.4f, 0f), new Color(1f, 0.72f, 0.38f, 0.55f), new Color(1f, 0.72f, 0.38f, 0f));
        SpriteRenderer hz1 = Make("Haze1", haze, -75, lockRoot); hz1.transform.localScale = new Vector3(2f * w * 1.4f / 0.01f, 0.5f * h / 2.56f, 1f); hz1.transform.localPosition = new Vector3(0, 0.2f * h, 0);
        SpriteRenderer hz2 = Make("Haze2", haze, -55, lockRoot); hz2.transform.localScale = new Vector3(2f * w * 1.4f / 0.01f, 0.35f * h / 2.56f, 1f); hz2.transform.localPosition = new Vector3(0, -0.12f * h, 0);

        // parallax dune layers, far to near
        AddLayer(Strip(C(255, 220, 170), C(232, 160, 112), C(160, 96, 92), 0.7f, 0.50f, 0.20f, true), -90, 0.97f, 0.55f * h);
        AddLayer(Strip(C(255, 214, 150), C(236, 150, 84), C(176, 92, 60), 2.1f, 0.52f, 0.10f, false), -80, 0.93f, 0.12f * h);
        AddLayer(Strip(C(255, 200, 128), C(216, 120, 56), C(138, 62, 28), 3.6f, 0.52f, 0.11f, false), -70, 0.86f, 0.00f * h);
        AddLayer(Strip(C(255, 186, 110), C(184, 90, 42), C(98, 42, 18), 5.0f, 0.52f, 0.12f, false), -60, 0.78f, -0.14f * h);
    }

    void AddLayer(Sprite sp, int order, float factor, float yOff)
    {
        Layer L = new Layer(); L.factor = factor; L.yOff = yOff;
        GameObject holder = new GameObject("Dune Layer " + order); holder.layer = WorldLayer;
        for (int i = 0; i < 3; i++)
        {
            SpriteRenderer sr = Make("copy" + i, sp, order, holder.transform); sr.transform.localScale = new Vector3(ws / 10.24f, 1.25f, 1f); L.copies[i] = sr.transform;
        }
        layers.Add(L);
    }

    // ---------- per frame ----------
    void LateUpdate()
    {
        if (cam == null) return;
        float cx = cam.transform.position.x, cy = cam.transform.position.y;
        foreach (Layer L in layers)
        {
            float shift = L.factor * cx; int c = Mathf.RoundToInt((cx - shift) / ws);
            for (int i = 0; i < 3; i++) L.copies[i].position = new Vector3(shift + (c + i - 1) * ws, cy + L.yOff, 2f);
        }
    }

    void Update()
    {
        if (cam == null) return;
        float dt = Time.unscaledDeltaTime; t0 += dt;
        float day = 0.5f + 0.5f * Mathf.Cos(t0 / DayLength * Mathf.PI * 2f);           // 1 = golden hour, 0 = dusk
        dusk.color = new Color(1, 1, 1, (1f - day) * 0.92f);
        for (int i = 0; i < stars.Length; i++) stars[i].color = new Color(1, 1, 1, Mathf.Pow(1f - day, 1.6f) * (0.55f + 0.45f * Mathf.Sin(t0 * 2f + starPh[i])));
        float sunY = Mathf.Lerp(-0.42f * h, 0.16f * h, day * day * (3f - 2f * day)); Vector3 sp = new Vector3(0.34f * w, sunY, 0);
        sunT.localPosition = sp; glow.transform.localPosition = sp; raysT.localPosition = sp;
        float pulse = 1f + 0.04f * Mathf.Sin(t0 * 1.3f);
        sunT.localScale = Vector3.one * (h * 0.62f / 2.56f) * pulse; glow.transform.localScale = Vector3.one * (h * 2.2f / 2.56f) * (1f + 0.06f * Mathf.Sin(t0 * 0.9f));
        Color sc = Color.Lerp(C(255, 120, 60), C(255, 244, 205), day); core.color = sc; glow.color = new Color(1f, 0.8f - 0.25f * (1f - day), 0.55f - 0.25f * (1f - day), 0.85f);
        raysT.Rotate(0, 0, 2.2f * dt); rays.color = new Color(1, 1, 1, 0.05f + 0.3f * day);

        // sandworm: an arc that rises and sinks behind the dunes
        float breach = Mathf.Clamp01(Mathf.Sin(t0 * 0.27f) * 1.7f + 0.2f);
        float R = 3.4f, baseY = -0.30f * h, ox = -0.42f * w, head = Mathf.PI * 0.30f + 0.06f * Mathf.Sin(t0 * 0.5f);
        for (int i = 0; i < WormN; i++)
        {
            float u = i / (float)(WormN - 1), th = head + u * 1.35f;
            Vector3 p = new Vector3(ox + R * Mathf.Cos(th), baseY + R * 1.0f * Mathf.Sin(th) * breach - (1f - breach) * 2.2f, 0);
            worm[i].localPosition = p; worm[i].localScale = Vector3.one * Mathf.Lerp(2.8f, 1.5f, u);
        }
        mouth.localPosition = worm[0].localPosition + new Vector3(0.45f, 0.1f, 0); mouth.localScale = Vector3.one * 2.1f;

        // dry the green bushes to desert scrub (obstacles spawn at runtime)
        if (Time.unscaledTime > nextTint)
        {
            nextTint = Time.unscaledTime + 0.6f;
            foreach (SpriteRenderer sr in FindObjectsOfType<SpriteRenderer>())
                if (sr.gameObject.name.StartsWith("Bush")) sr.color = new Color(0.86f, 0.68f, 0.38f, 1f);
        }
    }
}
