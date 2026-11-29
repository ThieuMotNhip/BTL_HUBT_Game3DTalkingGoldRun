using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState
{
    Start,
    Playing,
    GameOver
}

public enum PowerUpType
{
    Magnet = 0,
    Shield = 1,
    DoubleGold = 2
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    private const string KeyTotalGold = "TotalGold";
    private const string KeyHouseLevel = "HouseLevel";
    private const string KeyHighScore = "HighScore";
    private const int PowerUpCount = 3;

    private static bool pendingAutoStart = false;

    [Header("General")]
    [SerializeField] private bool autoStart = false;
    [SerializeField] private int targetFrameRate = 60;

    [Header("House")]
    [SerializeField] private int maxHouseLevel = 10;
    [SerializeField] private int upgradeCostPerLevel = 500;

    [Header("Power-ups")]
    [SerializeField] private float magnetDuration = 10f;
    [SerializeField] private float shieldDuration = 12f;
    [SerializeField] private float doubleGoldDuration = 15f;
    [SerializeField] private float magnetRadius = 6f;
    [SerializeField] private bool shieldBreaksOnHit = true;

    [Header("Panels")]
    [SerializeField] private GameObject startPanel;
    [SerializeField] private GameObject hudPanel;
    [SerializeField] private GameObject gameOverPanel;

    [Header("HUD Texts (TextMeshPro)")]
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text goldText;
    [SerializeField] private TMP_Text totalGoldText;
    [SerializeField] private TMP_Text houseLevelText;
    [SerializeField] private TMP_Text magnetText;
    [SerializeField] private TMP_Text shieldText;
    [SerializeField] private TMP_Text doubleGoldText;
    [SerializeField] private TMP_Text menuHighScoreText;

    [Header("Game Over Texts (TextMeshPro)")]
    [SerializeField] private TMP_Text finalScoreText;
    [SerializeField] private TMP_Text finalGoldText;
    [SerializeField] private TMP_Text highScoreText;

    public event Action<GameState> OnStateChanged;
    public event Action<PowerUpType, bool> OnPowerUpChanged;

    public GameState State { get; private set; } = GameState.Start;
    public bool IsPlaying => State == GameState.Playing;
    public static GameManager instance => Instance;
    public bool isGameStarted => State == GameState.Playing;
    public bool isGameOver => State == GameState.GameOver;
    public float Distance => distance;
    public int Score => Mathf.FloorToInt(distance * houseLevel);
    public int SessionGold => sessionGold;
    public int TotalGold => totalGold; // Dùng chung 1 biến vàng duy nhất cho cả Shop và Xây nhà
    public int HouseLevel => houseLevel;
    public int HighScore => highScore;
    public float MagnetRadius => magnetRadius;

    public bool IsMagnetActive => powerUpTimers[(int)PowerUpType.Magnet] > 0f;
    public bool IsShieldActive => powerUpTimers[(int)PowerUpType.Shield] > 0f;
    public bool IsDoubleGoldActive => powerUpTimers[(int)PowerUpType.DoubleGold] > 0f;

    private float distance;
    private int sessionGold;
    private int totalGold;
    private int houseLevel = 1;
    private int highScore;

    private readonly float[] powerUpTimers = new float[PowerUpCount];
    private readonly int[] lastShownSeconds = new int[PowerUpCount];
    private TMP_Text[] powerUpTexts;
    private readonly string[] powerUpLabels = { "Nam châm", "Khiên", "x2 Vàng" };

    private int lastShownScore = -1;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        Application.targetFrameRate = targetFrameRate;
        Time.timeScale = 1f;

        powerUpTexts = new TMP_Text[] { magnetText, shieldText, doubleGoldText };
        for (int i = 0; i < PowerUpCount; i++)
        {
            lastShownSeconds[i] = -1;
        }

