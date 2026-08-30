using System.Collections.Generic;
using Managers;
using UnityEngine;
using WitchGame.Managers;

public class WitchHealth : MonoBehaviour, IDamageable
{
    [Header("Health Settings")]
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private float damageCooldown = 0.5f;

    [Header("Wave Progression")]
    [SerializeField] private bool healToFullOnNewWave = true;
    [SerializeField] private WaveManager waveManager;

    [Header("Audio Feedback")]
    [SerializeField] private AudioClip damageAudioClip;
    [SerializeField] private AudioClip[] damageAudioClips;
    [SerializeField] private bool randomizeDamagePitch = true;
    [SerializeField, Range(0f, 1f)] private float damageAudioVolume = 1f;

    private int currentHealth;
    private float lastDamageTime = -999f;

    public int MaxHealth => maxHealth;
    public int CurrentHealth => currentHealth;
    public float DamageCooldown => damageCooldown;
    public bool CanTakeDamage => Time.time >= lastDamageTime + damageCooldown;
    public bool IsDead => currentHealth <= 0;
    public AudioClip DamageAudioClip => damageAudioClip;
    public IReadOnlyList<AudioClip> DamageAudioClips => damageAudioClips;

    public event System.Action<int> OnDamageTaken;
    public event System.Action<int> OnHealthChanged;
    public event System.Action OnWitchDeath;

    private void Awake()
    {
        currentHealth = maxHealth;
        FindDependencies();
    }

    private void OnEnable()
    {
        FindDependencies();
        SubscribeWaveEvents();
    }

    private void OnDisable()
    {
        UnsubscribeWaveEvents();
    }

    public void TakeDamage(int damageAmount)
    {
        if (currentHealth <= 0)
        {
            return;
        }

        if (Time.time < lastDamageTime + damageCooldown)
        {
            return;
        }

        lastDamageTime = Time.time;
        currentHealth -= damageAmount;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);

        Debug.Log($"Witch took {damageAmount} damage! Current health: {currentHealth}");

        PlayDamageAudio();

        OnDamageTaken?.Invoke(damageAmount);
        OnHealthChanged?.Invoke(currentHealth);

        if (currentHealth <= 0)
        {
            OnWitchDeath?.Invoke();
            Die();
        }
    }

    public void Heal(int healAmount)
    {
        if (currentHealth <= 0 || healAmount <= 0)
        {
            return;
        }

        currentHealth = Mathf.Clamp(currentHealth + healAmount, 0, maxHealth);
        OnHealthChanged?.Invoke(currentHealth);
    }

    public void RestoreFullHealth()
    {
        if (currentHealth <= 0)
        {
            return;
        }

        currentHealth = maxHealth;
        OnHealthChanged?.Invoke(currentHealth);
    }

    public void SetWaveManager(WaveManager manager)
    {
        UnsubscribeWaveEvents();
        waveManager = manager;

        if (enabled)
        {
            SubscribeWaveEvents();
        }
    }

    private void PlayDamageAudio()
    {
        AudioClip clipToPlay = null;

        if (damageAudioClips != null && damageAudioClips.Length > 0)
        {
            int randomIndex = Random.Range(0, damageAudioClips.Length);
            clipToPlay = damageAudioClips[randomIndex];
        }

        if (clipToPlay == null)
        {
            clipToPlay = damageAudioClip;
        }

        if (clipToPlay == null)
        {
            return;
        }

        if (AudioManager.Instance != null)
        {
            if (randomizeDamagePitch)
            {
                AudioManager.Instance.PlaySFXClipRandomPitch(clipToPlay, transform, damageAudioVolume);
            }
            else
            {
                AudioManager.Instance.PlaySFXClip(clipToPlay, transform, damageAudioVolume);
            }
        }
        else
        {
            AudioSource.PlayClipAtPoint(clipToPlay, transform.position, damageAudioVolume);
        }
    }

    private void FindDependencies()
    {
        if (waveManager == null)
        {
            waveManager = FindFirstObjectByType<WaveManager>();
        }
    }

    private void SubscribeWaveEvents()
    {
        if (waveManager == null)
        {
            return;
        }

        waveManager.OnWaveStarted -= HandleWaveStarted;
        waveManager.OnWaveStarted += HandleWaveStarted;
    }

    private void UnsubscribeWaveEvents()
    {
        if (waveManager != null)
        {
            waveManager.OnWaveStarted -= HandleWaveStarted;
        }
    }

    private void HandleWaveStarted(int waveIndex)
    {
        if (healToFullOnNewWave)
        {
            RestoreFullHealth();
        }
    }

    private void Die()
    {
        Debug.Log("The Witch has been defeated!");
    }
}
