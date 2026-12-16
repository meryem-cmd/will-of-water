using UnityEngine;
using UnityEngine;
using UnityEngine.InputSystem;

public class BallMover : MonoBehaviour
{
    public float speed = 3f;
    public float jumpVelocity = 8f;
    public int health = 3;
    public static int totalHits = 0;

    private Rigidbody2D rb;
    private bool onGround;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame && onGround)
        {
            rb.velocity = new Vector2(rb.velocity.x, jumpVelocity);
        }
    }

    void FixedUpdate()
    {
        rb.velocity = new Vector2(speed, rb.velocity.y);
    }

    public void Hit()
    {
        health--;
        totalHits++;
        Debug.Log(name + " health: " + health + " | total hits: " + totalHits);
        if (health <= 0)
        {
            Destroy(gameObject);
        }
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        onGround = true;
    }

    void OnCollisionExit2D(Collision2D collision)
    {
        onGround = false;
    }
}