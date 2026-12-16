#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

// Menu: Will of Water > Create Hazard Prefabs. Builds HotRock, ThornCrack, SandSlide and SunZone in Assets/Prefabs.
public static class WillOfWaterHazardTools
{
    [MenuItem("Will of Water/Create Hazard Prefabs")]
    static void CreateHazardPrefabs()
    {
        Make("HotRock",    new Color(0.85f, 0.25f, 0.10f, 1f),  new Vector2(1.2f, 1.2f),  6, typeof(HotRock));
        Make("ThornCrack", new Color(0.25f, 0.20f, 0.05f, 1f),  new Vector2(2.5f, 0.6f),  6, typeof(ThornCrack));
        Make("SandSlide",  new Color(0.93f, 0.80f, 0.45f, 1f),  new Vector2(6f, 0.8f),    6, typeof(SandSlide));
        Make("SunZone",    new Color(1.00f, 0.90f, 0.20f, 0.22f), new Vector2(14f, 8f),   4, typeof(SunZone));
        AssetDatabase.Refresh();
        Debug.Log("Hazard prefabs created in Assets/Prefabs");
    }

    static void Make(string name, Color color, Vector2 worldSize, int sortingOrder, Type script)
    {
        GameObject go = new GameObject(name);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        sr.color = color;
        sr.sortingOrder = sortingOrder;

        Vector2 size = sr.sprite.bounds.size;
        go.transform.localScale = new Vector3(worldSize.x / size.x, worldSize.y / size.y, 1f);

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = size;
        box.isTrigger = true;
        go.AddComponent(script);
        go.layer = 0;   // Default

        PrefabUtility.SaveAsPrefabAsset(go, "Assets/Prefabs/" + name + ".prefab");
        UnityEngine.Object.DestroyImmediate(go);
    }
}
#endif
