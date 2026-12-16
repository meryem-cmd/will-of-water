using UnityEngine;
using UnityEngine.UI;

public class WaterHealth : MonoBehaviour
{
    public Slider waterBar;
    public float water = 100f;
    private int maxDrops = 0;

    void Update()
    {
        int current = MetaballManager.GetMetaballs().Count;   // abhi kitne droplets
        if (current > maxDrops)
            maxDrops = current;                               // yahi 100% hai
        if (maxDrops == 0)
            return;                                           // abhi paani paida nahi hua
        water = 100f * current / maxDrops;                    // percent
        waterBar.value = water;                               // bar par dikhao
    }
}