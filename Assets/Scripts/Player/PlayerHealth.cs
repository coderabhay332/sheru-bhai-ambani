using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Player health and armour. Armour absorbs most incoming damage first.
/// On death the player ragdolls and respawns after respawnDelay seconds.
/// </summary>
public class PlayerHealth : MonoBehaviour, IOnHIt, IAttackerAware
{
    public float maxHealth = 100f;
    public float maxArmor = 100f;
    [SerializeField] float currentHealth = 100f;
    [SerializeField] float armor = 0f;
    [Tooltip("Fraction of damage absorbed by armour while it lasts.")]
    [Range(0f, 1f)] public float armorAbsorption = 0.66f;
    public float respawnDelay = 3f;
    [Tooltip("Seconds of invulnerability after respawn.")]
    public float spawnProtection = 2f;
    [Tooltip("Health regenerates up to this fraction when not hit for regenDelay seconds.")]
    [Range(0f, 1f)] public float regenCap = 0.5f;
    public float regenDelay = 6f;
    public float regenPerSecond = 2f;

    public Transform respawnPoint;

    public float CurrentHealth => currentHealth;
    public float Armor => armor;
    public bool IsDead { get; private set; }
    public Transform LastAttacker { get; private set; }

    /// <summary>(current, max)</summary>
    public event Action<float, float> OnHealthChanged;
    /// <summary>(current, max)</summary>
    public event Action<float, float> OnArmorChanged;
    public event Action<float, Vector3> OnDamaged;
    public event Action OnDeath;
    public event Action OnRespawn;

    float lastHitTime = -999f;
    float invulnerableUntil;
    PlayerController controllerCache;
    Vector3 fallbackSpawn;

    // Resolved lazily: PlayerController may be added after this component.
    PlayerController controller => controllerCache != null ? controllerCache : (controllerCache = GetComponent<PlayerController>());

    void Awake()
    {
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
        fallbackSpawn = transform.position;
    }

    void Start() => Broadcast();

    void Update()
    {
        if (IsDead) return;
        if (Time.time - lastHitTime > regenDelay && currentHealth < maxHealth * regenCap)
        {
            currentHealth = Mathf.Min(maxHealth * regenCap, currentHealth + regenPerSecond * Time.deltaTime);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }
    }

    public void SetLastAttacker(Transform attacker) => LastAttacker = attacker;

    public void OnHit(float damage, Vector3 direction) => TakeDamage(damage, direction);

    public void TakeDamage(float amount) => TakeDamage(amount, Vector3.zero);

    public void TakeDamage(float amount, Vector3 direction)
    {
        if (IsDead || amount <= 0f || Time.time < invulnerableUntil) return;
        lastHitTime = Time.time;

        if (armor > 0f)
        {
            float absorbed = Mathf.Min(armor, amount * armorAbsorption);
            armor -= absorbed;
            amount -= absorbed;
            OnArmorChanged?.Invoke(armor, maxArmor);
        }

        currentHealth = Mathf.Max(0f, currentHealth - amount);
        OnDamaged?.Invoke(amount, direction);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (controller != null && amount > 0f) controller.PlayHitReaction(direction);
        if (currentHealth <= 0f) Die(direction);
    }

    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f) return;
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void AddArmor(float amount)
    {
        if (IsDead || amount <= 0f) return;
        armor = Mathf.Min(maxArmor, armor + amount);
        OnArmorChanged?.Invoke(armor, maxArmor);
    }

    public void Kill() => TakeDamage(currentHealth + armor + 1f, Vector3.up);

    void Die(Vector3 direction)
    {
        if (IsDead) return;
        IsDead = true;
        OnDeath?.Invoke();
        if (controller != null) controller.OnPlayerDied(direction);
        StartCoroutine(RespawnRoutine());
    }

    IEnumerator RespawnRoutine()
    {
        yield return new WaitForSeconds(respawnDelay);
        Vector3 pos = respawnPoint != null ? respawnPoint.position : fallbackSpawn;
        Quaternion rot = respawnPoint != null ? respawnPoint.rotation : Quaternion.identity;
        if (controller != null) controller.Respawn(pos, rot);
        else transform.SetPositionAndRotation(pos, rot);

        currentHealth = maxHealth;
        armor = 0f;
        IsDead = false;
        LastAttacker = null;
        invulnerableUntil = Time.time + spawnProtection;
        if (WantedSystem.Instance != null) WantedSystem.Instance.ClearWanted();
        Broadcast();
        OnRespawn?.Invoke();
    }

    void Broadcast()
    {
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        OnArmorChanged?.Invoke(armor, maxArmor);
    }

    public void SetSpawn(Vector3 pos) => fallbackSpawn = pos;
}
