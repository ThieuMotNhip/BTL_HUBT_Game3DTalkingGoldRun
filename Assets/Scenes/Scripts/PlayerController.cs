using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Lanes (x = -2.5, 0, 2.5)")]
    [SerializeField] private float laneDistance = 2.5f;
    [SerializeField] private float laneSmoothTime = 0.08f;
    [Range(0, 2)]
    [SerializeField] private int startLane = 1;

    [Header("Speed")]
    [SerializeField] private float startSpeed = 10f;
    [SerializeField] private float maxSpeed = 28f;
    [SerializeField] private float acceleration = 0.15f;

    [Header("Jump / Gravity")]
    [SerializeField] private float jumpHeight = 2f;
    [SerializeField] private float gravity = -30f;
    [SerializeField] private float fastFallSpeed = 25f;
    [SerializeField] private float maxFallSpeed = 50f;

    [Header("Slide")]
    [SerializeField] private float slideHeight = 0.8f;
    [SerializeField] private float slideDuration = 0.8f;

    [Header("Touch")]
    [Tooltip("Khoảng vuốt tối thiểu, tính theo tỉ lệ chiều cao màn hình.")]
    [SerializeField] private float swipeThresholdPercent = 0.05f;

    [Header("Animator (isRunning, Jump, Slide, Die)")]
    [SerializeField] private Animator animator;

    [Header("Collision")]
    [SerializeField] private string obstacleTag = "Obstacle";
    [SerializeField] private float invulnerabilityAfterShield = 1.2f;

    public float CurrentSpeed => currentSpeed;
    public int LaneIndex => laneIndex;
    public bool IsSliding => isSliding;
    public bool IsDead => isDead;

    private static readonly int IsRunningHash = Animator.StringToHash("isRunning");
    private static readonly int JumpHash = Animator.StringToHash("Jump");
    private static readonly int IsSlidingHash = Animator.StringToHash("isSliding");
    private static readonly int DieHash = Animator.StringToHash("Die");

    private const float GroundedStickVelocity = -2f;

    private CharacterController controller;
    private float originalHeight;
    private Vector3 originalCenter;

    private int laneIndex;
    private float laneVelocity;
    private float verticalVelocity;
    private float currentSpeed;

    private bool isSliding;
    private bool queuedSlide;
    private float slideTimer;

    private bool isDead;
    private float invulnerableTimer;

    private int runningCache = -1;

    private bool inLeft;
    private bool inRight;
    private bool inJump;
    private bool inSlide;

    private Vector2 swipeStart;
    private bool swipeConsumed;

    private SimpleChibiAnimator chibiAnim;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        originalHeight = controller.height;
        originalCenter = controller.center;

        laneIndex = Mathf.Clamp(startLane, 0, 2);
        currentSpeed = startSpeed;
    }

    private void Start()
    {
        RefreshCharacterVisual();

        Vector3 position = transform.position;
        position.x = (laneIndex - 1) * laneDistance;

        controller.enabled = false;
        transform.position = position;
        controller.enabled = true;
    }

    public void RefreshCharacterVisual()
    {
        chibiAnim = null;
        SimpleChibiAnimator[] allChibis = GetComponentsInChildren<SimpleChibiAnimator>(true);
        foreach (SimpleChibiAnimator c in allChibis)
        {
            if (c.gameObject.activeInHierarchy)
            {
                chibiAnim = c;
                break;
            }
        }

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>(false);
        }
    }

    private void Update()
    {
        if (isDead)
        {
            return;
        }

        GameManager gm = GameManager.Instance;
        bool playing = gm == null || gm.State == GameState.Playing;
        if (!playing)
        {
            SetRunning(false);
            return;
        }

        float dt = Time.deltaTime;
        SetRunning(true);
        ReadInput();

        if (invulnerableTimer > 0f)
        {
            invulnerableTimer -= dt;
        }

        // --- Đổi làn ---
        if (inLeft) laneIndex = Mathf.Max(0, laneIndex - 1);
        if (inRight) laneIndex = Mathf.Min(2, laneIndex + 1);

        // --- Nhảy / Trượt / Trọng lực ---
        bool grounded = controller.isGrounded;
        if (grounded && verticalVelocity < 0f)
        {
            verticalVelocity = GroundedStickVelocity;
        }

        if (grounded)
        {
            if (inJump)
            {
                if (chibiAnim != null) chibiAnim.TriggerJump();
                queuedSlide = false;
                if (isSliding) EndSlide();

                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                if (AudioManager.instance != null) AudioManager.instance.PlaySFX(SFXType.Jump);
                if (animator != null) animator.SetTrigger(JumpHash);
            }
            else if (inSlide || queuedSlide)
            {
                queuedSlide = false;
                if (isSliding) slideTimer = slideDuration;
                else StartSlide();
            }
        }
        else if (inSlide)
        {
            verticalVelocity = -Mathf.Abs(fastFallSpeed);
            if (!isSliding) StartSlide();
        }

        verticalVelocity = Mathf.Max(verticalVelocity + gravity * dt, -maxFallSpeed);

        if (isSliding)
        {
            slideTimer -= dt;
            if (slideTimer <= 0f)
            {
                EndSlide();
            }
        }

        // --- Tốc độ tăng dần ---
        currentSpeed = Mathf.MoveTowards(currentSpeed, maxSpeed, acceleration * dt);

        // --- Di chuyển ---
        Vector3 position = transform.position;
        float targetX = (laneIndex - 1) * laneDistance;
        float newX = Mathf.SmoothDamp(position.x, targetX, ref laneVelocity, laneSmoothTime, Mathf.Infinity, dt);
        if (Mathf.Abs(newX - targetX) < 0.005f) newX = targetX;

        Vector3 motion = new Vector3(newX - position.x, verticalVelocity * dt, currentSpeed * dt);

        // --- Chống xuyên vật thể khi tốc độ cao ---
        float moveDistance = motion.magnitude;
        if (moveDistance > 0.01f && invulnerableTimer <= 0f)
        {
            float halfHeight = Mathf.Max(0f, controller.height * 0.5f - controller.radius);
            Vector3 centerWorld = transform.position + controller.center;
            Vector3 p1 = centerWorld + Vector3.up * halfHeight;
            Vector3 p2 = centerWorld - Vector3.up * halfHeight;

            if (Physics.CapsuleCast(p1, p2, controller.radius * 0.85f, motion.normalized, out RaycastHit hit, moveDistance, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.CompareTag(obstacleTag))
                {
                    ProcessObstacleCollision(hit.collider.gameObject);
                    if (isDead) return;
                }
            }
        }

        controller.Move(motion);

        if (!isDead && gm != null)
        {
            gm.AddDistance(currentSpeed * dt);
        }
    }

    private void StartSlide()
    {
        isSliding = true;
        queuedSlide = false;
        if (chibiAnim != null) chibiAnim.TriggerSlide();
        if (AudioManager.instance != null) AudioManager.instance.PlaySFX(SFXType.Slide);
        slideTimer = slideDuration;

        float newHeight = Mathf.Max(slideHeight, controller.radius * 2f);
        controller.height = newHeight;
        controller.center = new Vector3(
            originalCenter.x,
            originalCenter.y - (originalHeight - newHeight) * 0.5f,
            originalCenter.z);

        if (animator != null) animator.SetBool(IsSlidingHash, true);
    }

    private void EndSlide()
    {
        isSliding = false;
        queuedSlide = false;
        slideTimer = 0f;
        controller.height = originalHeight;
        controller.center = originalCenter;

        if (animator != null) animator.SetBool(IsSlidingHash, false);
    }

    private void ReadInput()
    {
        inLeft = false;
        inRight = false;
        inJump = false;
        inSlide = false;

        bool pointerDown = false;
        bool pointerHeld = false;
        bool pointerUp = false;
        Vector2 pointerPosition = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame) inLeft = true;
            if (keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame) inRight = true;
            if (keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame) inJump = true;
            if (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame) inSlide = true;
        }

        Touchscreen touchscreen = Touchscreen.current;
        Mouse mouse = Mouse.current;
        if (touchscreen != null &&
            (touchscreen.primaryTouch.press.isPressed || touchscreen.primaryTouch.press.wasReleasedThisFrame))
        {
            var touch = touchscreen.primaryTouch;
            pointerDown = touch.press.wasPressedThisFrame;
            pointerHeld = touch.press.isPressed;
            pointerUp = touch.press.wasReleasedThisFrame;
            pointerPosition = touch.position.ReadValue();
        }
        else if (mouse != null)
        {
            pointerDown = mouse.leftButton.wasPressedThisFrame;
            pointerHeld = mouse.leftButton.isPressed;
            pointerUp = mouse.leftButton.wasReleasedThisFrame;
            pointerPosition = mouse.position.ReadValue();
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) inLeft = true;
        if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) inRight = true;
