using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using TMPro;

// Struktur Data untuk mengirim dan menerima JSON
[System.Serializable]
public class AuthRequest
{
    public string username;
    public string password;
}

[System.Serializable]
public class AuthResponse
{
    public string status;
    public string message;
    public int userId;
    public string username;
}

public class AuthManager : MonoBehaviour
{
    [Header("API Settings")]
    [SerializeField] private string baseURL = "http://localhost:5000/api";

    [Header("UI References")]
    [SerializeField] private TMP_InputField usernameInput;
    [SerializeField] private TMP_InputField passwordInput;
    [SerializeField] private TextMeshProUGUI statusText;
    
    [Header("Panel Navigation")]
    [SerializeField] private GameObject loginPanel;
    [SerializeField] private GameObject mainMenuPanel;

    public void OnLoginButtonClicked()
    {
        StartCoroutine(SendAuthRequest("/login"));
    }

    public void OnRegisterButtonClicked()
    {
        StartCoroutine(SendAuthRequest("/register"));
    }

    private IEnumerator SendAuthRequest(string endpoint)
    {
        if (string.IsNullOrEmpty(usernameInput.text) || string.IsNullOrEmpty(passwordInput.text))
        {
            statusText.text = "Username & Password tidak boleh kosong!";
            statusText.color = Color.red;
            yield break;
        }

        statusText.text = "Memproses...";
        statusText.color = Color.yellow;

        // Siapkan data JSON
        AuthRequest reqData = new AuthRequest 
        { 
            username = usernameInput.text, 
            password = passwordInput.text 
        };
        string jsonPayload = JsonUtility.ToJson(reqData);

        using (UnityWebRequest request = new UnityWebRequest(baseURL + endpoint, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonPayload);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                AuthResponse resp = JsonUtility.FromJson<AuthResponse>(request.downloadHandler.text);
                
                // Simpan ke sesi RAM instance ini
                ScoreManager.ActiveUserId = resp.userId;
                ScoreManager.ActiveUsername = resp.username;

                statusText.text = "Berhasil!";
                statusText.color = Color.green;

                SceneManager.LoadScene("Main Menu");
            }
            else
            {
                // Menangkap pesan error dari server
                AuthResponse errorResp = JsonUtility.FromJson<AuthResponse>(request.downloadHandler.text);
                statusText.text = errorResp != null ? errorResp.message : "Gagal terhubung ke server.";
                statusText.color = Color.red;
            }
        }
    }
}