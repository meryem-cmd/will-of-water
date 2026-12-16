using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Dune-inspired main menu. Builds its whole UI, art and sound from code,
// so it only needs to be attached to one empty GameObject in an empty scene.
public class DuneMenu : MonoBehaviour
{
    public string gameScene = "Main";
    [Tooltip("Optional menu music. If empty, the script looks for Assets/Resources/menu_music.")]
    public AudioClip soundtrack;
    public string gameTitle = "W I L L   O F   W A T E R";
    public string tagline = "A SINGLE DROP CROSSING THE DEEP DESERT";

    static readonly Color Sand = new Color32(236, 210, 156, 255);
    static readonly Color Cream = new Color32(255, 241, 207, 255);
    static readonly Color Ochre = new Color32(201, 132, 58, 255);
    static readonly Color Ember = new Color32(226, 85, 43, 255);
    static readonly Color Night = new Color32(27, 15, 8, 255);
    static readonly Color Spice = new Color32(88, 195, 240, 255);

    class Btn { public RectTransform rt; public Image bg; public Outline mark; public Text txt; public Action click; public GameObject panel; public Color baseCol; public Color baseTxt; public float scale = 1f; }
    class Sld { public RectTransform rt, fill; public Text val; public Action<float> set; public GameObject panel; public float v; }
    class Mode { public string name, desc; public float speed; public Btn btn; }

    Font font;
    RectTransform root;
    Image sun, fade;
    RectTransform[] dunes = new RectTransform[3];
    float[] duneAmp = { 40f, 70f, 110f };
    float[] duneSpd = { 0.12f, 0.2f, 0.33f };
    RectTransform[] streaks; float[] streakV;
    GameObject sandRoot;
    Text titleText, tagText, playOverlayText;
    Image playOverlay;
    List<Btn> buttons = new List<Btn>();
    List<Btn> mainButtons = new List<Btn>();
    List<Sld> sliders = new List<Sld>();
    List<Mode> modes = new List<Mode>();
    GameObject modesPanel, settingsPanel, controlsPanel, openPanel;
    Btn hovered; int sel; Sld dragging; bool busy;
    float musicVol = 0.7f, sfxVol = 0.8f; bool sandOn = true, shakeOn = true;
    AudioSource musicSrc, windSrc, sfxSrc, trackSrc;
    AudioClip clickClip, hoverClip, rumbleClip, goClip;
    float t0;

    void Awake()
    {
        Time.timeScale = 1f;
        font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        musicVol = PlayerPrefs.GetFloat("dune_music", 0.7f);
        sfxVol = PlayerPrefs.GetFloat("dune_sfx", 0.8f);
        sandOn = PlayerPrefs.GetInt("dune_sand", 1) == 1;
        shakeOn = PlayerPrefs.GetInt("dune_shake", 1) == 1;
        EnsureCamera();
        BuildAudio();
        BuildUI();
        SelectMode(GameMode.Name, false);
    }

    void EnsureCamera()
    {
        if (Camera.main != null) return;
        GameObject g = new GameObject("Menu Camera"); g.tag = "MainCamera";
        Camera c = g.AddComponent<Camera>(); c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Night; c.orthographic = true;
        g.AddComponent<AudioListener>();
    }