        LoadData();
        SetState(GameState.Start);
        RefreshAllUI();
    }

    private void Start()
    {
        if (autoStart || pendingAutoStart)
        {
            pendingAutoStart = false;
            StartGame();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (State != GameState.Playing) return;
        TickPowerUps(Time.deltaTime);
        RefreshScoreUI();
    }

    // Hàm tiêu tiền dùng chung cho Cửa hàng (CharacterShopManager)
    public bool TrySpendGold(int amount)
    {
        if (totalGold < amount) return false;
        totalGold -= amount;
        SaveData();
        RefreshGoldUI();
        return true;
    }

    public void StartGame()
    {
        if (State != GameState.Start) return;

        distance = 0f;
        sessionGold = 0;
        Array.Clear(powerUpTimers, 0, PowerUpCount);
        lastShownScore = -1;

        SetState(GameState.Playing);
        RefreshAllUI();
    }

    public void GameOver()
    {
        if (State != GameState.Playing) return;

        for (int i = 0; i < PowerUpCount; i++)
        {
            if (powerUpTimers[i] > 0f)
            {
                powerUpTimers[i] = 0f;
                OnPowerUpChanged?.Invoke((PowerUpType)i, false);
            }
        }

        int finalScore = Score;
        if (finalScore > highScore) highScore = finalScore;

        SaveData();
        SetState(GameState.GameOver);
        if (AudioManager.instance != null) AudioManager.instance.PlaySFX(SFXType.GameOver);
        RefreshAllUI();

        SetText(finalScoreText, "Điểm: " + finalScore);
        SetText(finalGoldText, "Vàng: " + sessionGold);
        SetText(highScoreText, "Kỷ lục: " + highScore);
    }

    public void RestartGame()
    {
        SaveData();
        pendingAutoStart = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ReturnToMenu()
    {
        SaveData();
        pendingAutoStart = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void SetState(GameState newState)
    {
        State = newState;

        if (startPanel != null) startPanel.SetActive(newState == GameState.Start);
        if (hudPanel != null) hudPanel.SetActive(newState == GameState.Playing);
        if (gameOverPanel != null) gameOverPanel.SetActive(newState == GameState.GameOver);

        OnStateChanged?.Invoke(newState);
    }

    public void AddDistance(float meters)
    {
        if (State != GameState.Playing || meters <= 0f) return;
        distance += meters;
    }

    public int AddGold(int amount)
    {
        if (State != GameState.Playing || amount <= 0) return 0;

        int gained = IsDoubleGoldActive ? amount * 2 : amount;
        sessionGold += gained;
        totalGold += gained;
        if (AudioManager.instance != null) AudioManager.instance.PlaySFX(SFXType.Gold);
        RefreshGoldUI();
        return gained;
    }

    public int GetHouseUpgradeCost() => houseLevel * upgradeCostPerLevel;

    public bool TryUpgradeHouse()
    {
        if (houseLevel >= maxHouseLevel) return false;

        int cost = GetHouseUpgradeCost();
        if (totalGold < cost) return false;

        totalGold -= cost;
        houseLevel++;
        SaveData();
        RefreshGoldUI();
        RefreshHouseUI();
        return true;
    }

    public void ActivatePowerUp(PowerUpType type, float duration = -1f)
    {
        if (State != GameState.Playing) return;
        if (AudioManager.instance != null) AudioManager.instance.PlaySFX(SFXType.PowerUp);

        int index = (int)type;
        float time = duration > 0f ? duration : GetDefaultDuration(type);
        bool wasActive = powerUpTimers[index] > 0f;

        powerUpTimers[index] = time;
        RefreshPowerUpUI(index, true);

        if (!wasActive) OnPowerUpChanged?.Invoke(type, true);
    }

    public float GetPowerUpTimeLeft(PowerUpType type) => powerUpTimers[(int)type];

    public bool ConsumeShield()
    {
        int index = (int)PowerUpType.Shield;
        if (powerUpTimers[index] <= 0f) return false;

        if (shieldBreaksOnHit)
        {
            powerUpTimers[index] = 0f;
            RefreshPowerUpUI(index, true);
            OnPowerUpChanged?.Invoke(PowerUpType.Shield, false);
        }

        return true;
    }

    private float GetDefaultDuration(PowerUpType type)
    {
        switch (type)
        {
            case PowerUpType.Magnet: return magnetDuration;
            case PowerUpType.Shield: return shieldDuration;
            default: return doubleGoldDuration;
        }
    }

    private void TickPowerUps(float deltaTime)
    {
        for (int i = 0; i < PowerUpCount; i++)
        {
            if (powerUpTimers[i] <= 0f) continue;

            powerUpTimers[i] -= deltaTime;
            if (powerUpTimers[i] <= 0f)
            {
                powerUpTimers[i] = 0f;
                OnPowerUpChanged?.Invoke((PowerUpType)i, false);
            }

            RefreshPowerUpUI(i, false);
        }
    }

    private void LoadData()
    {
        totalGold = Mathf.Max(0, PlayerPrefs.GetInt(KeyTotalGold, 0));
        houseLevel = Mathf.Clamp(PlayerPrefs.GetInt(KeyHouseLevel, 1), 1, Mathf.Max(1, maxHouseLevel));
        highScore = Mathf.Max(0, PlayerPrefs.GetInt(KeyHighScore, 0));
    }

    public void SaveData()
    {
        PlayerPrefs.SetInt(KeyTotalGold, totalGold);
        PlayerPrefs.SetInt(KeyHouseLevel, houseLevel);
        PlayerPrefs.SetInt(KeyHighScore, highScore);
        PlayerPrefs.Save();
    }
    private void OnApplicationPause(bool paused)
    {
        if (paused) SaveData();
    }
    private void OnApplicationQuit() => SaveData();
    private void RefreshAllUI()
    {
        lastShownScore = -1;
        RefreshScoreUI();
        RefreshGoldUI();
        RefreshHouseUI();
        SetText(menuHighScoreText, "Kỷ lục: " + highScore); // <-- THÊM DÒNG NÀY
        for (int i = 0; i != PowerUpCount; i++) RefreshPowerUpUI(i, true);
    }

    private void RefreshScoreUI()
    {
        int score = Score;
        if (score == lastShownScore) return;
        lastShownScore = score;
        SetText(scoreText, score.ToString());
    }
    private void RefreshGoldUI()
    {
        SetText(goldText, sessionGold.ToString());
        SetText(totalGoldText, totalGold.ToString());
    }
    private void RefreshHouseUI()
    {
        SetText(houseLevelText, "Nhà cấp " + houseLevel);
    }
    private void RefreshPowerUpUI(int index, bool force)
    {
        TMP_Text label = powerUpTexts[index];
        if (label == null) return;
        float timeLeft = powerUpTimers[index];
        if (timeLeft <= 0f)
        {
            if (force || lastShownSeconds[index] != 0)
            {
                lastShownSeconds[index] = 0;
                label.gameObject.SetActive(false);
            }
            return;
        }
        int seconds = Mathf.CeilToInt(timeLeft);
        if (force || seconds != lastShownSeconds[index])
        {
            lastShownSeconds[index] = seconds;
            label.gameObject.SetActive(true);
            label.text = powerUpLabels[index] + ": " + seconds + "s";
        }
    }
    private static void SetText(TMP_Text target, string value)
    {
        if (target != null) target.text = value;
    }

    // Lưu điểm của ván vừa chạy vào bảng xếp hạng Top 5 cá nhân
    public void RecordScoreToHistory(int newScore)
    {
        if (newScore == 0) return;

        int[] topScores = GetTop5Scores();
        int[] combined = new int[6];
        for (int i = 0; i != 5; i++) combined[i] = topScores[i];
        combined[5] = newScore;

        Array.Sort(combined);
        Array.Reverse(combined);

        for (int i = 0; i != 5; i++)
        {
            PlayerPrefs.SetInt("TopScore_" + i, combined[i]);
        }
        PlayerPrefs.Save();
    }

    public int[] GetTop5Scores()
    {
        int[] list = new int[5];
        for (int i = 0; i != 5; i++)
        {
            list[i] = PlayerPrefs.GetInt("TopScore_" + i, 0);
        }
        return list;
    }

}