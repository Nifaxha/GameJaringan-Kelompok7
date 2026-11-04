using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class GameOverUI : MonoBehaviour
{
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TextMeshProUGUI statusText;
    
    // --- TAMBAHAN MODUL 11 ---
    [SerializeField] private TextMeshProUGUI matchScoreText;
    [SerializeField] private TextMeshProUGUI highScoreText;
    
    [SerializeField] private Button restartButton;

    private void Start()
    {
        gameOverPanel.SetActive(false);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnGameOver += HandleGameOver;
        }

        if (restartButton != null)
        {
            restartButton.onClick.AddListener(() =>
            {
                // Shutdown network koneksi dan muat ulang scene
                NetworkManager.Singleton.Shutdown();
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            });
        }
    }

    // Dipanggil saat tombol [ MAIN MENU ] ditekan
    public void OnMainMenuButtonClicked()
    {
        // 1. Putuskan koneksi jaringan (Host/Client) secara bersih
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.Shutdown();
        }

        // 2. Reload Scene agar seluruh variabel jaringan, UI, dan Player Object ter-reset 100% ke kondisi awal
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void HandleGameOver(bool isWin)
    {
        gameOverPanel.SetActive(true);

        if (isWin)
        {
            statusText.text = "SYSTEM RESTORED\n(Runner Escaped!)";
            statusText.color = Color.green;
        }
        else
        {
            statusText.text = "SYSTEM OVERLOAD\n(Time's Up)";
            statusText.color = Color.red;
        }

        // --- EKSEKUSI INTEGRASI MODUL 11 ---
        // 1. Ambil skor match terkini dari PlayerPrefs
        int currentMatchScore = PlayerPrefs.GetInt("CURRENT_MATCH_SCORE", 0);

        if (matchScoreText != null)
        {
            matchScoreText.text = $"Match Score: {currentMatchScore}";
        }

        // 2. Simpan skor match ke backend
        if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.SaveCurrentScore(currentMatchScore, () =>
            {
                // 3. Setelah simpan selesai, panggil rekor skor tertinggi dari SQLite
                ScoreManager.Instance.GetPersonalHighScore((retrievedHighScore) =>
                {
                    if (highScoreText != null)
                    {
                        highScoreText.text = $"Personal High Score: {retrievedHighScore}";
                    }
                });
            });
        }
    }

    // Dipanggil saat tombol [ RESTART ] ditekan
    public void OnRestartButtonClicked()
    {
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer)
        {
            // Jika Host yang menekan Restart, muat ulang scene untuk seluruh pemain yang terhubung
            NetworkManager.Singleton.SceneManager.LoadScene(SceneManager.GetActiveScene().name, LoadSceneMode.Single);
        }
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnGameOver -= HandleGameOver;
        }
    }
}