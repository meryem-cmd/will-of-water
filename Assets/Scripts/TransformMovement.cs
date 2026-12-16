using UnityEngine;

public class TransformMovement : MonoBehaviour
{
    public Vector3 initialMovement = new Vector2(3.5f, 0f);
    public Vector3 incrementPerFrame = new Vector2(0.05f, 0f);
    public Vector3 movement = new Vector2(5f, 0f);
    private Vector3 _movement;

    // The speed right now (the water follows this)
    public float CurrentSpeed { get { return _movement.x; } }
    public float stopTime = -1;
    public float startTime = 0;

    // FIX: speed gained per second while moving from initialMovement towards movement.
    // (The old code used incrementPerFrame inside a condition that was never true, so the speed never changed.)
    public float accelerationPerSecond = 0.05f;

    void Start()
    {
        _movement = initialMovement;
        Stop();
        Invoke("StartMovement", startTime);
        if (stopTime <= 0)
            return;
        Invoke("Stop", stopTime + startTime);
    }

    void StartMovement()
    {
        enabled = true;
    }

    void Stop()
    {
        enabled = false;
    }

    // Update is called once per frame
    void Update()
    {
        // FIX: slowly move the current speed from initialMovement up to movement
        _movement.x = Mathf.MoveTowards(_movement.x, movement.x, accelerationPerSecond * Time.deltaTime);
        _movement.y = Mathf.MoveTowards(_movement.y, movement.y, accelerationPerSecond * Time.deltaTime);

        Vector3 newPosition = transform.position;
        newPosition += _movement * Time.deltaTime;
        transform.position = newPosition;
    }
}
