using UnityEngine;
using TMPro;
using Unity.Netcode;

public class TerminalManager : NetworkBehaviour
{
    public static TerminalManager Instance { get; private set; }
    private TerminalScanner currentPlatformZone;

    [Header("Terminal UI")]
    [SerializeField] private TMP_Text logText;
    [SerializeField] private TMP_InputField commandInput;

    // Menyesuaikan dengan gaya direktori username pada gambar referensi
    private string promptPrefix = @"C:\Users\Haris>"; 

    [Header("Audio SFX")]
    [SerializeField] private AudioClip typingSFX;    // Audio ketikan[cite: 18]
    [SerializeField] private AudioClip laserSFX;     // Audio laser mati[cite: 16]
    [SerializeField] private AudioClip gateSFX;      // Audio gerbang terbuka[cite: 15]
    [SerializeField] private AudioClip platformSFX;  // Audio spawn hologram[cite: 17]
    private AudioSource terminalAudio;

    private float typingTimer = 0f;
    private float stopTypingDelay = 0.15f;
    
    private void Awake()
    {
        Instance = this;
    }

    public void RegisterPlatformZone(TerminalScanner scanner)
    {
        currentPlatformZone = scanner;
    }
    public override void OnNetworkSpawn()
    {
        if (IsServer) // Terminal hanya berfungsi di layar Host (The Operator)
        {
            terminalAudio = GetComponent<AudioSource>();

            commandInput.onValueChanged.AddListener(PlayTypingSound);
            // Mendaftarkan event saat tombol "Enter" ditekan setelah mengetik
            commandInput.onSubmit.AddListener(OnCommandSubmitted);
            
            // Asumsikan GameManager Anda menggunakan nama Instance untuk mengambil maxTime
            float startTime = 300f; // Ganti dengan GameManager.Instance.maxTime milik Anda
            int startMinutes = Mathf.FloorToInt(startTime / 60f);

            PrintLog($"<color=yellow>[Terminal]</color> System connected. Initial Time Limit: {startMinutes} Minutes.");
            PrintLog("<color=yellow>[Terminal]</color> Waiting for Runner telemetry...");

            PrintLog("<color=yellow>[Terminal]</color> System connected. Waiting for Runner telemetry...");
            commandInput.ActivateInputField();
        }
    }

    private void Update()
    {
        if (!IsServer || terminalAudio == null) return;

        // Jika suara ketikan sedang berbunyi
        if (terminalAudio.isPlaying && terminalAudio.clip == typingSFX)
        {
            if (typingTimer > 0)
            {
                typingTimer -= Time.deltaTime; // Kurangi timer
            }
            else
            {
                terminalAudio.Stop(); // Hentikan suara paksa jika berhenti ngetik!
            }
        }
    }

    private void PlayTypingSound(string text)
    {
        if (terminalAudio == null || typingSFX == null) return;

        // Jika input dikosongkan (misal karena baru menekan Enter)
        if (string.IsNullOrEmpty(text))
        {
            terminalAudio.Stop();
            return;
        }

        typingTimer = stopTypingDelay; // Reset timer setiap kali menekan huruf baru

        // Putar audio jika belum berbunyi
        if (!terminalAudio.isPlaying || terminalAudio.clip != typingSFX)
        {
            terminalAudio.clip = typingSFX;
            terminalAudio.loop = true; // Di-loop agar nyambung kalau ngetiknya panjang
            terminalAudio.Play();
        }
    }
    
    // Fungsi untuk mencetak teks ke layar Terminal
    public void PrintLog(string message)
    {
        if (!IsServer || logText == null) return;
        logText.text += "\n" + message;
    }

    private void OnCommandSubmitted(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return;

        // Cetak apa yang diketik Operator beserta usernamenya
        PrintLog($"{promptPrefix} {input}");

        // Proses logika perintahnya
        ProcessCommand(input.ToLower().Trim());

        // Kosongkan kolom input agar siap diketik kembali
        commandInput.text = "";
        commandInput.ActivateInputField();
    }

    private void ProcessCommand(string cmd)
    {
        if (cmd == "erase the laser")
        {
            EraseAllHazards();
            PlayEnvironmentSFXClientRpc("laser");
            PrintLog("<color=green>[Terminal]</color> Executed: Laser obstacle erased.");
        }
        else if (cmd == "open gate")
        {
            OpenGate();
            PlayEnvironmentSFXClientRpc("gate");
            PrintLog("<color=green>[Terminal]</color> Access Granted: Gate opened.");
        }
        else if (cmd == "spawn platform")
        {
            if (currentPlatformZone != null)
            {
                SpawnPlatforms();
                PlayEnvironmentSFXClientRpc("platform");
                PrintLog("<color=green>[Terminal]</color> Executed: Hologram platform activated.");
            }
            else
            {
                PrintLog("<color=yellow>[Terminal]</color> No hologram gap detected in Runner's current sector.");
            }
        }
    }

    private void EraseAllHazards()
    {
        // Mencari semua objek ber-tag Hazard dan menghilangkannya dari server
        GameObject[] hazards = GameObject.FindGameObjectsWithTag("Hazard");
        foreach (GameObject hazard in hazards)
        {
            if (hazard.TryGetComponent(out NetworkObject netObj))
            {
                netObj.Despawn(); // Menghapus secara tersinkronisasi di jaringan
            }
        }
    }

    private void OpenGate()
    {
        // Mencari pintu besi (Gate) dan menghapusnya
        GameObject[] gates = GameObject.FindGameObjectsWithTag("Gate");
        foreach (GameObject gate in gates)
        {
            if (gate.TryGetComponent(out NetworkObject netObj))
            {
                netObj.Despawn(); 
            }
        }
    }

    private void SpawnPlatforms()
    {
        if (currentPlatformZone != null)
        {
            currentPlatformZone.ActivateZonePlatforms();
        }
    }

    // Fungsi Jaringan untuk membunyikan efek ke semua pemain (Runner & Operator)
    [ClientRpc]
    private void PlayEnvironmentSFXClientRpc(string obstacleType)
    {
        // Jika terminalAudio di layar Client belum terambil, ambil komponennya
        if (terminalAudio == null) terminalAudio = GetComponent<AudioSource>();

        switch (obstacleType)
        {
            case "laser":
                terminalAudio.PlayOneShot(laserSFX);
                break;
            case "gate":
                terminalAudio.PlayOneShot(gateSFX);
                break;
            case "platform":
                terminalAudio.PlayOneShot(platformSFX);
                break;
        }
    }
}