using Akshat;
using UnityEngine;

/// <summary>
/// Unarmed combo fighting for the player: a four-step punch/kick chain with queued presses,
/// target selection (sphere cast, then closest NPC), auto-facing the target, stepping in with
/// root motion when the target is a few metres away and timed hand/foot hit checks.
/// </summary>
public class AdvancePlayerAttacks : MonoBehaviour
{
    bool isPlayerSetup;
    Animator _animator;
    public bool combatMode;
    public NpcReceiveHit targetToFight;
    bool isPunching;
    public LayerMask combatMask = ~0;
    int attackLayerIndex;
    [Tooltip("Player speed above which combo moves do not step forward.")]
    public float magnitudeThreshold = 4f;
    [Tooltip("Seconds after the last move before combat mode ends.")]
    public float delayTime = 1.5f;
    Transform hips;
    float rotationTime;
    public float maxRotationTime = 0.25f;
    MeleeSound meleeSound;
    public bool preventAttack;
    float elapsedTime;
    public int attackIndex;

    static readonly int[] comboStates =
    {
        Animator.StringToHash("Punch1"), Animator.StringToHash("Punch2"),
        Animator.StringToHash("Punch3"), Animator.StringToHash("Kick1"),
    };
    static readonly HumanBodyBones[] comboBones =
    {
        HumanBodyBones.RightHand, HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.RightFoot,
    };
    static readonly HumanBodyBones[] comboTargetBones =
    {
        HumanBodyBones.Head, HumanBodyBones.Chest, HumanBodyBones.Head, HumanBodyBones.Hips,
    };
    static readonly int[] comboAttackIDs = { 0, 1, 2, 3 };

    [Tooltip("Earliest time (s) after each move starts at which the next press is accepted.")]
    public float[] comboWaitTimes = { 0.35f, 0.35f, 0.45f, 0.6f };
    [Tooltip("Time (s) into each move when the hit lands.")]
    public float[] comboHitDelays = { 0.15f, 0.15f, 0.2f, 0.3f };

    int comboStep;
    bool comboPressQueued;
    bool punchStepsForward;
    const float stepInRange = 3f;
    float targetBodyExtra = 0.35f;
    NpcReceiveHit currentTargetToFight;

    bool hitDoneThisStep;
    float lastMoveEnd;
    CharacterController characterController;

    static bool UsesPlayerRigidbody
    {
        get
        {
            var p = Player.Instance;
            if (p == null) return false;
            var rb = p.GetComponent<Rigidbody>();
            return rb != null && !rb.isKinematic;
        }
    }

    void Awake()
    {
        _animator = GetComponentInChildren<Animator>();
        meleeSound = GetComponent<MeleeSound>();
        characterController = GetComponent<CharacterController>();
        if (_animator != null)
        {
            int layer = _animator.GetLayerIndex("Attack");
            attackLayerIndex = layer >= 0 ? layer : 0;
            if (_animator.isHuman) hips = _animator.GetBoneTransform(HumanBodyBones.Hips);
            isPlayerSetup = true;
        }
    }

    void OnEnable()
    {
        Player.PlayerSetupCompleted += OnCompletePlayerSetup;
        var p = Player.Instance;
        if (p != null && p.IsSetupComplete) OnCompletePlayerSetup(p.playerRequirements);
    }

    void OnDisable()
    {
        Player.PlayerSetupCompleted -= OnCompletePlayerSetup;
        isPunching = false;
        comboPressQueued = false;
    }

    void OnCompletePlayerSetup(PlayerRequirements playerRequirements)
    {
        if (playerRequirements == null || !playerRequirements.transform.IsChildOf(transform)) return;
        _animator = playerRequirements.TPS_animator != null ? playerRequirements.TPS_animator : _animator;
        hips = playerRequirements.hips;
        if (_animator != null)
        {
            int layer = _animator.GetLayerIndex("Attack");
            attackLayerIndex = layer >= 0 ? layer : 0;
        }
        isPlayerSetup = _animator != null;
        if (meleeSound == null) meleeSound = GetComponent<MeleeSound>();
    }

