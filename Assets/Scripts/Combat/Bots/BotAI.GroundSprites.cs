using System;
using UnityEngine;

public partial class BotAI
{
    private enum ScoutPose { Walk, Scan, FastWalk, Hit }
    private enum FencingPose { Idle, SwordUp, Walk, SwordDown, Ready, Attack, Hit }

    [Header("Scout")]
    [SerializeField, Min(0.1f)] private float scoutAggroRadius = 7.5f;

    [Header("Fencing Bot")]
    [Tooltip("Detection radius in world units. One default map tile is one unit.")]
    [SerializeField, Min(0.1f)] private float fencingAggroRadius = 7.5f;
    [SerializeField, Min(0.05f)] private float fencingIdleDuration = 0.8f;
    [SerializeField, Min(0.05f)] private float fencingWalkDuration = 1.4f;
    [SerializeField, Min(0.05f)] private float fencingReadyDuration = 0.3f;
    [SerializeField, Min(0.05f)] private float fencingAttackDuration = 0.32f;
    [SerializeField, Min(0.1f)] private float fencingLungeDistance = 4f;
    [SerializeField] private Vector2 fencingStrikeOffset = new Vector2(0.75f, 0.2f);
    [SerializeField] private Vector2 fencingStrikeSize = new Vector2(1.4f, 1.2f);

    private static Sprite[][] scoutFrames;
    private static Sprite[][] fencingFrames;
    private readonly Collider2D[] fencingHitResults = new Collider2D[8];
    private FencingPose fencingPose;
    private bool fencingRecovering;
    private bool fencingHitLanded;
    private float fencingElapsed;
    private float fencingLungeStartX;
    private float fencingLastStrikeX;
    private float scoutWalkElapsed;

    private void InitializeGroundBotSprites()
    {
        if (type == BotType.Scout)
        {
            if (scoutFrames == null)
                scoutFrames = LoadGroundBotFrames("scout_bot_", "walk", "scan", "fast_walk", "hit");
            ShowGroundBotFrame(scoutFrames[(int)ScoutPose.Walk], 0f, 8f);
        }
        else if (type == BotType.FencingBot)
        {
            if (fencingFrames == null)
                fencingFrames = LoadGroundBotFrames("fencing_bot_", "idel", "sword_up", "walk",
                    "sword_down_sprite", "ready", "attack", "hit");
            ShowGroundBotFrame(fencingFrames[(int)FencingPose.Idle], 0f, 8f);
        }
    }

    private static Sprite[][] LoadGroundBotFrames(string prefix, params string[] names)
    {
        var clips = new Sprite[names.Length][];
        for (int i = 0; i < clips.Length; i++)
        {
            clips[i] = Resources.LoadAll<Sprite>("GroundBotSprites/" + prefix + names[i]);
            Array.Sort(clips[i], (a, b) => string.CompareOrdinal(a.name, b.name));
        }
        return clips;
    }

    private void ShowGroundBotFrame(Sprite[] frames, float elapsed, float fps)
    {
        if (spriteRenderer != null && frames.Length > 0)
            spriteRenderer.sprite = frames[Mathf.FloorToInt(elapsed * fps) % frames.Length];
    }

