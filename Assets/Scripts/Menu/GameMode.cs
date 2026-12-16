using UnityEngine;
using UnityEngine.SceneManagement;

// Remembers the mode picked in the menu and applies it when the game scene loads.
public static class GameMode
{
    public static string Name = "Leap";
    public static float SpeedMultiplier = 1f;

    public static void Set(string name, float speedMultiplier)
    {
        Name = name;
        SpeedMultiplier = speedMultiplier;
        PlayerPrefs.SetString("dune_mode", name);
        PlayerPrefs.SetFloat("dune_mode_speed", speedMultiplier);
        PlayerPrefs.Save();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        Name = PlayerPrefs.GetString("dune_mode", "Leap");
        SpeedMultiplier = PlayerPrefs.GetFloat("dune_mode_speed", 1f);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // sceneLoaded runs after Awake but before Start, so TransformMovement.Start picks up the new values.
    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "Main")
            return;
        new GameObject("Dune World").AddComponent<DuneWorld>();
        new GameObject("Dune In-Game").AddComponent<DuneInGame>();
        if (Mathf.Approximately(SpeedMultiplier, 1f))
            return;
        foreach (TransformMovement t in Object.FindObjectsOfType<TransformMovement>())
        {
            t.initialMovement *= SpeedMultiplier;
            t.movement *= SpeedMultiplier;
            t.accelerationPerSecond *= SpeedMultiplier;
        }
    }
}

