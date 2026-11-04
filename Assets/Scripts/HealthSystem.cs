using System;
using UnityEngine;

/// <summary>
/// Menyimpan dan mengatur nilai health sebuah GameObject.
/// </summary>
public class HealthSystem : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField, Min(0f)] private float maxHealth = 100f;
    [SerializeField, Min(0f)] private float currentHealth = 100f;

    /// <summary>
    /// Dipanggil setelah health berubah dengan nilai current health dan max health.
    /// </summary>
    public event Action<float, float> OnHealthChanged;

    private void Awake()
    {
        NormalizeHealth();
    }

    private void OnValidate()
    {
        NormalizeHealth();
    }

    /// <summary>
    /// Menjaga health agar selalu berada di antara 0 dan maxHealth.
    /// </summary>
    private void NormalizeHealth()
    {
        maxHealth = Mathf.Max(0f, maxHealth);
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
    }

    /// <summary>
    /// Mengurangi health. Nilai nol atau negatif diabaikan.
    /// </summary>
    public void TakeDamage(float amount)
    {
        if (amount <= 0f || float.IsNaN(amount))
        {
            return;
        }

        float previousHealth = currentHealth;
        currentHealth = Mathf.Max(0f, currentHealth - amount);

        if (previousHealth != currentHealth)
        {
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }
    }

    /// <summary>
    /// Menambah health hingga batas maxHealth. Nilai nol atau negatif diabaikan.
    /// </summary>
    public void Heal(float amount)
    {
        if (amount <= 0f || float.IsNaN(amount))
        {
            return;
        }

        float previousHealth = currentHealth;
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);

        if (previousHealth != currentHealth)
        {
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }
    }
}