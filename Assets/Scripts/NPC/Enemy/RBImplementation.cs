using System;
using System.Collections;
using System.Collections.Generic;
using Akshat;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Ragdoll switch for Enemy NPCs. Child rigidbodies are kept kinematic while animated; on impact
/// the animator and agent are disabled and the bones receive an impulse. After a delay the NPC
/// either gets up again or, if dead, is returned to the NPC pool.
/// </summary>
public class RBImplementation : MonoBehaviour
{
    Rigidbody[] _ragdollsRigidbodies;
    Animator animator;
    NavMeshAgent agent;
    public Player playerScript;
    AudioSource audioSource;
    public CapsuleCollider capsuleCollider;
    bool beingAttacked;
    bool knockedDown;
    public bool isMale = true;
    public bool isDriver;
    bool isPoliceNPC;

    [Tooltip("Seconds on the ground before getting up (or being despawned when dead).")]
    public float groundTime = 4f;

    public bool IsKnockedDown => knockedDown;

    Enemy enemy;
    Coroutine delayRoutine;
    Coroutine fallbackRoutine;

    void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        agent = GetComponent<NavMeshAgent>();
        audioSource = GetComponent<AudioSource>();
        enemy = GetComponent<Enemy>();
        if (capsuleCollider == null) capsuleCollider = GetComponent<CapsuleCollider>();
        var root = GetComponent<Rigidbody>();
        var list = new List<Rigidbody>();
        foreach (var rb in GetComponentsInChildren<Rigidbody>(true))
            if (rb != root) list.Add(rb);
        _ragdollsRigidbodies = list.ToArray();
        SetRagdoll(false);
    }

    void OnEnable()
    {
        knockedDown = false;
        beingAttacked = false;
        SetRagdoll(false);
    }

    void Start()
    {
        if (playerScript == null) playerScript = Player.Find();
        isPoliceNPC = enemy != null && enemy.nPCRole == NPCRole.Police;
        if (enemy != null) isDriver = enemy.nPCRole == NPCRole.Driver;
    }

    void SetRagdoll(bool on)
    {
        if (_ragdollsRigidbodies == null) return;
        foreach (var rb in _ragdollsRigidbodies)
        {
            if (rb == null) continue;
            rb.isKinematic = !on;
            rb.detectCollisions = on;
            if (!on) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
        }
    }

    /// <summary>Launches the NPC with <paramref name="velocity"/> (vehicle hits). Returns false if already down.</summary>
    public bool FlyAway(Vector3 velocity)
    {
        if (knockedDown) return false;
        EnableRagdoll(transform.position - velocity.normalized, velocity.magnitude);
        if (_ragdollsRigidbodies.Length > 0)
            foreach (var rb in _ragdollsRigidbodies) rb.AddForce(velocity * 0.5f, ForceMode.VelocityChange);
        return true;
    }

    /// <summary>Turns the NPC into a ragdoll pushed away from <paramref name="sourcePoint"/>.</summary>
    public void EnableRagdoll(Nullable<Vector3> sourcePoint, float impulseStrength = 10f)
    {
        if (knockedDown) return;
        knockedDown = true;
        beingAttacked = true;
        if (agent != null && agent.enabled)
        {
            if (agent.isOnNavMesh) agent.ResetPath();
            agent.enabled = false;
        }
        Vector3 from = sourcePoint ?? (transform.position - transform.forward);
        Vector3 dir = transform.position + Vector3.up - from;
        dir = dir.sqrMagnitude > 0.001f ? dir.normalized : -transform.forward;

        if (_ragdollsRigidbodies.Length > 0)
        {
            if (animator != null) animator.enabled = false;
            if (capsuleCollider != null) capsuleCollider.enabled = false;
            SetRagdoll(true);
            foreach (var rb in _ragdollsRigidbodies) rb.AddForce(dir * impulseStrength, ForceMode.Impulse);
        }
        else
        {
            // No ragdoll bones: play the thrown animation and slide back.
            animator.SafeSetTrigger(AnimParams.Thrown);
            animator.SafeSetBool(AnimParams.Dead, true);
            if (fallbackRoutine != null) StopCoroutine(fallbackRoutine);
            fallbackRoutine = StartCoroutine(Knockback(new Vector3(dir.x, 0f, dir.z) * Mathf.Min(impulseStrength * 0.15f, 6f)));
        }

        PlayScream();
        if (delayRoutine != null) StopCoroutine(delayRoutine);
        delayRoutine = StartCoroutine(DisableNPCAfterDelay());
    }

    IEnumerator Knockback(Vector3 offset)
    {
        Vector3 start = transform.position;
        Vector3 end = start + offset;
        if (NavMesh.SamplePosition(end, out var hit, 2f, NavMesh.AllAreas)) end = hit.position;
        float t = 0f;
        while (t < 0.45f)
        {
            t += Time.deltaTime;
            transform.position = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, t / 0.45f));
            yield return null;
        }
        fallbackRoutine = null;
    }

    void PlayScream()
    {
        if (playerScript == null) return;
        var clip = isMale ? playerScript.maleScreamClip : playerScript.femaleScreamClip;
        if (clip == null) return;
        if (audioSource != null) audioSource.PlayOneShot(clip);
        else AudioSource.PlayClipAtPoint(clip, transform.position);
    }

    /// <summary>Restores animation control, standing the root where the hips landed.</summary>
    public void DisableRagdoll()
    {
        if (!knockedDown) return;
        Vector3 pos = transform.position;
        if (_ragdollsRigidbodies.Length > 0 && animator != null && animator.isHuman)
        {
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            if (hips != null) pos = new Vector3(hips.position.x, transform.position.y, hips.position.z);
        }
        SetRagdoll(false);
        if (animator != null) animator.enabled = true;
        animator.SafeSetBool(AnimParams.Dead, false);
        if (capsuleCollider != null) capsuleCollider.enabled = true;
        transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        if (NavMesh.SamplePosition(pos + Vector3.up, out var hit, 4f, NavMesh.AllAreas))
        {
            transform.position = hit.position;
            if (agent != null) { agent.enabled = true; agent.Warp(hit.position); }
        }
        else transform.position = pos;
        knockedDown = false;
        beingAttacked = false;
    }

    IEnumerator DisableNPCAfterDelay(bool skip = false)
    {
        if (!skip) yield return new WaitForSeconds(groundTime);
        delayRoutine = null;
        if (enemy == null) { gameObject.SetActive(false); yield break; }
        if (enemy.health <= 0f)
        {
            if (enemy.nPCManager != null) enemy.nPCManager.DeactiveNPC(gameObject);
            else gameObject.SetActive(false);
            yield break;
        }
        enemy.stateMachine.ChangeState(enemy.gettingUpState, true);
    }

    void OnDisable()
    {
        if (delayRoutine != null) { StopCoroutine(delayRoutine); delayRoutine = null; }
        if (fallbackRoutine != null) { StopCoroutine(fallbackRoutine); fallbackRoutine = null; }
        if (knockedDown) DisableRagdoll();
    }
}
