using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [SerializeField] private GameObject gameOverUi;
    [SerializeField] private ScoreManager scoreManager;

    private bool isGameOver = false;
    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }
    private void Start()
    {
        if (gameOverUi != null)
            gameOverUi.SetActive(false);

        if (scoreManager == null)
            scoreManager = FindFirstObjectByType<ScoreManager>();
    }
    public void GameOver()
    {
        if (isGameOver) return;
        isGameOver = true;

        if (SoundManager.Instance != null)
            SoundManager.Instance.PlayGameOver();

        if (scoreManager != null)
            scoreManager.CommitHighScoreOnGameOver();

        if (gameOverUi != null)
            gameOverUi.SetActive(true);

        Time.timeScale = 0f;
    }
    public void Restart()
    {
        if (SoundManager.Instance != null)
            SoundManager.Instance.PlayButtonClick();

        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}