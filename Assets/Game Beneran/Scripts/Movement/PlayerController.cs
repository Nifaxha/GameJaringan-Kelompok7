using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : NetworkBehaviour
{
    [Header("Runner Movement Settings")]
    [SerializeField] private float moveSpeed = 8f;
    [SerializeField] private float jumpForce = 12f;
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Animator animator;
    private float horizontalInput;

    [Header("Runner System")]
    private Vector3 currentCheckpoint; 

    [Header("Audio SFX")]
    [SerializeField] private AudioClip runSFX;   // Masukkan file audio langkah kaki[cite: 14]
    [SerializeField] private AudioClip jumpSFX;  // Masukkan file audio lompatan[cite: 13]

    private AudioSource runAudioSource;
    private AudioSource actionAudioSource;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        AudioSource[] sources = GetComponents<AudioSource>();
        runAudioSource = sources[0];    // Speaker 1 untuk lari
        actionAudioSource = sources[1]; // Speaker 2 untuk lompat

        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        currentCheckpoint = transform.position;

        // ==========================================
        // PEMISAHAN PERAN (ASYMMETRIC CO-OP)
        // ==========================================
        if (IsServer && IsOwner) 
        {
            // --- POV THE OPERATOR (HOST) ---
            // 1. Matikan wujud fisik agar kapsul Host tidak ikut jatuh atau terkena laser
            GetComponent<SpriteRenderer>().enabled = false;
            GetComponent<Collider2D>().enabled = false;
            rb.simulated = false; // Mematikan gravitasi & fisika

            // 2. Munculkan layar CMD hitam menutupi seluruh layar
            if (GameManager.Instance != null && GameManager.Instance.terminalPanel != null)
            {
                GameManager.Instance.terminalPanel.SetActive(true);
            }
        }
        else if (!IsServer && IsOwner) 
        {
            // --- POV THE RUNNER (CLIENT) ---
            // 1. Wujud fisik tetap utuh untuk main parkour (gunakan warna asli sprite)
            if (spriteRenderer != null) spriteRenderer.color = Color.white;
            
            // 2. Pastikan layar CMD mati agar dunia 2D terlihat jelas
            if (GameManager.Instance != null && GameManager.Instance.terminalPanel != null)
            {
                GameManager.Instance.terminalPanel.SetActive(false);
            }
        }
        else if (!IsServer && !IsOwner)
        {
            // Opsi: Sembunyikan wujud kapsul The Operator di layar The Runner 
            // agar The Runner tidak melihat ada kapsul "hantu" melayang di titik spawn
            GetComponent<SpriteRenderer>().enabled = false;
        }
    }

    private void Update()
    {
        // Jika bukan karakter milik pemain ini ATAU jika pemain ini adalah Operator, jangan jalan!
        if (!IsOwner || IsServer) return;

        horizontalInput = Input.GetAxisRaw("Horizontal");

        if (spriteRenderer != null)
        {
            if (horizontalInput > 0.01f) spriteRenderer.flipX = false;
            else if (horizontalInput < -0.01f) spriteRenderer.flipX = true;
        }

        if (animator != null)
        {
            bool isOnGround = Mathf.Abs(rb.linearVelocity.y) < 0.05f;
            animator.SetFloat("Speed", Mathf.Abs(horizontalInput));
            animator.SetBool("IsGrounded", isOnGround);
        }

        if (transform.position.y < -12f)
        {
            HitHazardServerRpc(10f);
            RespawnRunner();
        }

        if (Input.GetButtonDown("Jump") || Input.GetKeyDown(KeyCode.Space))
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            actionAudioSource.PlayOneShot(jumpSFX);
        }

        HandleAudio();
    }

    private void FixedUpdate()
    {
        if (!IsOwner || IsServer || rb == null) return;

        rb.linearVelocity = new Vector2(horizontalInput * moveSpeed, rb.linearVelocity.y);
    }
    // --- MEKANIK HAZARD (SISTEM PENALTI WAKTU) ---
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!IsOwner) return;

        if (collision.CompareTag("Hazard"))
        {
            HitHazardServerRpc(15f);
            RespawnRunner();
        }
    }

    [ServerRpc]
    private void HitHazardServerRpc(float timePenalty)
    {
        // Melaporkan penalti ke GameManager pusat
        GameManager.Instance.DeductTime(timePenalty);
    }

    private void RespawnRunner()
    {
        transform.position = currentCheckpoint;
        rb.linearVelocity = Vector2.zero; 
    }

    private void HandleAudio()
    {
        // Mengecek apakah pemain menekan tombol maju/mundur
        bool isMoving = Mathf.Abs(horizontalInput) > 0.1f;
        
        // Mengecek apakah karakter sedang tidak melompat/jatuh (kecepatan vertikal nyaris nol)
        bool isOnGround = Mathf.Abs(rb.linearVelocity.y) < 0.01f;
        
        if (isMoving && isOnGround)
        {
            // Memainkan suara lari jika karakter sedang bergerak dan berada di tanah
            if (!runAudioSource.isPlaying || runAudioSource.clip != runSFX)
            {
                runAudioSource.clip = runSFX;
                runAudioSource.loop = true; 
                runAudioSource.Play();
            }
        }
        else
        {
            if (runAudioSource.clip == runSFX && runAudioSource.isPlaying)
            {
                runAudioSource.Stop();
            }
        }
    }
}