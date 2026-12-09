using System;
using Unity.Netcode;
using UnityEngine;
using TMPro;

public class GameManager : NetworkBehaviour
{
    public static GameManager Instance { get; private set; }

    public enum State
    {
        WaitingForPlayers,
        Countdown,
        Gameplay,
        GameOver
    }

    public NetworkVariable<State> gameState = new NetworkVariable<State>(State.WaitingForPlayers);
    public NetworkVariable<float> systemTimer = new NetworkVariable<float>(300f); 

    [Header("Match Settings")]
    [SerializeField] private float countdownTimer = 3f;
    [SerializeField] private string nextLevelSceneName = "";

    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI timerText;
    public GameObject terminalPanel; 

    public event Action<State> OnGameStateChanged;
    public event Action<bool> OnGameOver; 

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Nyalakan layar CMD khusus untuk Host (Operator), sembunyikan untuk Client (Runner)
        if (terminalPanel != null)
        {
            terminalPanel.SetActive(IsServer);
        }

        gameState.OnValueChanged += (oldState, newState) =>
        {
            OnGameStateChanged?.Invoke(newState);
        };

        systemTimer.OnValueChanged += OnTimerChanged;
        UpdateTimerUI(systemTimer.Value);

        if (IsServer)
        {
            NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
            if (NetworkManager.Singleton.ConnectedClientsList.Count >= 2 && gameState.Value == State.WaitingForPlayers)
            {
                gameState.Value = State.Countdown;
            }
        }
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();
        systemTimer.OnValueChanged -= OnTimerChanged;
    }

    private void OnTimerChanged(float previousValue, float newValue)
    {
        UpdateTimerUI(newValue);
    }

    private void UpdateTimerUI(float currentTime)
    {
        if (timerText != null)
        {
            int minutes = Mathf.FloorToInt(currentTime / 60F);
            int seconds = Mathf.FloorToInt(currentTime - minutes * 60);
            timerText.text = string.Format("System Overload: {0:00}:{1:00}", minutes, seconds);
        }
    }

    private void OnClientConnected(ulong clientId)
    {
        if (IsServer && NetworkManager.Singleton.ConnectedClientsList.Count >= 2)
        {
            gameState.Value = State.Countdown;
        }
    }

    private void Update()
    {
        if (!IsServer) return;

        switch (gameState.Value)
        {
            case State.Countdown:
                countdownTimer -= Time.deltaTime;
                if (countdownTimer <= 0f)
                {
                    gameState.Value = State.Gameplay;
                }
                break;

            case State.Gameplay:
                if (systemTimer.Value > 0)
                {
                    systemTimer.Value -= Time.deltaTime;
                }
                else
                {
                    TriggerGameOver(false); 
                }
                break;
        }
    }

    public void DeductTime(float amount)
    {
        if (!IsServer) return;

        systemTimer.Value -= amount;
        
        float remainingSeconds = Mathf.Max(0, systemTimer.Value);
        int minutes = Mathf.FloorToInt(remainingSeconds / 60f);
        int seconds = Mathf.FloorToInt(remainingSeconds % 60f);
        string formattedTime = string.Format("{0:00}:{1:00}", minutes, seconds);

        if (TerminalManager.Instance != null)
        {
            TerminalManager.Instance.PrintLog($"<color=red>[Terminal] WARNING: Runner hit a hazard! -{amount}s.</color>");
            TerminalManager.Instance.PrintLog($"<color=yellow>[Terminal] SYSTEM UPDATE: Time remaining: {formattedTime}</color>");
        }

        if (systemTimer.Value <= 0)
        {
            TriggerGameOver(false);
        }
    }

    public void GameWin()
    {
        if (!IsServer) return;

        TriggerGameOver(true);
        GameWinClientRpc(systemTimer.Value);
    }

    public void RunnerReachedMainframe()
    {
        if (!IsServer || gameState.Value != State.Gameplay) return;

        if (!string.IsNullOrEmpty(nextLevelSceneName))
        {
            gameState.Value = State.GameOver;
            if (TerminalManager.Instance != null)
            {
                TerminalManager.Instance.PrintLog($"<color=green>[Terminal] SECTOR CLEARED! Loading {nextLevelSceneName}...</color>");
            }
            NetworkManager.Singleton.SceneManager.LoadScene(nextLevelSceneName, UnityEngine.SceneManagement.LoadSceneMode.Single);
            return;
        }

        GameWin(); 
    }

    private void TriggerGameOver(bool isWin)
    {
        gameState.Value = State.GameOver;
        NotifyGameOverClientRpc(isWin, Mathf.Max(0f, systemTimer.Value));
    }

    [ClientRpc]
    private void NotifyGameOverClientRpc(bool isWin, float remainingTime)
    {
        int finalScoreInt = isWin ? Mathf.RoundToInt(remainingTime) : 0;
        PlayerPrefs.SetInt("CURRENT_MATCH_SCORE", finalScoreInt);
        PlayerPrefs.Save();

        OnGameOver?.Invoke(isWin);
    }

    [ClientRpc]
    private void GameWinClientRpc(float finalTime)
    {
        // Simpan skor lokal (PlayerPrefs) untuk kebutuhan UI Main Menu
        float currentHighScore = PlayerPrefs.GetFloat("HighScore", 0f);
        if (finalTime > currentHighScore)
        {
            PlayerPrefs.SetFloat("HighScore", finalTime);
        }
        PlayerPrefs.SetFloat("LastScore", finalTime);
        PlayerPrefs.Save();
        // SaveCurrentScore tidak perlu dipanggil lagi di sini karena sudah ditangani oleh GameOverUI
    }
}