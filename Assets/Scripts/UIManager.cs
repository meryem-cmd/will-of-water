using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class UIManager : MonoBehaviour
{
    public Text scoreText;
    public Text hitsText;
    public Slider ballsSlider;
    public GameObject gameOverPanel;

    private bool gameOver = false;

    void Update()
    {
        if (gameOver)
            return;

        int score = Mathf.RoundToInt(Camera.main.transform.position.x);
        scoreText.text = "Score: " + score;
        hitsText.text = "Hits: " + BallMover.totalHits;

        int alive = FindObjectsOfType<BallMover>().Length;
        ballsSlider.value = alive;

        if (alive == 0)
        {
            gameOver = true;
            gameOverPanel.SetActive(true);
            Time.timeScale = 0f;
        }
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        BallMover.totalHits = 0;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}