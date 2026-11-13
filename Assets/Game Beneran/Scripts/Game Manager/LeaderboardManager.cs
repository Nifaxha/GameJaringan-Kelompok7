using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class LeaderboardManager : MonoBehaviour
{
    [Header("API Config")]
    [SerializeField] private string baseURL = "http://localhost:5000/api";

    [Header("UI References")]
    [SerializeField] private Transform contentParent;
    [SerializeField] private GameObject leaderboardItemPrefab;
    [SerializeField] private Button refreshButton;
    [SerializeField] private Button closeButton;

    private void Start()
    {
        if (refreshButton != null)
            refreshButton.onClick.AddListener(FetchLeaderboard);

        if (closeButton != null)
            closeButton.onClick.AddListener(() => gameObject.SetActive(false));
    }

    private void OnEnable()
    {
        // Otomatis memuat data terbaru setiap kali LeaderboardPanel dibuka
        FetchLeaderboard();
    }

    public void FetchLeaderboard()
    {
        StartCoroutine(GetLeaderboardRoutine());
    }

    private IEnumerator GetLeaderboardRoutine()
    {
        using (UnityWebRequest request = UnityWebRequest.Get(baseURL + "/leaderboard"))
        {
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log("[LeaderboardManager] Request GET /api/leaderboard berhasil! Menerima data dari server.");
                LeaderboardResponse response = JsonUtility.FromJson<LeaderboardResponse>(request.downloadHandler.text);

                if (response != null && response.data != null)
                {
                    PopulateScrollView(response.data);
                }
            }
            else
            {
                Debug.LogError($"[LeaderboardManager] Gagal memuat leaderboard: {request.error}");
            }
        }
    }

    private void PopulateScrollView(List<LeaderboardEntry> entryList)
    {
        // 1. Bersihkan baris lama yang ada di ScrollView
        foreach (Transform child in contentParent)
        {
            Destroy(child.gameObject);
        }

        // 2. Instansiasi baris baru sesuai data dari server
        for (int i = 0; i < entryList.Count; i++)
        {
            GameObject newRow = Instantiate(leaderboardItemPrefab, contentParent);
            LeaderboardItemUI itemUI = newRow.GetComponent<LeaderboardItemUI>();

            if (itemUI != null)
            {
                int rank = i + 1;
                itemUI.SetData(rank, entryList[i].username, entryList[i].highScore);
            }
        }

        Debug.Log($"[LeaderboardManager] Berhasil memuat {entryList.Count} data leaderboard.");
    }
}