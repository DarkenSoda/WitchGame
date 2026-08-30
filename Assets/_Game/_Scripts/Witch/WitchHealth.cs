using UnityEngine;
using UnityEngine.UI;

public class WitchHealth : MonoBehaviour, IDamageable
{
    [Header("Health Settings")]
    [SerializeField] private int maxHealth = 100;
    private int currentHealth;

    public int MaxHealth => maxHealth;
    public int CurrentHealth => currentHealth;
    public event System.Action<int> OnDamageTaken;
    public event System.Action<int> OnHealthChanged;
    public event System.Action OnWitchDeath;

    private void Start()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(int damageAmount)
    {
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

    private void Die()
    {
        Debug.Log("The Witch has been defeated!");
    }
}