    // ---------- Audio (all generated, no files needed) ----------
    const int SR = 44100;
    AudioClip Make(string n, float sec, Func<float, int, float> f)
    {
        int len = (int)(sec * SR); float[] d = new float[len];
        for (int i = 0; i < len; i++) d[i] = f((float)i / SR, i);
        AudioClip c = AudioClip.Create(n, len, 1, SR, false); c.SetData(d, 0); return c;
    }
    void BuildAudio()
    {
        const float TAU = Mathf.PI * 2f;
        // Deep drone. Every frequency is a multiple of 0.125 Hz, so the 8 s loop is seamless.
        AudioClip drone = Make("drone", 8f, (t, i) =>
        {
            float swell = 0.75f + 0.25f * Mathf.Sin(TAU * 0.125f * t);
            float s = 0.22f * Mathf.Sin(TAU * 55f * t) + 0.16f * Mathf.Sin(TAU * 55.125f * t)
                    + 0.10f * Mathf.Sin(TAU * 82.5f * t) + 0.06f * Mathf.Sin(TAU * 110.25f * t) + 0.03f * Mathf.Sin(TAU * 165f * t);
            return s * swell;
        });
        // Wind: low-passed noise with a crossfaded loop point.
        int len = 6 * SR, N = 8000; float[] g = new float[len + N]; float lp = 0f; System.Random r = new System.Random(7);
        for (int i = 0; i < g.Length; i++) { float n = (float)(r.NextDouble() * 2 - 1); lp += (n - lp) * 0.04f; g[i] = lp * 3.2f; }
        float[] w = new float[len];
        for (int i = 0; i < len; i++) w[i] = i < N ? Mathf.Lerp(g[len + i], g[i], (float)i / N) : g[i];
        for (int i = 0; i < len; i++) w[i] *= 0.55f + 0.45f * Mathf.Sin(TAU * (1f / 6f) * i / SR);
        AudioClip wind = AudioClip.Create("wind", len, 1, SR, false); wind.SetData(w, 0);

        clickClip = Make("click", 0.35f, (t, i) => (Mathf.Sin(TAU * Mathf.Lerp(260f, 70f, t * 3f) * t) * 0.6f + 0.25f * Mathf.Sin(TAU * 900f * t)) * Mathf.Exp(-t * 13f));
        hoverClip = Make("hover", 0.09f, (t, i) => Mathf.Sin(TAU * 720f * t) * Mathf.Exp(-t * 38f) * 0.4f);
        goClip = Make("go", 0.7f, (t, i) => (Mathf.Sin(TAU * 440f * t) + 0.5f * Mathf.Sin(TAU * 880f * t)) * Mathf.Exp(-t * 6f) * 0.5f);
        float ph = 0f, lpn = 0f; System.Random rr = new System.Random(3);
        rumbleClip = Make("rumble", 3.2f, (t, i) =>
        {
            ph += TAU * (75f * Mathf.Exp(-t * 0.7f)) / SR;
            lpn += ((float)(rr.NextDouble() * 2 - 1) - lpn) * 0.03f;
            float env = t < 2f ? t / 2f : Mathf.Exp(-(t - 2f) * 4f);
            return (Mathf.Sin(ph) * 0.7f + lpn * 3f) * env;
        });

        musicSrc = NewSrc(drone, true); windSrc = NewSrc(wind, true); sfxSrc = gameObject.AddComponent<AudioSource>(); sfxSrc.playOnAwake = false;
        if (soundtrack == null) soundtrack = Resources.Load<AudioClip>("menu_music");
        if (soundtrack != null) trackSrc = NewSrc(soundtrack, true);
        ApplyVolumes();
    }
    AudioSource NewSrc(AudioClip c, bool loop) { AudioSource a = gameObject.AddComponent<AudioSource>(); a.clip = c; a.loop = loop; a.playOnAwake = false; a.Play(); return a; }
    void ApplyVolumes()
    {
        float bed = trackSrc != null ? 0.25f : 1f;   // generated drone and wind sit quietly under a real soundtrack
        musicSrc.volume = musicVol * 0.6f * bed; windSrc.volume = musicVol * 0.5f * bed;
        if (trackSrc != null) trackSrc.volume = musicVol * 0.9f;
    }
    void Sfx(AudioClip c, float v = 1f) { sfxSrc.PlayOneShot(c, sfxVol * v); }