    private void UpdateScout()
    {
        if (player == null)
        {
            if (actionState == ActionState.Patrol) PatrolGround();
            else SetHorizontalSpeed(0f);
            ShowGroundBotFrame(scoutFrames[(int)ScoutPose.Walk], scoutWalkElapsed += Time.deltaTime, 8f);
            return;
        }

        Vector2 delta = player.position - transform.position;
        if (actionState == ActionState.Patrol)
        {
            if (delta.sqrMagnitude > scoutAggroRadius * scoutAggroRadius)
            {
                PatrolGround();
                ShowGroundBotFrame(scoutFrames[(int)ScoutPose.Walk], scoutWalkElapsed += Time.deltaTime, 8f);
                return;
            }

            FaceGroundTarget(delta.x);
            actionState = ActionState.Recognizing;
            stateTimer = recognitionDelay;
            scoutWalkElapsed = 0f;
        }

        if (actionState == ActionState.Recognizing && stateTimer > 0f)
        {
            SetHorizontalSpeed(0f);
            Sprite[] scan = scoutFrames[(int)ScoutPose.Scan];
            ShowGroundBotFrame(scan, recognitionDelay - stateTimer, scan.Length / recognitionDelay);
            stateTimer -= Time.deltaTime;
            return;
        }

        actionState = ActionState.Active;
        FaceGroundTarget(delta.x);
        SetHorizontalSpeed(delta.x == 0f ? 0f : direction * patrolSpeed * chaseSpeedMultiplier);
        scoutWalkElapsed += Time.deltaTime;
        ShowGroundBotFrame(scoutFrames[(int)ScoutPose.FastWalk], scoutWalkElapsed, 14f);
    }

    private void UpdateFencing()
    {
        Vector2 targetOffset = player != null ? player.position - transform.position : Vector3.zero;
        bool hasAggro = player != null && targetOffset.sqrMagnitude <= fencingAggroRadius * fencingAggroRadius;

        if (fencingPose == FencingPose.Idle && fencingRecovering && fencingElapsed >= meleeCooldown)
            fencingRecovering = false;

        if (hasAggro && !fencingRecovering && fencingPose < FencingPose.Ready)
            TryBeginFencingAttack();

        switch (fencingPose)
        {
            case FencingPose.Idle:
                if (!fencingRecovering && (hasAggro || fencingElapsed >= fencingIdleDuration))
                    EnterFencingPose(FencingPose.SwordUp);
                break;
            case FencingPose.SwordUp:
                if (fencingElapsed >= FencingTransitionDuration(FencingPose.SwordUp))
                    EnterFencingPose(FencingPose.Walk);
                break;
            case FencingPose.Walk:
                if (!hasAggro && fencingElapsed >= fencingWalkDuration)
                    EnterFencingPose(FencingPose.SwordDown);
                break;
            case FencingPose.SwordDown:
                if (fencingElapsed >= FencingTransitionDuration(FencingPose.SwordDown))
                    EnterFencingPose(FencingPose.Idle);
                break;
            case FencingPose.Ready:
                if (fencingElapsed >= fencingReadyDuration)
                {
                    EnterFencingPose(FencingPose.Attack);
                    fencingLungeStartX = fencingLastStrikeX = body.position.x;
                    fencingHitLanded = false;
                }
                break;
        }

        if (fencingPose == FencingPose.Walk && hasAggro)
        {
            FaceGroundTarget(targetOffset.x);
            float speed = Mathf.Abs(targetOffset.x) > 0.1f && HasGroundPathAhead(direction)
                ? direction * patrolSpeed * chaseSpeedMultiplier
                : 0f;
            SetHorizontalSpeed(speed);
        }
        else if (fencingPose == FencingPose.Walk)
        {
            PatrolGround();
        }
        else if (fencingPose != FencingPose.Attack)
        {
            if (fencingPose == FencingPose.SwordUp && hasAggro)
                FaceGroundTarget(targetOffset.x);
            SetHorizontalSpeed(0f);
        }

        Sprite[] frames = fencingFrames[(int)fencingPose];
        float fps = fencingPose == FencingPose.Ready ? frames.Length / fencingReadyDuration : 10f;
        ShowGroundBotFrame(frames, fencingElapsed, fps);

        if (fencingPose != FencingPose.Attack)
            fencingElapsed += Time.deltaTime;
    }

