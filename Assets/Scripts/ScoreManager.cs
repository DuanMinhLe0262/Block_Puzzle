using TMPro;
using UnityEngine;
public class ScoreManager : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private TextMeshProUGUI highScoreText;

    [Header("Scoring Rules")]
    [SerializeField] private int scorePerBlockCell = 10;
    [SerializeField] private int scorePerLine = 100;
    [SerializeField] private bool comboBonus = true;

    [Header("Refs")]
    [SerializeField] private Board board;

    private int score;
    private int highScore;

    private const string HighScoreKey = "HIGH_SCORE";

    private void Awake()
    {
        if (board == null)
            board = FindFirstObjectByType<Board>();

        highScore = PlayerPrefs.GetInt(HighScoreKey, 0);
        score = 0;
    }
    private void OnEnable()
    {
        if (board == null) return;

        board.OnBlocksPlaced += HandleBlocksPlaced;
        board.OnLinesCleared += HandleLinesCleared;
    }
    private void OnDisable()
    {
        if (board == null) return;

        board.OnBlocksPlaced -= HandleBlocksPlaced;
        board.OnLinesCleared -= HandleLinesCleared;
    }
    private void Start()
    {
        UpdateUI();
    }
    private void HandleBlocksPlaced(int blocksPlaced)
    {
        AddScore(blocksPlaced * scorePerBlockCell);

        if (blocksPlaced > 0 && SoundManager.Instance != null)
            SoundManager.Instance.PlayPlaceBlock();
    }
    private void HandleLinesCleared(int lines)
    {
        int gained = lines * scorePerLine;

        if (comboBonus && lines >= 2)
            gained += gained / 2 * (lines - 1);

        AddScore(gained);

        if (lines > 0 && SoundManager.Instance != null)
            SoundManager.Instance.PlayClearLine();
    }
    private void AddScore(int amount)
    {
        score += amount;
        UpdateUI();
    }
    public void CommitHighScoreOnGameOver()
    {
        if (score > highScore)
        {
            highScore = score;
            PlayerPrefs.SetInt(HighScoreKey, highScore);
            PlayerPrefs.Save();
        }
        UpdateUI();
    }
    private void UpdateUI()
    {
        if (scoreText != null)
            scoreText.text = score.ToString();

        if (highScoreText != null)
            highScoreText.text = highScore.ToString();
    }
    public void ResetScore()
    {
        score = 0;
        UpdateUI();
    }
    public int CurrentScore => score;
    public int CurrentHighScore => highScore;
}