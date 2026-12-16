using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Lives in the game scene. Restyles the existing HUD and game-over screen in the Dune look,
// adds a warm heat tint, vignette and blowing sand over the game, and Esc returns to the menu.
public class DuneInGame : MonoBehaviour
{
    static readonly Color Sand = new Color32(236, 210, 156, 255);
    static readonly Color Cream = new Color32(255, 241, 207, 255);
    static readonly Color Ochre = new Color32(201, 132, 58, 255);
    static readonly Color Ember = new Color32(226, 85, 43, 255);
    static readonly Color Night = new Color32(27, 15, 8, 255);
    static readonly Color Spice = new Color32(88, 195, 240, 255);

    RectTransform[] streaks; float[] speed;

    // Finds objects in this scene, including inactive ones (the game-over screen starts hidden).
    static List<T> InScene<T>() where T : Object
    {
        List<T> list = new List<T>();
        foreach (T o in Resources.FindObjectsOfTypeAll<T>())
        {
            Component c = o as Component;
            if (c != null && c.gameObject.scene.IsValid() && c.gameObject.scene.name == SceneManager.GetActiveScene().name) list.Add(o);
        }
        return list;
    }

    void Start()
    {
        StyleText(); FixLayout(); StyleBars(); StyleGameOver(); BuildOverlay();
    }

    void StyleText()
    {
        foreach (TMP_Text t in InScene<TMP_Text>())
        {
            bool onButton = t.GetComponentInParent<Button>() != null;
            t.color = Cream;
            t.enableWordWrapping = false;
            t.overflowMode = TextOverflowModes.Overflow;
            t.outlineColor = onButton ? (Color32)Night : new Color32(138, 59, 18, 255);
            t.outlineWidth = 0.15f;
        }
        foreach (Text t in InScene<Text>()) { t.color = Cream; Outline o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color32(138, 59, 18, 255); }
    }

    // The original labels are narrow boxes, so "High Score:" wrapped onto the number, and the
    // top-right score numbers sat under the two bars. Re-space them (numbers are children of the labels).
    void FixLayout()
    {
        foreach (TMP_Text t in InScene<TMP_Text>())
        {
            string s = t.text.Trim(); RectTransform r = t.rectTransform; Vector2 p = r.anchoredPosition;
            if (s == "Score" || s == "High Score:")
            {
                r.sizeDelta = new Vector2(s == "Score" ? 200f : 270f, r.sizeDelta.y);
                r.anchoredPosition = new Vector2(s == "Score" ? -130f : 100f, p.y);
                CenterNumbers(t);
            }
            else if (s == "Score:" || s == "HiScore:")
            {
                r.sizeDelta = new Vector2(120f, r.sizeDelta.y);
                r.anchoredPosition = new Vector2(p.x - 120f, p.y);
                foreach (TMP_Text n in t.GetComponentsInChildren<TMP_Text>(true))
                    if (n != t) { n.rectTransform.anchoredPosition = new Vector2(n.rectTransform.anchoredPosition.x + 35f, n.rectTransform.anchoredPosition.y); n.enableWordWrapping = false; }
            }
        }
    }
    void CenterNumbers(TMP_Text label)
    {
        foreach (TMP_Text n in label.GetComponentsInChildren<TMP_Text>(true))
            if (n != label) { n.rectTransform.anchoredPosition = new Vector2(0f, n.rectTransform.anchoredPosition.y); n.enableWordWrapping = false; }
    }

    void StyleBars()
    {
        MetaballManager mm = FindObjectOfType<MetaballManager>();
        WaterHealth wh = FindObjectOfType<WaterHealth>();
        if (mm != null) { StyleSlider(mm.waterMeter, Spice); StyleSlider(mm.waterInfluencingAbilityMeter, Ember); }
        if (wh != null) StyleSlider(wh.waterBar, Spice);
    }

