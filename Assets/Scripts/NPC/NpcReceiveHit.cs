using Akshat;
using UnityEngine;

/// <summary>
/// Melee hit receiver on NPCs. Converts a player combo attack ID into damage, a side-aware hit
/// reaction animation and a pain sound, and forwards the damage to the NPC's IOnHIt (NPCBase/Enemy).
/// </summary>
public class NpcReceiveHit : MonoBehaviour
{
    public Animator animator;
    public bool isDead;
    AudioSource vocal;
    public AudioClip[] punchPainSound = new AudioClip[0];
    public PedNPCTree pedNPC;
    NPCBase npc;
    IOnHIt health;
    float recoveryTime;
    [HideInInspector] public bool hitByTouch;
    [HideInInspector] public CapsuleCollider touchBody;

    /// <summary>Animator state names for light hits (front, left, right, back).</summary>
    static readonly int[] smallReactions =
    {
        Animator.StringToHash("HitFront"), Animator.StringToHash("HitLeft"),
        Animator.StringToHash("HitRight"), Animator.StringToHash("HitBack"),
    };
    /// <summary>Animator state names for heavy hits (front, left, right, back).</summary>
    static readonly int[] bigReactions =
    {
        Animator.StringToHash("BigHitFront"), Animator.StringToHash("BigHitLeft"),
        Animator.StringToHash("BigHitRight"), Animator.StringToHash("BigHitBack"),
    };

    /// <summary>Damage dealt by each combo attack ID (see AdvancePlayerAttacks).</summary>
    static readonly float[] attackDamage = { 8f, 9f, 12f, 18f, 22f };

    Enemy enemy;

    void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        npc = GetComponentInParent<NPCBase>();
        if (pedNPC == null) pedNPC = npc as PedNPCTree;
        enemy = GetComponentInParent<Enemy>();
        health = GetComponentInParent<IOnHIt>();
        vocal = GetComponent<AudioSource>();
        if (touchBody == null) touchBody = GetComponent<CapsuleCollider>();
    }

    public void OnHitReceived(int _attackID) => OnHitReceived(_attackID, attackDamage[Mathf.Clamp(_attackID, 0, attackDamage.Length - 1)]);

    public void OnHitReceived(int _attackID, float _damage)
    {
        isDead = IsTargetDead();
        if (isDead || health == null) return;
        if (Time.time < recoveryTime && _attackID < 3) _damage *= 0.5f; // still reeling: lighter follow-ups

        var player = Player.Instance;
        Vector3 attackerPos = player != null ? player.transform.position : transform.position - transform.forward;
        int side = HitSide(attackerPos);
        bool heavy = _attackID >= 3 || _damage >= 15f;
        PlayReaction(heavy ? bigReactions[side] : smallReactions[side]);

        if (punchPainSound != null && punchPainSound.Length > 0)
        {
            var clip = punchPainSound[Random.Range(0, punchPainSound.Length)];
            if (clip != null)
            {
                if (vocal != null) vocal.PlayOneShot(clip);
                else AudioSource.PlayClipAtPoint(clip, transform.position);
            }
        }

        if (player != null && health is IAttackerAware aware) aware.SetLastAttacker(player.transform);
        Vector3 dir = transform.position - attackerPos;
        dir.y = 0f;
        dir = dir.sqrMagnitude > 0.001f ? dir.normalized : -transform.forward;
        if (heavy) dir += Vector3.up * 0.3f;
        health.OnHit(_damage, dir);
        recoveryTime = Time.time + (heavy ? 1.2f : 0.5f);
        isDead = IsTargetDead();
    }

    /// <summary>0 = front, 1 = left, 2 = right, 3 = back, relative to this NPC.</summary>
    int HitSide(Vector3 attackerPosition)
    {
        Vector3 to = attackerPosition - transform.position;
        to.y = 0f;
        if (to.sqrMagnitude < 0.0001f) return 0;
        float angle = Vector3.SignedAngle(transform.forward, to, Vector3.up);
        if (Mathf.Abs(angle) <= 45f) return 0;
        if (Mathf.Abs(angle) >= 135f) return 3;
        return angle < 0f ? 1 : 2;
    }

    public void ReceiveHit(int _attackID)
    {
        hitByTouch = true;
        OnHitReceived(_attackID);
    }

    void PlayReaction(int stateHash)
    {
        if (animator == null || !animator.isActiveAndEnabled) return;
        if (animator.HasState(0, stateHash)) animator.CrossFadeInFixedTime(stateHash, 0.08f, 0);
        else animator.SafeSetTrigger(AnimParams.Hit);
    }

    bool IsTargetDead()
    {
        if (npc != null) return npc.IsDead;
        if (enemy != null) return enemy.IsDead;
        return false;
    }
}
