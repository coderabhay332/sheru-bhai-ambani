using UnityEngine;

/// <summary>
/// Converts big impacts into damage and knockdowns: fall damage on landing,
/// and ragdoll knockdown when a single hit (e.g. being run over) is heavy.
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class PlayerImpactCheck : MonoBehaviour
{
    [Tooltip("Downward speed (m/s) at which fall damage starts.")]
    public float safeFallSpeed = 12f;
    public float damagePerMs = 9f;
    [Tooltip("Downward speed above which landing is always fatal.")]
    public float lethalFallSpeed = 30f;
    [Tooltip("Single hit damage that knocks the player down.")]
    public float knockdownDamage = 25f;
    public float knockdownDuration = 1.6f;
    public AudioClip landSound;

    PlayerController controller;
    PlayerHealth health;
    bool wasGrounded = true;
    float peakFallSpeed;

    void Awake()
    {
        controller = GetComponent<PlayerController>();
        health = GetComponent<PlayerHealth>();
    }

    void OnEnable()
    {
        if (health != null) health.OnDamaged += HandleDamaged;
    }

    void OnDisable()
    {
        if (health != null) health.OnDamaged -= HandleDamaged;
    }

    void LateUpdate()
    {
        if (controller.State != PlayerController.PlayerState.OnFoot && controller.State != PlayerController.PlayerState.Rolling)
        {
            wasGrounded = true;
            peakFallSpeed = 0f;
            return;
        }

        bool grounded = controller.IsGrounded;
        if (!grounded) peakFallSpeed = Mathf.Max(peakFallSpeed, -controller.VerticalVelocity);

        if (grounded && !wasGrounded)
        {
            if (peakFallSpeed >= lethalFallSpeed) health.TakeDamage(health.CurrentHealth + health.Armor + 1f, Vector3.down);
            else if (peakFallSpeed > safeFallSpeed)
            {
                health.TakeDamage((peakFallSpeed - safeFallSpeed) * damagePerMs, Vector3.down);
                if (landSound != null) AudioSource.PlayClipAtPoint(landSound, transform.position);
            }
            peakFallSpeed = 0f;
        }
        wasGrounded = grounded;
    }

    void HandleDamaged(float amount, Vector3 direction)
    {
        if (health.IsDead || amount < knockdownDamage) return;
        if (direction.sqrMagnitude < 0.01f) return;
        controller.Knockdown(direction.normalized, knockdownDuration);
    }
}
