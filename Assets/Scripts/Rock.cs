using UnityEngine;

public class Rock : MonoBehaviour
{
    void OnCollisionEnter2D(Collision2D collision)
    {
        BallMover ball = collision.gameObject.GetComponent<BallMover>();
        if (ball != null)
        {
            ball.Hit();
            Destroy(gameObject);
        }
    }
}