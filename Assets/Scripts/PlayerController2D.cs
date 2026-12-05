using UnityEngine;

/// <summary>
/// 플레이어 이동. (기획서 2.2)
///  - 기본 점프 / 대시 / 이단 점프 (대시·이단 점프는 "강화 시스템으로 획득")
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController2D : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private float acceleration = 45f;
    [SerializeField] private float deceleration = 55f;

    [Header("Jump")]
    [SerializeField] private float jumpForce = 13f;
    [SerializeField] private float coyoteTime = 0.12f;
    [SerializeField] private float jumpBufferTime = 0.12f;
    [SerializeField, Range(0.1f, 1f)] private float variableJumpCutMultiplier = 0.5f;
    [SerializeField] private float fallGravityMultiplier = 2.2f;
    [SerializeField] private float lowJumpGravityMultiplier = 1.8f;

    [Header("Ground Check")]
    [Tooltip("비워두면 콜라이더 아래쪽에서 자동 계산")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private Vector2 groundCheckSize = new Vector2(0.55f, 0.12f);
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float groundCheckMaxUpwardSpeed = 0.05f;
    [Tooltip("발이 발판 윗면보다 이 값 이상 아래에 있으면 '옆면/아래면 접촉'으로 보고 지면으로 치지 않음")]
    [SerializeField] private float topSurfaceTolerance = 0.08f;
    [Tooltip("플레이어 중심 x가 발판의 x 범위를 벗어나면 낙하 처리 (모서리에 걸쳐 서 있지 않게 함)")]
    [SerializeField] private bool fallWhenCenterOffPlatform = true;
    [Tooltip("모서리에 걸쳤을 때 바깥쪽으로 미끄러지는 속도")]
    [SerializeField] private float ledgeSlipSpeed = 3f;

    [Header("Wall / Friction")]
    [Tooltip("true: 마찰 0 재질을 콜라이더에 적용해 벽/발판 옆면에 비벼 붙는 현상을 없앰")]
    [SerializeField] private bool removeWallFriction = true;

    [Header("Visual & Hit Blink")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private float hitBlinkFrequency = 12f;
    [SerializeField, Range(0f, 1f)] private float hitBlinkMinAlpha = 0.35f;

    [Header("Double Jump (기획서 2.2: 강화로 획득)")]
    [SerializeField] private int maxAirJumps = 1;
    [SerializeField] private float airJumpForceMultiplier = 0.9f;

    [Header("Dash (기획서 2.2: 강화로 획득)")]
    [SerializeField] private float dashSpeed = 20f;
    [SerializeField] private float dashDuration = 0.16f;
    [SerializeField] private float dashCooldown = 0.45f;
    [SerializeField] private int maxAirDashes = 1;
    [SerializeField] private bool dashGrantsInvulnerability = false;

    [Header("Unlock")]
    [Tooltip("true: 대시/이단점프를 처음부터 사용 (테스트용). false: GameManager.Progress 값을 따름")]
    [SerializeField] private bool unlockAllForTesting = true;

    [Header("Hurt")]
    [SerializeField] private float hurtStunTime = 0.25f;

    private Rigidbody2D rb;
    private Collider2D col;
    private Health health;

    private float moveInput;
    private float coyoteCounter;
    private float jumpBufferCounter;
    private bool isGrounded;
    private int ledgeDir;
    private readonly Collider2D[] groundHits = new Collider2D[8];
    private readonly RaycastHit2D[] groundCasts = new RaycastHit2D[8];
    private readonly ContactPoint2D[] groundContacts = new ContactPoint2D[8];
    private Vector2 groundNormal = Vector2.up;

    private int airJumpsLeft;
    private int airDashesLeft;
    private bool isDashing;
    private float dashTimer;
    private float dashCooldownTimer;
    private int dashDir = 1;
    private float baseGravityScale = 1f;
    private float hurtTimer;

    public int FacingDir { get; private set; }
    public bool FacingLocked { get; set; }
    public float MoveSpeedMultiplier { get; set; }
    public bool InputLocked { get; private set; }
    public bool IsDashing => isDashing;
    public bool CanAct => !InputLocked && !isDashing && hurtTimer <= 0f;

    public bool DashUnlocked => unlockAllForTesting || GameManager.Instance.Progress.dashUnlocked;
    public bool DoubleJumpUnlocked => unlockAllForTesting || GameManager.Instance.Progress.doubleJumpUnlocked;

    public event System.Action Jumped;
    public event System.Action DashStarted;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        health = GetComponent<Health>();
        baseGravityScale = rb.gravityScale;

        if (removeWallFriction && col != null && col.sharedMaterial == null)
        {
            PhysicsMaterial2D slick = new PhysicsMaterial2D("PlayerNoFriction");
            slick.friction = 0f;
            slick.bounciness = 0f;
            col.sharedMaterial = slick;
        }

        FacingDir = 1;
        MoveSpeedMultiplier = 1f;
        groundLayer = groundLayer.value | GameLayers.GroundMaskValue;

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    private void OnEnable()
    {
        if (health == null) health = GetComponent<Health>();
        if (health != null)
        {
            health.Damaged += OnDamaged;
            health.Died += OnDied;
        }
    }

    private void OnDisable()
    {
        if (health != null)
        {
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
        }
        EndDash();
    }

    private void Update()
    {
        moveInput = InputLocked ? 0f : GameInput.Horizontal;

        TickTimers();
        CheckGround();
        HandleJumpTimers();

        if (!InputLocked)
        {
            HandleDashInput();
            HandleJumpInput();
        }

        HandleFacing();
        UpdateHitBlink();
    }

    private void FixedUpdate()
    {
        if (isDashing)
        {
            rb.velocity = new Vector2(dashDir * dashSpeed, 0f);
            return;
        }

        if (hurtTimer <= 0f)
            HandleMovement();

        if (ledgeDir != 0 && !isGrounded)
        {
            float vx = rb.velocity.x;
            if (vx * ledgeDir < ledgeSlipSpeed)
                rb.velocity = new Vector2(ledgeDir * ledgeSlipSpeed, rb.velocity.y);
        }

        if (groundNormal == Vector2.up || hurtTimer > 0f)
            ApplyBetterGravity();
    }

    private void TickTimers()
    {
        float dt = Time.deltaTime;
        if (dashCooldownTimer > 0f) dashCooldownTimer -= dt;
        if (hurtTimer > 0f) hurtTimer -= dt;

        if (isDashing)
        {
            dashTimer -= dt;
            if (dashTimer <= 0f) EndDash();
        }
    }

    private Vector2 GroundCheckCenter()
    {
        if (groundCheck != null) return groundCheck.position;
        if (col == null) return transform.position;

        Bounds b = col.bounds;
        return new Vector2(b.center.x, b.min.y - groundCheckSize.y * 0.5f + 0.02f);
    }

    private void CheckGround()
    {
        bool standing = false;
        ledgeDir = 0;
        groundNormal = Vector2.up;

        if (col != null && rb.velocity.y <= groundCheckMaxUpwardSpeed)
        {
            float feetY = col.bounds.min.y;
            float centerX = col.bounds.center.x;

            int count = Physics2D.OverlapBoxNonAlloc(GroundCheckCenter(), groundCheckSize, 0f, groundHits, groundLayer);
            for (int i = 0; i < count; i++)
            {
                Collider2D other = groundHits[i];
                if (other == null || other == col || other.isTrigger || other is PolygonCollider2D) continue;

                Bounds ob = other.bounds;
                if (feetY < ob.max.y - topSurfaceTolerance) continue;

                bool centerOn = centerX >= ob.min.x && centerX <= ob.max.x;
                if (centerOn || !fallWhenCenterOffPlatform)
                {
                    standing = true;
                    ledgeDir = 0;
                    break;
                }

                ledgeDir = centerX < ob.center.x ? -1 : 1;
            }
        }

        if (col != null && !standing)
            standing = CheckPolygonGround();

        isGrounded = standing;

        if (isGrounded)
        {
            airJumpsLeft = maxAirJumps;
            airDashesLeft = maxAirDashes;
        }
    }

    private bool CheckPolygonGround()
    {
        var filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(groundLayer);

        int contacts = col.GetContacts(filter, groundContacts);
        for (int i = 0; i < contacts; i++)
        {
            ContactPoint2D contact = groundContacts[i];
            bool playerIsIncoming = contact.collider == col;
            Collider2D other = playerIsIncoming ? contact.otherCollider : contact.collider;
            Vector2 normal = playerIsIncoming ? -contact.normal : contact.normal;
            if (TryPolygonGround(other, normal)) return true;
        }

        int casts = col.Cast(Vector2.down, filter, groundCasts, groundCheckSize.y);
        for (int i = 0; i < casts; i++)
        {
            RaycastHit2D hit = groundCasts[i];
            if (hit.distance > 0f && TryPolygonGround(hit.collider, hit.normal)) return true;
        }

        return false;
    }

    private bool TryPolygonGround(Collider2D other, Vector2 normal)
    {
        if (!(other is PolygonCollider2D) || normal.y < 0.5f ||
            Vector2.Dot(rb.velocity, normal) > groundCheckMaxUpwardSpeed)
            return false;

        float centerX = col.bounds.center.x;
        Bounds bounds = other.bounds;
        if (fallWhenCenterOffPlatform && (centerX < bounds.min.x || centerX > bounds.max.x))
        {
            ledgeDir = centerX < bounds.min.x ? -1 : 1;
            return false;
        }

        groundNormal = normal;
        ledgeDir = 0;
        return true;
    }

    private void HandleJumpTimers()
    {
        if (isGrounded)
            coyoteCounter = coyoteTime;
        else
            coyoteCounter -= Time.deltaTime;

        if (jumpBufferCounter > 0f)
            jumpBufferCounter -= Time.deltaTime;
    }

    private void HandleJumpInput()
    {
        bool pressed = GameInput.JumpDown;
        if (pressed) jumpBufferCounter = jumpBufferTime;

        if (jumpBufferCounter > 0f && CanAct)
        {
            if (coyoteCounter > 0f)
            {
                DoJump(jumpForce);
                jumpBufferCounter = 0f;
                coyoteCounter = 0f;
            }
            else if (pressed && !isGrounded && DoubleJumpUnlocked && airJumpsLeft > 0)
            {
                airJumpsLeft--;
                DoJump(jumpForce * airJumpForceMultiplier);
                jumpBufferCounter = 0f;
            }
        }

        if (GameInput.JumpUp && rb.velocity.y > 0f)
        {
            rb.velocity = new Vector2(rb.velocity.x, rb.velocity.y * variableJumpCutMultiplier);
        }
    }

    private void DoJump(float force)
    {
        groundNormal = Vector2.up;
        isGrounded = false;
        rb.velocity = new Vector2(rb.velocity.x, force);
        Jumped?.Invoke();
    }

    private void HandleDashInput()
    {
        if (GameInput.DashDown) TryDash();
    }

    private void TryDash()
    {
        if (!DashUnlocked || !CanAct) return;
        if (dashCooldownTimer > 0f) return;
        if (!isGrounded && airDashesLeft <= 0) return;

        if (!isGrounded) airDashesLeft--;

        dashDir = Mathf.Abs(moveInput) > 0.01f ? (moveInput > 0f ? 1 : -1) : FacingDir;
        FacingDir = dashDir;

        isDashing = true;
        dashTimer = dashDuration;
        dashCooldownTimer = dashCooldown;

        rb.gravityScale = 0f;
        rb.velocity = new Vector2(dashDir * dashSpeed, 0f);

        if (dashGrantsInvulnerability && health != null) health.SetForcedInvulnerable(true);
        DashStarted?.Invoke();
    }

    private void EndDash()
    {
        if (!isDashing) return;

        isDashing = false;
        rb.gravityScale = baseGravityScale;
        rb.velocity = new Vector2(dashDir * moveSpeed, 0f);

        if (dashGrantsInvulnerability && health != null) health.SetForcedInvulnerable(false);
    }

    private void HandleMovement()
    {
        float targetSpeed = moveInput * moveSpeed * MoveSpeedMultiplier;
        Vector2 tangent = new Vector2(groundNormal.y, -groundNormal.x);
        float speedDifference = targetSpeed - Vector2.Dot(rb.velocity, tangent);
        float accelRate = Mathf.Abs(targetSpeed) > 0.01f ? acceleration : deceleration;
        float gravityAlongSurface = Vector2.Dot(Physics2D.gravity, tangent) * rb.gravityScale;
        rb.AddForce(tangent * (speedDifference * accelRate - gravityAlongSurface * rb.mass));
    }

    private void ApplyBetterGravity()
    {
        if (rb.velocity.y < 0f)
        {
            rb.AddForce(Vector2.up * Physics2D.gravity.y * (fallGravityMultiplier - 1f), ForceMode2D.Force);
        }
        else if (rb.velocity.y > 0f && !GameInput.JumpHeld)
        {
            rb.AddForce(Vector2.up * Physics2D.gravity.y * (lowJumpGravityMultiplier - 1f), ForceMode2D.Force);
        }
    }

    private void HandleFacing()
    {
        if (!FacingLocked && !InputLocked && !isDashing && hurtTimer <= 0f && Mathf.Abs(moveInput) > 0.01f)
            FacingDir = moveInput > 0f ? 1 : -1;

        if (spriteRenderer != null)
            spriteRenderer.flipX = FacingDir > 0;
    }

    private void OnDamaged(DamageInfo info)
    {
        EndDash();
        hurtTimer = hurtStunTime;
        if (info.knockback.sqrMagnitude > 0.01f)
            rb.velocity = info.knockback;
    }

    private void OnDied(Health h)
    {
        SetInputLocked(true);
    }

    private void UpdateHitBlink()
    {
        if (spriteRenderer == null || health == null) return;

        Color c = spriteRenderer.color;
        c.a = health.IsHitInvulnerable && !health.IsDead
            ? (Mathf.Repeat(Time.unscaledTime * hitBlinkFrequency, 1f) < 0.5f ? hitBlinkMinAlpha : 1f)
            : 1f;
        spriteRenderer.color = c;
    }

    public void SetInputLocked(bool locked)
    {
        InputLocked = locked;
        if (locked) EndDash();
    }

    public void AddHorizontalImpulse(float vx)
    {
        rb.velocity = new Vector2(rb.velocity.x + vx, rb.velocity.y);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector2 center = Application.isPlaying || groundCheck != null ? GroundCheckCenter() : (Vector2)transform.position + Vector2.down * 0.5f;
        Gizmos.DrawWireCube(center, groundCheckSize);
    }

    public bool IsGrounded() => isGrounded;
    public float HorizontalSpeed() => Mathf.Abs(rb.velocity.x);
    public float VerticalSpeed() => rb.velocity.y;
}
