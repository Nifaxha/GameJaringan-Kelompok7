using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class AudioTrigger2D : MonoBehaviour
{
    private AudioSource audioSource;
    private bool hasPlayed = false;

    private void Awake()
    {
        // Mengambil komponen AudioSource yang nantinya diatur ke 3D Spatial Blend
        audioSource = GetComponent<AudioSource>();
    }

    // Menggunakan OnTriggerEnter2D karena ini adalah game 2D
    private void OnTriggerEnter2D(Collider2D collision)
    {
        // Mengecek apakah yang menyentuh area ini adalah The Runner (ber-tag "Player")
        if (collision.CompareTag("Player") && !hasPlayed)
        {
            audioSource.Play();
            hasPlayed = true; // Memastikan audio hanya terpicu satu kali
            Debug.Log("Audio Trigger 2D berhasil dipicu oleh The Runner!");
        }
    }
}