    // ---------- Art helpers ----------
    Sprite ToSprite(Texture2D t) { t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Bilinear; t.Apply(); return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f); }
    Sprite Gradient(params Color[] bottomToTop)
    {
        Texture2D t = new Texture2D(1, 256); int n = bottomToTop.Length - 1;
        for (int y = 0; y < 256; y++) { float f = y / 255f * n; int a = Mathf.Min((int)f, n - 1); t.SetPixel(0, y, Color.Lerp(bottomToTop[a], bottomToTop[a + 1], f - a)); }
        return ToSprite(t);
    }
    Sprite SunSprite()
    {
        int s = 256; Texture2D t = new Texture2D(s, s); Color core = new Color(1f, 0.96f, 0.8f, 1f), glow = new Color(1f, 0.6f, 0.2f, 1f);
        for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
        {
            float d = Vector2.Distance(new Vector2(x, y), new Vector2(s / 2f, s / 2f)) / (s / 2f);
            if (d < 0.3f) t.SetPixel(x, y, Color.Lerp(core, new Color(1f, 0.85f, 0.5f, 1f), d / 0.3f * 0.4f));
            else { float a = Mathf.Pow(Mathf.Clamp01(1f - d), 2.2f); t.SetPixel(x, y, new Color(glow.r, glow.g, glow.b, a)); }
        }
        return ToSprite(t);
    }
    Sprite DuneSprite(Color c, float seed, float baseH, float amp)
    {
        int w = 1024, h = 256; Texture2D t = new Texture2D(w, h); Color rim = Color.Lerp(c, Cream, 0.35f), clear = new Color(0, 0, 0, 0);
        for (int x = 0; x < w; x++)
        {
            float hg = baseH + amp * (Mathf.Sin(x * 0.006f + seed) * 0.6f + Mathf.Sin(x * 0.017f + seed * 2f) * 0.25f + Mathf.Sin(x * 0.0021f + seed * 3f) * 0.4f);
            int top = Mathf.Clamp((int)(hg * h), 4, h - 1);
            for (int y = 0; y < h; y++) t.SetPixel(x, y, y > top ? clear : (y > top - 4 ? rim : Color.Lerp(c, new Color(c.r * 0.7f, c.g * 0.7f, c.b * 0.7f, 1f), 1f - (float)y / top)));
        }
        return ToSprite(t);
    }
    Sprite VignetteSprite()
    {
        int s = 128; Texture2D t = new Texture2D(s, s);
        for (int y = 0; y < s; y++) for (int x = 0; x < s; x++) { float d = Vector2.Distance(new Vector2(x, y), new Vector2(s / 2f, s / 2f)) / (s / 2f); t.SetPixel(x, y, new Color(0.08f, 0.03f, 0.01f, Mathf.Clamp01((d - 0.45f) * 1.4f) * 0.85f)); }
        return ToSprite(t);
    }
    Sprite StreakSprite()
    {
        Texture2D t = new Texture2D(64, 2);
        for (int x = 0; x < 64; x++) for (int y = 0; y < 2; y++) t.SetPixel(x, y, new Color(1f, 0.85f, 0.6f, (float)x / 63f));
        return ToSprite(t);
    }

    // ---------- UI helpers ----------
    RectTransform NewRect(string n, Transform p, Vector2 size, Vector2 pos)
    {
        GameObject g = new GameObject(n, typeof(RectTransform)); g.transform.SetParent(p, false);
        RectTransform r = g.GetComponent<RectTransform>(); r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f); r.sizeDelta = size; r.anchoredPosition = pos; return r;
    }
    void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
    Image Img(Transform p, string n, Sprite s, Color c, Vector2 size, Vector2 pos) { RectTransform r = NewRect(n, p, size, pos); Image i = r.gameObject.AddComponent<Image>(); i.sprite = s; i.color = c; i.raycastTarget = false; return i; }
    Text Txt(Transform p, string s, int size, Color c, TextAnchor a, Vector2 sz, Vector2 pos, FontStyle st = FontStyle.Bold)
    {
        RectTransform r = NewRect("Text", p, sz, pos); Text t = r.gameObject.AddComponent<Text>();
        t.font = font; t.text = s; t.fontSize = size; t.color = c; t.alignment = a; t.fontStyle = st; t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; return t;
    }
    Btn MakeBtn(Transform p, string label, Vector2 size, Vector2 pos, int fs, GameObject panel, Action click, bool primary = false)
    {
        Btn b = new Btn(); b.rt = NewRect("Btn " + label, p, size, pos); b.panel = panel; b.click = click;
        b.baseCol = primary ? Ember : new Color(Night.r, Night.g, Night.b, 0.65f); b.baseTxt = primary ? Night : Sand;
        b.bg = b.rt.gameObject.AddComponent<Image>(); b.bg.color = b.baseCol;
        Image bar = Img(b.rt, "bar", null, Ochre, new Vector2(6, size.y), new Vector2(-size.x / 2f + 3f, 0));
        b.mark = b.rt.gameObject.AddComponent<Outline>(); b.mark.effectColor = Spice; b.mark.effectDistance = new Vector2(5, 5); b.mark.enabled = false;
        if (label.Length > 0) b.txt = Txt(b.rt, label, fs, b.baseTxt, TextAnchor.MiddleCenter, size, Vector2.zero);
        buttons.Add(b); if (panel == null) mainButtons.Add(b); return b;
    }
    GameObject MakePanel(string title)
    {
        GameObject p = new GameObject("Panel " + title, typeof(RectTransform)); p.transform.SetParent(root, false); Stretch(p.GetComponent<RectTransform>());
        Image dim = p.AddComponent<Image>(); dim.color = new Color(0.06f, 0.02f, 0.01f, 0.82f);
        Img(p.transform, "edge", null, Ochre, new Vector2(1048, 688), Vector2.zero);
        Img(p.transform, "box", null, new Color32(38, 20, 10, 255), new Vector2(1040, 680), Vector2.zero);
        Txt(p.transform, title, 54, Cream, TextAnchor.MiddleCenter, new Vector2(900, 80), new Vector2(0, 270));
        MakeBtn(p.transform, "BACK", new Vector2(260, 64), new Vector2(0, -280), 30, p, () => ClosePanel());
        p.SetActive(false); return p;
    }
    void OpenPanel(GameObject p) { openPanel = p; p.SetActive(true); Sfx(clickClip); }
    void ClosePanel() { if (openPanel != null) openPanel.SetActive(false); openPanel = null; Sfx(clickClip); }

    // ---------- Build screen ----------
    void BuildUI()
    {
        GameObject cg = new GameObject("DuneCanvas"); cg.transform.SetParent(transform, false);
        Canvas cv = cg.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler cs = cg.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = 0.5f;
        root = NewRect("Root", cg.transform, Vector2.zero, Vector2.zero); Stretch(root);

        Image sky = root.gameObject.AddComponent<Image>(); sky.sprite = Gradient(new Color32(247, 190, 90, 255), new Color32(222, 112, 32, 255), new Color32(122, 46, 18, 255), new Color32(36, 14, 8, 255)); sky.raycastTarget = false;
        sun = Img(root, "Sun", SunSprite(), Color.white, new Vector2(1250, 1250), new Vector2(0, 150));
        Color[] dc = { new Color32(190, 90, 30, 255), new Color32(138, 59, 18, 255), new Color32(58, 26, 11, 255) };
        float[] bh = { 0.55f, 0.42f, 0.3f }; float[] hh = { 520, 440, 360 };
        for (int i = 0; i < 3; i++)
        {
            Image d = Img(root, "Dune" + i, DuneSprite(dc[i], i * 2.3f + 1f, bh[i], 0.16f), Color.white, new Vector2(2300, hh[i]), Vector2.zero);
            d.rectTransform.anchorMin = d.rectTransform.anchorMax = new Vector2(0.5f, 0f); d.rectTransform.pivot = new Vector2(0.5f, 0f); d.rectTransform.anchoredPosition = Vector2.zero; dunes[i] = d.rectTransform;
        }
        sandRoot = new GameObject("Sand", typeof(RectTransform)); sandRoot.transform.SetParent(root, false); Stretch(sandRoot.GetComponent<RectTransform>());
        Sprite ss = StreakSprite(); streaks = new RectTransform[160]; streakV = new float[160];
        for (int i = 0; i < streaks.Length; i++)
        {
            Image s = Img(sandRoot.transform, "s", ss, new Color(1, 1, 1, UnityEngine.Random.Range(0.1f, 0.5f)), new Vector2(UnityEngine.Random.Range(30, 140), 2), Vector2.zero);
            streaks[i] = s.rectTransform; streaks[i].anchorMin = streaks[i].anchorMax = Vector2.zero; streakV[i] = UnityEngine.Random.Range(300, 1400);
            streaks[i].anchoredPosition = new Vector2(UnityEngine.Random.Range(0, 1920), UnityEngine.Random.Range(0, 1080));
        }
        Image vg = Img(root, "Vignette", VignetteSprite(), Color.white, Vector2.zero, Vector2.zero); Stretch(vg.rectTransform);

        tagText = Txt(root, tagline, 30, new Color32(255, 225, 168, 255), TextAnchor.MiddleCenter, new Vector2(1400, 50), new Vector2(0, 360));
        titleText = Txt(root, gameTitle, 96, Cream, TextAnchor.MiddleCenter, new Vector2(1800, 160), new Vector2(0, 250));
        Outline ol = titleText.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0.9f, 0.4f, 0.1f, 0.8f); ol.effectDistance = new Vector2(3, -3);
        Shadow sh = tagText.gameObject.AddComponent<Shadow>(); sh.effectColor = Color.black; sh.effectDistance = new Vector2(2, -2);

        MakeBtn(root, "P L A Y", new Vector2(520, 100), new Vector2(0, 80), 54, null, () => { if (!busy) StartCoroutine(PlaySeq()); }, true);
        MakeBtn(root, "MODES", new Vector2(420, 70), new Vector2(0, -35), 34, null, () => OpenPanel(modesPanel));
        MakeBtn(root, "SETTINGS", new Vector2(420, 70), new Vector2(0, -120), 34, null, () => OpenPanel(settingsPanel));
        MakeBtn(root, "CONTROLS", new Vector2(420, 70), new Vector2(0, -205), 34, null, () => OpenPanel(controlsPanel));
        MakeBtn(root, "EXIT", new Vector2(420, 70), new Vector2(0, -290), 34, null, () => { Application.Quit(); });

        BuildModes(); BuildSettings(); BuildControls();

        playOverlay = Img(root, "PlayOverlay", null, Color.black, Vector2.zero, Vector2.zero); Stretch(playOverlay.rectTransform); playOverlay.color = new Color(0, 0, 0, 0); playOverlay.gameObject.SetActive(false);
        playOverlayText = Txt(playOverlay.transform, "", 110, new Color32(255, 213, 138, 255), TextAnchor.MiddleCenter, new Vector2(1700, 300), Vector2.zero);
        fade = Img(root, "Fade", null, Color.black, Vector2.zero, Vector2.zero); Stretch(fade.rectTransform);
    }

    void BuildModes()
    {
        modesPanel = MakePanel("CHOOSE YOUR CROSSING");
        string[,] m = { { "LEAP", "Normal pace. Jump the ridges with Space.", "1" }, { "COMPRESS", "A tighter, faster stream. Little room for error.", "1.25" }, { "DRIFT", "A slow crossing. Time to read the dunes.", "0.65" }, { "THRILL", "Full speed. The sun shows no mercy.", "1.6" } };
        for (int i = 0; i < 4; i++)
        {
            Mode md = new Mode(); md.name = m[i, 0]; md.desc = m[i, 1]; md.speed = float.Parse(m[i, 2], System.Globalization.CultureInfo.InvariantCulture);
            Vector2 pos = new Vector2(i % 2 == 0 ? -250 : 250, i < 2 ? 100 : -70);
            md.btn = MakeBtn(modesPanel.transform, "", new Vector2(470, 150), pos, 30, modesPanel, null);
            Mode cap = md; md.btn.click = () => { SelectMode(cap.name, true); };
            Txt(md.btn.rt, md.name, 44, Cream, TextAnchor.UpperLeft, new Vector2(430, 60), new Vector2(10, 38));
            Txt(md.btn.rt, md.desc, 26, Sand, TextAnchor.UpperLeft, new Vector2(430, 80), new Vector2(10, -22), FontStyle.Normal);
            modes.Add(md);
        }
    }
    void SelectMode(string n, bool sfx)
    {
        foreach (Mode md in modes)
        {
            bool on = string.Equals(md.name, n, StringComparison.OrdinalIgnoreCase); md.btn.mark.enabled = on;
            if (on) GameMode.Set(char.ToUpper(md.name[0]) + md.name.Substring(1).ToLower(), md.speed);
        }
        if (sfx) { Sfx(clickClip); StartCoroutine(Shake(0.35f, 10f)); }
    }

    void BuildSettings()
    {
        settingsPanel = MakePanel("SETTINGS");
        MakeSlider(settingsPanel, "MUSIC", new Vector2(0, 150), musicVol, v => { musicVol = v; ApplyVolumes(); PlayerPrefs.SetFloat("dune_music", v); });
        MakeSlider(settingsPanel, "EFFECTS", new Vector2(0, 50), sfxVol, v => { sfxVol = v; PlayerPrefs.SetFloat("dune_sfx", v); });
        MakeToggle(settingsPanel, "DRIFTING SAND", new Vector2(0, -60), sandOn, v => { sandOn = v; sandRoot.SetActive(v); PlayerPrefs.SetInt("dune_sand", v ? 1 : 0); });
        MakeToggle(settingsPanel, "SCREEN SHAKE", new Vector2(0, -150), shakeOn, v => { shakeOn = v; PlayerPrefs.SetInt("dune_shake", v ? 1 : 0); });
        sandRoot.SetActive(sandOn);
    }
    void MakeSlider(GameObject panel, string label, Vector2 pos, float init, Action<float> set)
    {
        Sld s = new Sld(); s.panel = panel; s.set = set; s.v = init;
        Txt(panel.transform, label, 34, Sand, TextAnchor.MiddleLeft, new Vector2(300, 50), pos + new Vector2(-330, 0));
        s.rt = NewRect("track", panel.transform, new Vector2(420, 20), pos + new Vector2(60, 0)); s.rt.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.6f);
        s.fill = NewRect("fill", s.rt, Vector2.zero, Vector2.zero); s.fill.anchorMin = Vector2.zero; s.fill.anchorMax = new Vector2(init, 1); s.fill.offsetMin = s.fill.offsetMax = Vector2.zero; s.fill.gameObject.AddComponent<Image>().color = Ember;
        s.val = Txt(panel.transform, Mathf.RoundToInt(init * 100) + "%", 30, Cream, TextAnchor.MiddleLeft, new Vector2(120, 50), pos + new Vector2(310, 0));
        sliders.Add(s);
    }
    void MakeToggle(GameObject panel, string label, Vector2 pos, bool init, Action<bool> set)
    {
        Btn b = MakeBtn(panel.transform, "", new Vector2(640, 70), pos, 30, panel, null);
        Text l = Txt(b.rt, label, 32, Sand, TextAnchor.MiddleLeft, new Vector2(400, 60), new Vector2(-90, 0));
        Text v = Txt(b.rt, init ? "ON" : "OFF", 32, init ? Spice : Ochre, TextAnchor.MiddleRight, new Vector2(160, 60), new Vector2(230, 0));
        bool state = init;
        b.click = () => { state = !state; v.text = state ? "ON" : "OFF"; v.color = state ? Spice : Ochre; set(state); Sfx(clickClip); };
    }

    void BuildControls()
    {
        controlsPanel = MakePanel("CONTROLS");
        string[,] k = { { "Jump", "SPACE" }, { "Slow the stream", "LEFT SHIFT" }, { "Fly up / down", "W / S   or   UP / DOWN" }, { "Turn into mist", "M" }, { "Erode a clay wall", "E (hold)" }, { "Back to menu", "ESC" } };
        for (int i = 0; i < 6; i++)
        {
            float y = 170 - i * 78;
            Img(controlsPanel.transform, "line", null, new Color(Ochre.r, Ochre.g, Ochre.b, 0.35f), new Vector2(880, 2), new Vector2(0, y - 36));
            Txt(controlsPanel.transform, k[i, 0], 34, Sand, TextAnchor.MiddleLeft, new Vector2(420, 60), new Vector2(-230, y));
            Txt(controlsPanel.transform, k[i, 1], 32, Spice, TextAnchor.MiddleRight, new Vector2(420, 60), new Vector2(230, y));
        }
    }

    // ---------- Play sequence ----------
    IEnumerator PlaySeq()
    {
        busy = true; Sfx(rumbleClip, 1.2f); StartCoroutine(Shake(2.6f, 24f));
        playOverlay.gameObject.SetActive(true); playOverlayText.text = "";
        for (float t = 0; t < 1f; t += Time.deltaTime) { playOverlay.color = new Color(0, 0, 0, t); if (trackSrc != null) trackSrc.volume = musicVol * 0.9f * (1f - t); yield return null; }
        playOverlay.color = Color.black;
        string[] steps = { "THE SAND IS MOVING", "MODE: " + GameMode.Name.ToUpper(), "3", "2", "1", "GO" };
        for (int i = 0; i < steps.Length; i++)
        {
            playOverlayText.text = steps[i]; playOverlayText.fontSize = i < 2 ? 80 : 190;
            if (i >= 2) Sfx(i == 5 ? goClip : clickClip);
            for (float t = 0; t < (i < 2 ? 1.1f : 0.8f); t += Time.deltaTime) { playOverlayText.rectTransform.localScale = Vector3.one * (1.25f - 0.25f * Mathf.Clamp01(t * 4f)); yield return null; }
        }
        SceneManager.LoadScene(gameScene);
    }
    IEnumerator Shake(float dur, float amp)
    {
        if (!shakeOn) yield break;
        for (float t = 0; t < dur; t += Time.deltaTime) { root.anchoredPosition = UnityEngine.Random.insideUnitCircle * amp * (1f - t / dur); yield return null; }
        root.anchoredPosition = Vector2.zero;
    }

    // ---------- Per-frame ----------
    bool Active(Btn b) { return b.panel == openPanel; }
    void Update()
    {
        float dt = Time.unscaledDeltaTime; t0 += dt;
        if (fade != null && fade.color.a > 0f) fade.color = new Color(0, 0, 0, Mathf.Max(0, 1f - t0 / 1.6f)); else if (fade != null) { Destroy(fade.gameObject); fade = null; }
        float pulse = 1f + 0.05f * Mathf.Sin(t0 * 1.1f); sun.rectTransform.localScale = new Vector3(pulse, pulse, 1f);
        for (int i = 0; i < 3; i++) dunes[i].anchoredPosition = new Vector2(Mathf.Sin(t0 * duneSpd[i] * 0.5f) * duneAmp[i], 0);
        titleText.rectTransform.anchoredPosition = new Vector2(0, 250 + Mathf.Sin(t0 * 0.8f) * 5f);
        if (sandOn) { float W = root.rect.width, H = root.rect.height; for (int i = 0; i < streaks.Length; i++) { Vector2 p = streaks[i].anchoredPosition; p.x += streakV[i] * dt; p.y -= streakV[i] * 0.1f * dt; if (p.x > W + 150) { p.x = -150; p.y = UnityEngine.Random.Range(0, H); } streaks[i].anchoredPosition = p; } }
        if (busy) return;

        Keyboard kb = Keyboard.current; Mouse ms = Mouse.current;
        Btn prev = hovered; hovered = null;
        if (ms != null)
        {
            Vector2 mp = ms.position.ReadValue();
            foreach (Btn b in buttons) if (Active(b) && RectTransformUtility.RectangleContainsScreenPoint(b.rt, mp, null)) hovered = b;
            if (hovered != null && hovered != prev) { Sfx(hoverClip); if (hovered.panel == null) sel = mainButtons.IndexOf(hovered); }
            if (ms.leftButton.wasPressedThisFrame && hovered != null && hovered.click != null) hovered.click();
            HandleSliders(ms, mp);
        }
        if (kb != null)
        {
            if (kb.escapeKey.wasPressedThisFrame && openPanel != null) ClosePanel();
            if (openPanel == null)
            {
                if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) { sel = (sel + 1) % mainButtons.Count; Sfx(hoverClip); }
                if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) { sel = (sel + mainButtons.Count - 1) % mainButtons.Count; Sfx(hoverClip); }
                if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) mainButtons[sel].click();
            }
        }
        foreach (Btn b in buttons)
        {
            bool on = Active(b) && (b == hovered || (openPanel == null && b.panel == null && mainButtons[sel] == b));
            Color target = on ? Ochre : b.baseCol; Color tt = on ? Night : b.baseTxt;
            b.bg.color = Color.Lerp(b.bg.color, target, dt * 14f); if (b.txt != null) b.txt.color = Color.Lerp(b.txt.color, tt, dt * 14f);
            b.scale = Mathf.Lerp(b.scale, on ? 1.06f : 1f, dt * 14f); b.rt.localScale = Vector3.one * b.scale;
        }
    }
    void HandleSliders(Mouse ms, Vector2 mp)
    {
        if (!ms.leftButton.isPressed) { dragging = null; return; }
        if (ms.leftButton.wasPressedThisFrame) foreach (Sld s in sliders) if (s.panel == openPanel) { Rect r = ScreenRect(s.rt); r.yMin -= 20; r.yMax += 20; if (r.Contains(mp)) dragging = s; }
        if (dragging == null) return;
        Rect rr = ScreenRect(dragging.rt); float v = Mathf.Clamp01((mp.x - rr.xMin) / rr.width);
        dragging.v = v; dragging.fill.anchorMax = new Vector2(v, 1); dragging.val.text = Mathf.RoundToInt(v * 100) + "%"; dragging.set(v);
    }
    Rect ScreenRect(RectTransform rt) { Vector3[] c = new Vector3[4]; rt.GetWorldCorners(c); return new Rect(c[0].x, c[0].y, c[2].x - c[0].x, c[2].y - c[0].y); }
}
