using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Smoothly walks the player to a vehicle's door (optionally through extra path points)
/// and then slides them into the seat. Targets are re-sampled every frame, so a slowly
/// rolling vehicle is still reached correctly.
/// </summary>
public class MovePlayerToCarLocation : MonoBehaviour
{
    public VehicleBase targetCar;
    public Transform[] enterPoints;
    [Tooltip("Seconds to walk from the start to the door.")]
    public float duration = 0.6f;
    [Tooltip("Seconds per extra path point.")]
    public float extraPointDuration = 0.35f;
    [Tooltip("Seconds to slide from the door into the seat.")]
    public float seatDuration = 0.35f;
    [Tooltip("Distance under which the door walk is skipped.")]
    public float snapDistance = 0.15f;

    public bool IsMoving { get; private set; }
    public float Progress { get; private set; }

    Animator animator;
    CharacterController cc;
    Coroutine routine;
    Action onComplete;

    void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        cc = GetComponent<CharacterController>();
    }

    /// <summary>Starts moving the player into <paramref name="car"/>. Calls <paramref name="completed"/> when seated.</summary>
    public void Begin(VehicleBase car, Action completed)
    {
        Cancel();
        targetCar = car;
        enterPoints = car != null ? car.enterExtraPoints : null;
        onComplete = completed;
        routine = StartCoroutine(FluidMoveToCar());
    }

    public void Cancel()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
        if (IsMoving && cc != null) cc.enabled = true;
        IsMoving = false;
    }

    IEnumerator FluidMoveToCar()
    {
        IsMoving = true;
        Progress = 0f;
        if (cc != null) cc.enabled = false;

        if (enterPoints != null && enterPoints.Length > 0)
            yield return FluidMoveToCarExtraPoint1();

        if (targetCar == null) { Finish(false); yield break; }

        // Walk to the door.
        Transform door = targetCar.enterPoint;
        Vector3 startPos = transform.position;
        Quaternion startRot = transform.rotation;
        float dist = Vector3.Distance(startPos, door.position);
        float walkTime = dist < snapDistance ? 0f : duration * Mathf.Clamp(dist / 2f, 0.5f, 2f);
        float t = 0f;
        while (t < walkTime)
        {
            if (targetCar == null) { Finish(false); yield break; }
            t += Time.deltaTime;
            float k = Smooth(t / walkTime);
            transform.position = Vector3.Lerp(startPos, door.position, k);
            Vector3 face = (targetCar.seatPoint.position - transform.position);
            face.y = 0f;
            if (face.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(startRot, Quaternion.LookRotation(face), k);
            SetAnimSpeed(2f);
            Progress = 0.5f * k;
            yield return null;
        }
        SetAnimSpeed(0f);

        // Slide into the seat.
        Transform seat = targetCar.seatPoint;
        startPos = transform.position;
        startRot = transform.rotation;
        t = 0f;
        while (t < seatDuration)
        {
            if (targetCar == null) { Finish(false); yield break; }
            t += Time.deltaTime;
            float k = Smooth(t / seatDuration);
            transform.position = Vector3.Lerp(startPos, seat.position, k);
            transform.rotation = Quaternion.Slerp(startRot, seat.rotation, k);
            Progress = 0.5f + 0.5f * k;
            yield return null;
        }

        transform.SetPositionAndRotation(seat.position, seat.rotation);
        Finish(true);
    }

    /// <summary>Walks through each extra enter point in order (e.g. around the bonnet to the far door).</summary>
    IEnumerator FluidMoveToCarExtraPoint1()
    {
        for (int i = 0; i < enterPoints.Length; i++)
        {
            Transform p = enterPoints[i];
            if (p == null) continue;
            Vector3 startPos = transform.position;
            Quaternion startRot = transform.rotation;
            float t = 0f;
            while (t < extraPointDuration)
            {
                t += Time.deltaTime;
                float k = Smooth(t / extraPointDuration);
                transform.position = Vector3.Lerp(startPos, p.position, k);
                Vector3 dir = p.position - startPos;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.001f)
                    transform.rotation = Quaternion.Slerp(startRot, Quaternion.LookRotation(dir), k * 2f);
                SetAnimSpeed(2f);
                yield return null;
            }
        }
    }

    void Finish(bool success)
    {
        IsMoving = false;
        routine = null;
        Progress = success ? 1f : 0f;
        if (!success && cc != null) cc.enabled = true;
        var cb = onComplete;
        onComplete = null;
        if (success) cb?.Invoke();
    }

    void SetAnimSpeed(float s)
    {
        animator.SafeSetFloat(AnimParams.Speed, s);
    }

    static float Smooth(float x)
    {
        x = Mathf.Clamp01(x);
        return x * x * (3f - 2f * x);
    }
}