    void StyleSlider(Slider s, Color fill)
    {
        if (s == null) return;
        foreach (Image img in s.GetComponentsInChildren<Image>(true))
        {
            if (s.fillRect != null && img.gameObject == s.fillRect.gameObject) { img.sprite = null; img.color = fill; }
            else if (img.gameObject.name.Contains("Background"))
            {
                img.sprite = null; img.color = new Color(Night.r, Night.g, Night.b, 0.8f);
                Outline o = img.gameObject.AddComponent<Outline>(); o.effectColor = Ochre; o.effectDistance = new Vector2(2, 2);
            }
        }
    }

    void StyleGameOver()
    {
        foreach (Image img in InScene<Image>())
        {
            if (img.gameObject.name.Contains("Black Screen")) img.color = new Color(0.1f, 0.04f, 0.015f, img.color.a);
        }
        foreach (Button b in InScene<Button>())
        {
            Image img = b.GetComponent<Image>();
            if (img == null) continue;
            img.sprite = null; img.color = Color.white;
            ColorBlock cb = b.colors; cb.normalColor = new Color(Night.r, Night.g, Night.b, 0.85f); cb.highlightedColor = Ochre; cb.pressedColor = Ember; cb.selectedColor = Ochre; cb.fadeDuration = 0.08f; b.colors = cb;
            Outline o = b.gameObject.AddComponent<Outline>(); o.effectColor = Ochre; o.effectDistance = new Vector2(2, 2);
        }
    }

    void BuildOverlay()
    {
        GameObject g = new GameObject("Dune Overlay"); g.transform.SetParent(transform, false);
        Canvas cv = g.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = -5;
        RectTransform root = g.GetComponent<RectTransform>();
        Image tint = Make(root, "Tint", null, new Color(1f, 0.55f, 0.2f, 0.09f)); Stretch(tint.rectTransform);
        Image vig = Make(root, "Vignette", Vignette(), Color.white); Stretch(vig.rectTransform);
        Sprite ss = Streak(); streaks = new RectTransform[70]; speed = new float[70];
        for (int i = 0; i < streaks.Length; i++)
        {
            Image s = Make(root, "s", ss, new Color(1, 1, 1, Random.Range(0.08f, 0.35f)));
            RectTransform r = s.rectTransform; r.anchorMin = r.anchorMax = Vector2.zero; r.sizeDelta = new Vector2(Random.Range(30, 120), 2);
            r.anchoredPosition = new Vector2(Random.Range(0, Screen.width), Random.Range(0, Screen.height)); streaks[i] = r; speed[i] = Random.Range(250, 1100);
        }
    }

    Image Make(Transform p, string n, Sprite sp, Color c)
    {
        GameObject o = new GameObject(n, typeof(RectTransform)); o.transform.SetParent(p, false);
        Image i = o.AddComponent<Image>(); i.sprite = sp; i.color = c; i.raycastTarget = false; return i;
    }
    void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
    Sprite Finish(Texture2D t) { t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Bilinear; t.Apply(); return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f); }
    Sprite Vignette()
    {
        int s = 128; Texture2D t = new Texture2D(s, s);
        for (int y = 0; y < s; y++) for (int x = 0; x < s; x++) { float d = Vector2.Distance(new Vector2(x, y), new Vector2(s / 2f, s / 2f)) / (s / 2f); t.SetPixel(x, y, new Color(0.08f, 0.03f, 0.01f, Mathf.Clamp01((d - 0.55f) * 1.2f) * 0.7f)); }
        return Finish(t);
    }
    Sprite Streak()
    {
        Texture2D t = new Texture2D(64, 2);
        for (int x = 0; x < 64; x++) for (int y = 0; y < 2; y++) t.SetPixel(x, y, new Color(1f, 0.85f, 0.6f, (float)x / 63f));
        return Finish(t);
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (streaks != null)
            for (int i = 0; i < streaks.Length; i++)
            {
                Vector2 p = streaks[i].anchoredPosition; p.x += speed[i] * dt; p.y -= speed[i] * 0.1f * dt;
                if (p.x > Screen.width + 150) { p.x = -150; p.y = Random.Range(0, Screen.height); }
                streaks[i].anchoredPosition = p;
            }
        Keyboard kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame) { Time.timeScale = 1f; SceneManager.LoadScene("DuneMenu"); }
    }
}
