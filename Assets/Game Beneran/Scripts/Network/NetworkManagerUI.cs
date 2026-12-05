using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class NetworkManagerUI : MonoBehaviour
{
    [Header("Menu Panels")]
    [SerializeField] private GameObject lobbyPanel; // Panel background yang menutupi layar game

    [Header("UI References")]
    [SerializeField] private Button hostButton;
    [SerializeField] private Button clientButton;
    [SerializeField] private TextMeshProUGUI statusText;

    // --- REFERENSI UI BARU UNTUK SKOR ---
    [Header("Score UI")]
    [SerializeField] private TextMeshProUGUI highScoreText;
    [SerializeField] private TextMeshProUGUI lastScoreText;

    private void Awake()
    {
        // Memastikan menu utama menyala saat game pertama kali dibuka
        if (lobbyPanel != null) lobbyPanel.SetActive(true);

        hostButton.onClick.AddListener(OnHostButtonClicked);
        clientButton.onClick.AddListener(OnClientButtonClicked);
        RefreshScoreUI();
    }

    public void ShowEndGameStats()
    {
        if (lobbyPanel != null) lobbyPanel.SetActive(true);
        EnableButtons();
        statusText.text = "SYSTEM DISCONNECTED. READY FOR NEW SESSION.";
        statusText.color = Color.white;
        
        RefreshScoreUI(); // Perbarui teks skor dengan data terbaru
    }

    private void RefreshScoreUI()
    {
        // Mengambil data detik dari penyimpanan lokal
        float bestTime = PlayerPrefs.GetFloat("HighScore", 0f);
        float lastTime = PlayerPrefs.GetFloat("LastScore", 0f);

        if (highScoreText != null)
        {
            if (bestTime > 0)
                highScoreText.text = $"BEST TIME: {FormatTime(bestTime)}";
            else
                highScoreText.text = "BEST TIME: --:--";
        }
        
        if (lastScoreText != null)
        {
            if (lastTime > 0)
                lastScoreText.text = $"LAST RUN: {FormatTime(lastTime)}";
            else
                lastScoreText.text = ""; 
        }
    }

    // Fungsi pembantu untuk mengonversi total detik ke format Menit:Detik (MM:SS)
    private string FormatTime(float timeInSeconds)
    {
        int minutes = Mathf.FloorToInt(timeInSeconds / 60f);
        int seconds = Mathf.FloorToInt(timeInSeconds % 60f);
        return string.Format("{0:00}:{1:00}", minutes, seconds);
    }

    private void OnHostButtonClicked()
    {
        statusText.text = "> INITIALIZING SYSTEM AS OPERATOR...";
        statusText.color = Color.yellow;
        DisableButtons();

        if (NetworkManager.Singleton.StartHost())
        {
            // Host memuat GameplayScene untuk dirinya dan seluruh Client yang bergabung
            NetworkManager.Singleton.SceneManager.LoadScene("Gameplay", LoadSceneMode.Single);
        }
        else
        {
            statusText.text = "> <color=red>FATAL ERROR: Address already in use.</color>";
            EnableButtons();
        }
    }

    private void OnClientButtonClicked()
    {
        statusText.text = "> ESTABLISHING CONNECTION AS RUNNER...";
        statusText.color = Color.yellow;
        DisableButtons();

        if (NetworkManager.Singleton.StartClient())
        {
            // Client tidak perlu LoadScene manual; Netcode otomatis menyinkronkan scene Host
            statusText.text = "> CONNECTED! WAITING FOR OPERATOR...";
            statusText.color = Color.green;
        }
        else
        {
            statusText.text = "> <color=red>CONNECTION REFUSED: Server not found.</color>";
            EnableButtons();
        }
    }

    private void DisableButtons()
    {
        hostButton.interactable = false;
        clientButton.interactable = false;
    }

    private void EnableButtons()
    {
        hostButton.interactable = true;
        clientButton.interactable = true;
    }
}