    void Update()
    {
        if (!isPlayerSetup) return;
        if (!isPunching)
        {
            if (combatMode && Time.time - lastMoveEnd > delayTime)
            {
                combatMode = false;
                targetToFight = null;
                currentTargetToFight = null;
            }
            return;
        }

        elapsedTime += Time.deltaTime;
        CheckPunch();
        if (!UsesPlayerRigidbody) ApplyRotationToPlayer(Time.deltaTime);

        float wait = Get(comboWaitTimes, comboStep, 0.4f);
        if (comboPressQueued && elapsedTime >= wait)
        {
            StartComboMove((comboStep + 1) % comboStates.Length);
            return;
        }
        // Chain window closes a little after the wait time.
        if (elapsedTime >= wait + 0.35f)
        {
            isPunching = false;
            comboStep = 0;
            lastMoveEnd = Time.time;
        }
    }

    void FixedUpdate()
    {
        if (isPunching && UsesPlayerRigidbody) ApplyRotationToPlayer(Time.fixedDeltaTime);
    }

    public NpcReceiveHit GetTargetToFightBySphereCast()
    {
        Vector3 origin = transform.position + Vector3.up * 1.1f;
        var hits = Physics.SphereCastAll(origin, 0.6f, transform.forward, stepInRange, combatMask, QueryTriggerInteraction.Collide);
        NpcReceiveHit best = null;
        float bestDist = float.MaxValue;
        foreach (var h in hits)
        {
            if (h.collider.transform.IsChildOf(transform)) continue;
            if (!IsFightTarget(h.collider.transform)) continue;
            if (h.distance < bestDist)
            {
                bestDist = h.distance;
                best = h.collider.GetComponentInParent<NpcReceiveHit>();
            }
        }
        return best;
    }

    static bool IsFightTarget(Transform t)
    {
        if (t == null) return false;
        var r = t.GetComponentInParent<NpcReceiveHit>();
        if (r == null || !r.isActiveAndEnabled) return false;
        var npc = r.GetComponentInParent<NPCBase>();
        if (npc != null) return !npc.IsDead;
        var enemy = r.GetComponentInParent<Enemy>();
        return enemy == null || !enemy.IsDead;
    }

    NpcReceiveHit FindClosestNPC()
    {
        var cols = Physics.OverlapSphere(transform.position, stepInRange + 1f, combatMask, QueryTriggerInteraction.Collide);
        NpcReceiveHit best = null;
        float bestScore = float.MaxValue;
        foreach (var c in cols)
        {
            if (c.transform.IsChildOf(transform) || !IsFightTarget(c.transform)) continue;
            var r = c.GetComponentInParent<NpcReceiveHit>();
            Vector3 to = r.transform.position - transform.position;
            to.y = 0f;
            float dist = to.magnitude;
            float facing = dist > 0.01f ? Vector3.Dot(transform.forward, to / dist) : 1f;
            if (facing < -0.2f) continue; // ignore NPCs behind the player
            float score = dist * (1.5f - facing);
            if (score < bestScore) { bestScore = score; best = r; }
        }
        return best;
    }

    public NpcReceiveHit GetTargetToFight()
    {
        var t = GetTargetToFightBySphereCast();
        if (t == null) t = FindClosestNPC();
        if (t != null)
        {
            var cap = t.GetComponentInParent<CapsuleCollider>();
            targetBodyExtra = cap != null ? cap.radius : 0.35f;
        }
        return t;
    }

    /// <summary>Attack button: starts a combo, or queues the next move of a running one.</summary>
    public void Attack()
    {
        if (preventAttack || !isPlayerSetup) return;
        var p = Player.Instance;
        if (p != null && (p.playerInsideCar || p.died)) return;
        if (!isPunching) StartComboMove(Time.time - lastMoveEnd < 0.3f ? (comboStep + 1) % comboStates.Length : 0);
        else comboPressQueued = true;
    }

    void StartComboMove(int step)
    {
        comboStep = Mathf.Clamp(step, 0, comboStates.Length - 1);
        comboPressQueued = false;
        isPunching = true;
        combatMode = true;
        elapsedTime = 0f;
        rotationTime = 0f;
        hitDoneThisStep = false;
        attackIndex = comboAttackIDs[comboStep];

        targetToFight = GetTargetToFight();
        currentTargetToFight = targetToFight;
        var p = Player.Instance;
        bool fast = p != null && p.currSpeed > magnitudeThreshold;
        punchStepsForward = !fast && TargetInStepInRange();

        if (_animator != null)
        {
            int state = comboStates[comboStep];
            if (_animator.HasState(attackLayerIndex, state)) _animator.CrossFadeInFixedTime(state, 0.05f, attackLayerIndex);
            else _animator.SafeSetTrigger(comboStep == 3 ? AnimParams.Kick : AnimParams.Punch);
        }
    }

