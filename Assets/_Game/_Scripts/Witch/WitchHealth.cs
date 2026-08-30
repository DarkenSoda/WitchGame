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

    private int currentHealth;
    private float lastDamageTime = -999f;

    public int MaxHealth => maxHealth;
    public int CurrentHealth => currentHealth;
    public float DamageCooldown => damageCooldown;
    public bool CanTakeDamage => Time.time >= lastDamageTime + damageCooldown;
    public bool IsDead => currentHealth <= 0;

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
