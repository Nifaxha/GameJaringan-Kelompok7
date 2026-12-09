using UnityEngine;
using Unity.Netcode;

public class TerminalScanner : NetworkBehaviour
{
    [Header("Scanner Settings")]
    [Tooltip("Pesan yang akan muncul di layar Operator")]
    public string warningMessage = "WARNING: Obstacle detected ahead!";

    [Header("Target Platforms (Khusus Area Ini)")]
    [Tooltip("Masukkan HologramPlatform yang hanya muncul saat trigger ini dilewati")]
    [SerializeField] private HologramPlatform[] targetPlatforms;
    
    private bool hasTriggered = false;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!IsServer) return;

        if (collision.CompareTag("Player"))
        {
            // Daftarkan area trigger ini sebagai zona platform aktif saat ini
            if (targetPlatforms != null && targetPlatforms.Length > 0 && TerminalManager.Instance != null)
            {
                TerminalManager.Instance.RegisterPlatformZone(this);
            }

            if (!hasTriggered)
            {
                TerminalManager.Instance.PrintLog($"<color=red>[Terminal]</color> {warningMessage}");
                hasTriggered = true; 
            }
        }
    }

    public void ActivateZonePlatforms()
    {
        if (targetPlatforms == null) return;

        foreach (HologramPlatform platform in targetPlatforms)
        {
            if (platform != null)
            {
                platform.ActivatePlatform();
            }
        }
    }
}