    bool TargetInStepInRange()
    {
        if (currentTargetToFight == null) return false;
        Vector3 to = currentTargetToFight.transform.position - transform.position;
        to.y = 0f;
        float d = to.magnitude - targetBodyExtra;
        return d > 0.9f && d <= stepInRange;
    }

    /// <summary>Moves the player toward the target during a stepping move (from animator root motion or code).</summary>
    public void OnPunchRootMotion(Vector3 deltaPosition)
    {
        if (!punchStepsForward || currentTargetToFight == null) return;
        Vector3 to = currentTargetToFight.transform.position - transform.position;
        to.y = 0f;
        float remaining = to.magnitude - targetBodyExtra - 0.7f;
        if (remaining <= 0f) { punchStepsForward = false; return; }
        float step = Mathf.Min(Mathf.Max(deltaPosition.magnitude, 4f * Time.deltaTime), remaining);
        Vector3 move = to.normalized * step;
        if (characterController != null && characterController.enabled) characterController.Move(move);
        else transform.position += move;
    }

    void CheckPunch()
    {
        if (punchStepsForward) OnPunchRootMotion(Vector3.zero);
        if (hitDoneThisStep || elapsedTime < Get(comboHitDelays, comboStep, 0.15f)) return;
        hitDoneThisStep = true;
        Vector3 hand = transform.position + Vector3.up * 1.2f + transform.forward * 0.6f;
        if (_animator != null && _animator.isHuman)
        {
            var bone = _animator.GetBoneTransform(comboBones[comboStep]);
            if (bone != null) hand = bone.position;
        }
        CheckTouchHit(hand);
    }

    void CheckTouchHit(Vector3 handPosition)
    {
        NpcReceiveHit hit = null;
        // The locked target is hit if within reach of the body, even if the hand bone lags the animation.
        if (currentTargetToFight != null && IsFightTarget(currentTargetToFight.transform))
        {
            Vector3 to = currentTargetToFight.transform.position - transform.position;
            to.y = 0f;
            if (to.magnitude - targetBodyExtra <= 1.3f && Vector3.Dot(transform.forward, to.normalized) > 0.3f) hit = currentTargetToFight;
        }
        if (hit == null)
        {
            var cols = Physics.OverlapSphere(handPosition + transform.forward * 0.25f, 0.5f, combatMask, QueryTriggerInteraction.Collide);
            foreach (var c in cols)
            {
                if (c.transform.IsChildOf(transform) || !IsFightTarget(c.transform)) continue;
                hit = c.GetComponentInParent<NpcReceiveHit>();
                break;
            }
            if (hit == null)
            {
                // Enemies or animals without an NpcReceiveHit still take the punch.
                foreach (var c in cols)
                {
                    if (c.transform.IsChildOf(transform)) continue;
                    if (HitUtility.TryHit(c, 8f + comboStep * 3f, transform.forward, transform))
                    {
                        if (meleeSound != null) meleeSound.PlaySound(comboStep == 3 ? SoundType.Kick : SoundType.Punch);
                        return;
                    }
                }
                return;
            }
        }
        PunchMessage(hit, attackIndex);
    }

    void PunchMessage(NpcReceiveHit targetToFight, int attackIndex)
    {
        if (targetToFight == null) return;
        targetToFight.OnHitReceived(attackIndex);
        if (meleeSound == null) meleeSound = GetComponent<MeleeSound>();
        if (meleeSound != null)
        {
            var bone = comboTargetBones[Mathf.Clamp(comboStep, 0, comboTargetBones.Length - 1)];
            meleeSound.PlaySound(comboStep == 3 ? SoundType.Kick : bone == HumanBodyBones.Head ? SoundType.PunchFace : SoundType.Punch);
        }
        var p = Player.Instance;
        if (p != null && p.punchClip != null && p.mainAudioSource != null && meleeSound == null) p.mainAudioSource.PlayOneShot(p.punchClip);
    }

    void ApplyRotationToPlayer(float deltaTime)
    {
        if (currentTargetToFight == null || rotationTime >= maxRotationTime) return;
        rotationTime += deltaTime;
        Vector3 to = currentTargetToFight.transform.position - transform.position;
        to.y = 0f;
        if (to.sqrMagnitude < 0.0001f) return;
        float k = Mathf.Clamp01(rotationTime / Mathf.Max(0.01f, maxRotationTime));
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), k);
    }

    static float Get(float[] a, int i, float fallback) => a != null && i >= 0 && i < a.Length ? a[i] : fallback;
}