if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.Space)) inJump = true;
if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) inSlide = true;
if (Input.touchCount > 0)
{
Touch touch = Input.GetTouch(0);
bool ended = touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled;
pointerDown = touch.phase == TouchPhase.Began;
pointerHeld = !ended;
pointerUp = ended;
pointerPosition = touch.position;
}
else
{
pointerDown = Input.GetMouseButtonDown(0);
pointerHeld = Input.GetMouseButton(0);
pointerUp = Input.GetMouseButtonUp(0);
pointerPosition = Input.mousePosition;
}
#endif
        ProcessPointer(pointerDown, pointerHeld, pointerUp, pointerPosition);
    }
    private void ProcessPointer(bool down, bool held, bool up, Vector2 position)
    {
        if (down)
        {
            swipeStart = position;
            swipeConsumed = false;
        }
        else if (held && !swipeConsumed)
        {
            Vector2 delta = position - swipeStart;
            if (delta.magnitude >= Screen.height * swipeThresholdPercent)
            {
                swipeConsumed = true;
                if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                {
                    if (delta.x > 0f) inRight = true;
                    else inLeft = true;
                }
                else
                {
                    if (delta.y > 0f) inJump = true;
                    else inSlide = true;
                }
            }
        }
        if (up) swipeConsumed = false;
    }
    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.gameObject.CompareTag(obstacleTag))
        {
            ProcessObstacleCollision(hit.gameObject);
        }
    }
    private void ProcessObstacleCollision(GameObject obstacle)
    {
        if (isDead || invulnerableTimer > 0f) return;
        GameManager gm = GameManager.Instance;
        if (gm != null && gm.ConsumeShield())
        {
            invulnerableTimer = invulnerabilityAfterShield;
            Destroy(obstacle);
            return;
        }
        Die();
    }
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(obstacleTag))
        {
            ProcessObstacleCollision(other.gameObject);
        }
    }
    private void Die()
    {
        if (isDead) return;
        isDead = true;
        SetRunning(false);
        if (chibiAnim != null) chibiAnim.TriggerDie();
        if (animator != null) animator.SetTrigger(DieHash);
        if (GameManager.Instance != null)
        {
            GameManager.Instance.GameOver();
        }
    }
    private void SetRunning(bool running)
    {
        int value = running ? 1 : 0;
        if (chibiAnim != null) chibiAnim.SetRunning(running);
        if (runningCache == value) return;
        runningCache = value;
        if (animator != null)
        {
            animator.SetBool(IsRunningHash, running);
        }
    }
}