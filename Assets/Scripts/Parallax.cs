using UnityEngine;

public class Parallax : MonoBehaviour
{
    public float factor = 0.5f;
    public float width = 24f;

    private Transform cam;
    private float camStartX;
    private float startOffset;
    private float y;

    void Start()
    {
        cam = Camera.main.transform;
        camStartX = cam.position.x;
        startOffset = transform.position.x - cam.position.x;
        y = transform.position.y;
    }

    void LateUpdate()
    {
        float moved = cam.position.x - camStartX;
        float rel = Mathf.Repeat(startOffset - moved * (1f - factor) + width / 2f, width) - width / 2f;
        transform.position = new Vector3(cam.position.x + rel, y, transform.position.z);
    }
}