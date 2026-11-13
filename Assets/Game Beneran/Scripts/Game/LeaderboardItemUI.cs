using UnityEngine;
using TMPro;

public class LeaderboardItemUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI rankText;
    [SerializeField] private TextMeshProUGUI usernameText;
    [SerializeField] private TextMeshProUGUI scoreText;

    public void SetData(int rank, string username, int score)
    {
        if (rankText != null) rankText.text = $"#{rank}";
        if (usernameText != null) usernameText.text = username;
        
        if (scoreText != null)
        {
            int minutes = score / 60;
            int seconds = score % 60;
            scoreText.text = $"{minutes:00}:{seconds:00} ({score}s)";
        }
    }
}