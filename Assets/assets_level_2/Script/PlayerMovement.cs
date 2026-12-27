using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Handles 2D top-down player locomotion, sprinting, dodge roll blending, knockback recovery,
/// and true 4-directional RPG walk & idle animations (North/Back, South/Front, West/Left, East/Right).
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    public enum CardinalDirection
    {
        South,
        North,
        West,
        East
    }

    [Header("Movement Tuning")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float sprintMultiplier = 1.45f;

    [Header("Animation")]
    [SerializeField] private Animator animator;

    public CardinalDirection FacingDirection { get; private set; } = CardinalDirection.South;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private DodgeRollController dodgeRoll;
    private PlayerInputActions inputActions;

    private Vector2 moveInput;
    private Vector2 lastMoveDirection = Vector2.down;
    private Vector2 knockbackVelocity;
    private float knockbackTimer;
    private bool isMovementFrozen;

    // Cached standing poses extracted from North (back-view) and West (side-view) clips
    private Sprite northStandingSprite;
    private Sprite westStandingSprite;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (animator == null) animator = this.GetComponentInSelfOrChildren<Animator>();
        spriteRenderer = this.GetComponentInSelfOrChildren<SpriteRenderer>();
        dodgeRoll = GetComponent<DodgeRollController>();

        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
        }

        inputActions = new PlayerInputActions();
    }

    private void Start()
    {
        CacheDirectionalIdleSprites();
    }

    private void CacheDirectionalIdleSprites()
    {
        if (animator == null || animator.runtimeAnimatorController == null || spriteRenderer == null)
            return;

        Sprite originalSprite = spriteRenderer.sprite;
        AnimationClip[] clips = animator.runtimeAnimatorController.animationClips;
        if (clips == null) return;

        AnimationClip northClip = null;
        AnimationClip westClip = null;

        for (int i = 0; i < clips.Length; i++)
        {
            AnimationClip c = clips[i];
            if (c == null) continue;
            string cname = c.name;
            if (cname.EndsWith("-Walk-N") || cname.EndsWith("Walk-U") || cname.Contains("Walk-N"))
                northClip = c;
            else if (cname.EndsWith("-Walk-W") || cname.EndsWith("Walk-L") || cname.Contains("Walk-W"))
                westClip = c;
        }

        // Frame 7 (t = 0.583s) of Creator Kit RPG sheets is the planted standing pose for that direction
        if (northClip != null)
        {
            northClip.SampleAnimation(animator.gameObject, 0.583f);
            northStandingSprite = spriteRenderer.sprite;
        }

        if (westClip != null)
        {
            westClip.SampleAnimation(animator.gameObject, 0.583f);
            westStandingSprite = spriteRenderer.sprite;
        }

        spriteRenderer.sprite = originalSprite;
    }

    private void OnEnable()
    {
        if (inputActions == null)
            inputActions = new PlayerInputActions();
        inputActions.Player.Enable();
    }

    private void OnDisable()
    {
        if (inputActions != null)
            inputActions.Player.Disable();
        moveInput = Vector2.zero;
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }

    public void SetFrozen(bool frozen)
    {
        isMovementFrozen = frozen;
        if (frozen)
        {
            moveInput = Vector2.zero;
            if (rb != null) rb.linearVelocity = Vector2.zero;
        }
    }

    public void ApplyKnockback(Vector2 impulse, float duration = 0.16f)
    {
        knockbackVelocity = impulse;
        knockbackTimer = duration;
    }

    public Vector2 GetFacingOrMoveDirection()
    {
        return moveInput.sqrMagnitude > 0.01f ? moveInput.normalized : lastMoveDirection;
    }

    private void Update()
    {
        if (dodgeRoll == null)
            dodgeRoll = GetComponent<DodgeRollController>();

        ReadMovementInput();
        TickKnockback();
        UpdateAnimator();
    }

    private void LateUpdate()
    {
        // Keep character facing their last walked direction when standing still (e.g., back to camera after pressing W)
        if (spriteRenderer == null || PauseController.IsDialoguePaused)
            return;

        Vector2 activeDir = (PauseController.IsGamePaused || isMovementFrozen) ? Vector2.zero : moveInput;
        if (activeDir.sqrMagnitude > 0.01f)
            return;

        switch (FacingDirection)
        {
            case CardinalDirection.North:
                if (northStandingSprite != null)
                    spriteRenderer.sprite = northStandingSprite;
                spriteRenderer.flipX = false;
                break;

            case CardinalDirection.West:
                if (westStandingSprite != null)
                    spriteRenderer.sprite = westStandingSprite;
                spriteRenderer.flipX = false;
                break;

            case CardinalDirection.East:
                if (westStandingSprite != null)
                    spriteRenderer.sprite = westStandingSprite;
                spriteRenderer.flipX = true;
                break;

            case CardinalDirection.South:
                spriteRenderer.flipX = false;
                break;
        }
    }

    private void ReadMovementInput()
    {
        if (PauseController.IsGamePaused || isMovementFrozen)
        {
            moveInput = Vector2.zero;
            return;
        }

        if (inputActions != null && inputActions.Player.Move.enabled)
        {
            Vector2 live = inputActions.Player.Move.ReadValue<Vector2>();
            moveInput = live.sqrMagnitude > 1f ? live.normalized : live;
            if (moveInput.sqrMagnitude > 0.01f)
                lastMoveDirection = moveInput.normalized;
        }
    }

    private void TickKnockback()
    {
        if (knockbackTimer <= 0f) return;
        knockbackTimer -= Time.deltaTime;
        if (knockbackTimer <= 0f)
            knockbackVelocity = Vector2.zero;
    }

    private void FixedUpdate()
    {
        if (rb == null) return;

        if (PauseController.IsGamePaused || isMovementFrozen)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (dodgeRoll != null && dodgeRoll.IsRolling)
        {
            rb.MovePosition(rb.position + dodgeRoll.RollVelocity * Time.fixedDeltaTime);
            return;
        }

        bool isSprinting = Keyboard.current != null &&
                           (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);
        float activeSpeed = isSprinting ? moveSpeed * sprintMultiplier : moveSpeed;
        Vector2 velocity = moveInput * activeSpeed + knockbackVelocity;

        rb.MovePosition(rb.position + velocity * Time.fixedDeltaTime);
    }

    private void UpdateAnimator()
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;

        Vector2 activeDir = (PauseController.IsGamePaused || isMovementFrozen) ? Vector2.zero : moveInput;
        int walkX = 0;
        int walkY = 0;

        if (activeDir.sqrMagnitude > 0.01f)
        {
            // Creator Kit RPG Character.controller convention:
            //   WalkY < 0 -> Walk-U (Thief-Walk-N, back facing camera)
            //   WalkY > 0 -> Walk-D (Thief-Walk-S, front facing camera)
            //   WalkX != 0 -> Thief-Walk-W (left-facing sprite; flipX = true when moving East/Right)
            if (Mathf.Abs(activeDir.y) > Mathf.Abs(activeDir.x) + 0.04f)
            {
                if (activeDir.y > 0f)
                {
                    walkY = -1;
                    FacingDirection = CardinalDirection.North;
                }
                else
                {
                    walkY = 1;
                    FacingDirection = CardinalDirection.South;
                }

                if (spriteRenderer != null)
                    spriteRenderer.flipX = false;
            }
            else
            {
                if (activeDir.x > 0f)
                {
                    walkX = 1;
                    FacingDirection = CardinalDirection.East;
                    if (spriteRenderer != null)
                        spriteRenderer.flipX = true;
                }
                else
                {
                    walkX = -1;
                    FacingDirection = CardinalDirection.West;
                    if (spriteRenderer != null)
                        spriteRenderer.flipX = false;
                }
            }
        }

        animator.SetInteger("WalkX", walkX);
        animator.SetInteger("WalkY", walkY);
        animator.SetBool("Talk", PauseController.IsDialoguePaused);

        animator.SetFloat("MoveX", activeDir.x);
        animator.SetFloat("MoveY", activeDir.y);
        animator.SetFloat("LastMoveX", lastMoveDirection.x);
        animator.SetFloat("LastMoveY", lastMoveDirection.y);
        animator.SetFloat("Speed", activeDir.sqrMagnitude);
    }
}
