#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Menu: Will of Water > Create ClayWall Prefab. Builds Assets/Prefabs/ClayWall.prefab in one click.
public static class WillOfWaterTools
{
    [MenuItem("Will of Water/Create ClayWall Prefab")]
    static void CreateClayWallPrefab()
    {
        GameObject go = new GameObject("ClayWall");
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        sr.color = new Color(0.72f, 0.45f, 0.25f);
        sr.sortingOrder = 5;

        // Make the wall about 1.5 wide and 4 high in world units
        Vector2 size = sr.sprite.bounds.size;
        go.transform.localScale = new Vector3(1.5f / size.x, 4f / size.y, 1f);

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = size;
        go.AddComponent<ClayWall>();
        go.layer = 0;   // Default

        string path = "Assets/Prefabs/ClayWall.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);
        Debug.Log("ClayWall prefab created at " + path);
    }
}
#endif