    private void FixedUpdate()
    {
        if (type != BotType.FencingBot || fencingPose != FencingPose.Attack || dead ||
            (hitReaction != null && hitReaction.IsStunned)) return;

        float currentX = body.position.x;
        float travelled = Mathf.Max(0f, (currentX - fencingLastStrikeX) * direction);
        fencingLastStrikeX = currentX;
        if (!fencingHitLanded && FencingBladeTouchesPlayer(direction, -travelled))
            fencingHitLanded = DamagePlayer(meleeDamage,
                new Vector2(direction * Mathf.Abs(meleeKnockback.x), meleeKnockback.y));

        float remaining = fencingLungeDistance - (currentX - fencingLungeStartX) * direction;
        if (remaining <= 0.005f || fencingElapsed + 0.0001f >= fencingAttackDuration ||
            !HasGroundPathAhead(direction, selfCollider.bounds.extents.x + Physics2D.defaultContactOffset))
        {
            SetHorizontalSpeed(0f);
            EnterFencingPose(FencingPose.Idle);
            fencingRecovering = true;
            return;
        }

        float step = Time.fixedDeltaTime;
        float speed = Mathf.Min(remaining / step, fencingLungeDistance / fencingAttackDuration);
        SetHorizontalSpeed(direction * speed);
        fencingElapsed += step;
    }

    private float FencingTransitionDuration(FencingPose pose)
    {
        return fencingFrames[(int)pose].Length / 10f;
    }

    private void EnterFencingPose(FencingPose pose)
    {
        fencingPose = pose;
        fencingElapsed = 0f;
    }

    private bool TryBeginFencingAttack()
    {
        if (player == null || playerCollider == null) return false;

        float deltaX = playerCollider.bounds.center.x - transform.position.x;
        int strikeDirection = deltaX == 0f ? direction : (deltaX > 0f ? 1 : -1);
        if (!FencingBladeTouchesPlayer(strikeDirection, fencingLungeDistance)) return false;

        direction = strikeDirection;
        ApplyFacing();
        EnterFencingPose(FencingPose.Ready);
        return true;
    }

    private Vector2 FencingStrikeCenter(int strikeDirection, float reach = 0f)
    {
        Vector2 origin = Application.isPlaying && body != null ? body.position : (Vector2)transform.position;
        return origin + new Vector2((fencingStrikeOffset.x + reach * 0.5f) * strikeDirection, fencingStrikeOffset.y);
    }

    // Positive reach checks the route before committing. Negative reach sweeps the distance just travelled.
    private bool FencingBladeTouchesPlayer(int strikeDirection, float reach)
    {
        if (player == null || playerCollider == null) return false;

        Vector2 center = FencingStrikeCenter(strikeDirection, reach);
        Vector2 size = fencingStrikeSize + Vector2.right * Mathf.Abs(reach);
        var filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(1 << playerCollider.gameObject.layer);
        int count = Physics2D.OverlapBox(center, size, 0f, filter, fencingHitResults);
        for (int i = 0; i < count; i++)
        {
            if (fencingHitResults[i] != playerCollider) continue;

            float hiltX = center.x - (fencingStrikeOffset.x + Mathf.Abs(reach) * 0.5f) * strikeDirection;
            Vector2 hilt = new Vector2(hiltX, center.y);
            Vector2 target = playerCollider.ClosestPoint(hilt);
            return !Physics2D.Linecast(hilt, target, GameLayers.GroundMaskValue);
        }

        return false;
    }

    private void FaceGroundTarget(float deltaX)
    {
        if (deltaX != 0f) direction = deltaX > 0f ? 1 : -1;
        ApplyFacing();
    }

    private void OnGroundBotDamaged()
    {
        if (type == BotType.Scout)
        {
            actionState = ActionState.Active;
            scoutWalkElapsed = 0f;
            ShowGroundBotFrame(scoutFrames[(int)ScoutPose.Hit], 0f, 1f);
            return;
        }

        fencingRecovering = false;
        if (!TryBeginFencingAttack() && fencingPose >= FencingPose.Ready)
            EnterFencingPose(FencingPose.Idle);

        ShowGroundBotFrame(fencingFrames[(int)FencingPose.Hit], 0f, 1f);
    }
}
