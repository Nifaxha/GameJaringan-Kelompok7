using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class GameOverUI : MonoBehaviour
{
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private Button restartButton;

    private void Start()
    {
        gameOverPanel.SetActive(false);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnGameOver += HandleGameOver;
        }

        restartButton.onClick.AddListener(() =>
        {
            // Shutdown network koneksi dan muat ulang scene
            NetworkManager.Singleton.Shutdown();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        });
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