using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerInput))]
public class FPSController : MonoBehaviour
{
    [Header("Movimiento")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float runSpeed = 8f;
    [SerializeField] private float gravity = -9.81f;
    [SerializeField] private float jumpHeight = 2f;

    [Header("Mirar")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private float mouseSensitivity = 1f;
    [SerializeField] private float minPitch = -80f;
    [SerializeField] private float maxPitch = 80f;

    [Header("Wallrun")]
    [SerializeField] private float wallCheckDistance = 0.8f;
    [SerializeField] private float wallRunGravity = -2f;
    [SerializeField] private float wallRunSpeed = 7f;
    [SerializeField] private float maxWallRunTime = 1.5f;
    [SerializeField] private LayerMask wallLayer;
    [SerializeField] private float minWallRunHeight = 1.2f;

    [Header("Wall jump")]
    [SerializeField] private float wallJumpHorizontalForce = 8f;
    [SerializeField] private float wallJumpUpForce = 6f;
    [SerializeField] private int maxWallJumps = 1;

    [Header("Cam tilt")]
    [SerializeField] private float wallRunTilt = 15f;
    [SerializeField] private float wallRunTiltSpeed = 10f;

    [Header("Grappling (CC AOT)")]
    [SerializeField] private GrapplingGun grapplingGun;
    [SerializeField] private float hookStopDistance = 0.5f;
    [SerializeField] private float grapplingGravityMultiplier = 0.3f;

    [Header("Dash")]
    [SerializeField] private float dashDistance = 8f;
    [SerializeField] private float dashDuration = 0.18f;
    [SerializeField] private float dashCooldown = 0.6f;
    [SerializeField] private float postDashGravityDelay = 0.5f;

    [Header("Wallrun Y control")]
    [SerializeField] private float recentJumpTime = 0.5f; // ventana en la que NO cortamos Y al entrar a wallrun

    private bool isDashing;
    private float dashTimer;
    private float dashCooldownTimer;
    private Vector3 dashDirection;
    private float postDashGravityTimer;

    private CharacterController controller;
    private Vector2 moveInput;
    private Vector2 lookInput;
    private bool runHeld;

    private float verticalVelocity;
    private float pitch;
    private float currentTilt;

    // wallrun
    private bool isWallRunning;
    private bool wallOnRight;
    private bool wallOnLeft;
    private float wallRunTimer;
    private int wallJumpsLeft;

    // movimiento general + swing
    private Vector3 velocity;
    private Vector3 grappleVelocity;

    // control de salto reciente
    private float lastJumpTime;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        if (dashCooldownTimer > 0f)
            dashCooldownTimer -= Time.deltaTime;

        if (isDashing)
        {
            HandleDash();
            HandleLook();
            return;
        }

        CheckWalls();
        HandleMovement();
        HandleLook();
        HandleGrappleCC();
    }

    // ---------- GRAPPLING (CharacterController, tipo AOT) ----------

    private void HandleGrappleCC()
    {
        if (grapplingGun == null || !grapplingGun.IsGrappling)
            return;

        Vector3 pos = transform.position;
        Vector3 anchor = grapplingGun.GrapplePoint;

        Vector3 toAnchor = anchor - pos;
        float dist = toAnchor.magnitude;
        Vector3 dirToAnchor = toAnchor.normalized;

        float ropeLength = grapplingGun.RopeLength;

        if (dist < hookStopDistance)
        {
            grapplingGun.StopGrapple();
            return;
        }

        Vector3 input = new Vector3(moveInput.x, 0f, moveInput.y);
        input = Vector3.ClampMagnitude(input, 1f);
        Vector3 inputWorld = transform.right * input.x + transform.forward * input.z;

        float swingAccel = 15f;
        grappleVelocity += inputWorld * swingAccel * Time.deltaTime;

        Vector3 gravityVec = Vector3.up * gravity * grapplingGravityMultiplier;
        grappleVelocity += gravityVec * Time.deltaTime;

        float radialSpeed = Vector3.Dot(grappleVelocity, dirToAnchor);
        Vector3 radialVel = dirToAnchor * radialSpeed;
        Vector3 tangentialVel = grappleVelocity - radialVel;

        grappleVelocity = tangentialVel;

        Vector3 newPos = pos + grappleVelocity * Time.deltaTime;

        Vector3 newToAnchor = newPos - anchor;
        if (newToAnchor.sqrMagnitude > 0.0001f)
        {
            newToAnchor = newToAnchor.normalized * ropeLength;
            newPos = anchor + newToAnchor;
        }

        controller.Move(newPos - transform.position);
    }

    // ---------- DASH ----------

    private void HandleDash()
    {
        dashTimer += Time.deltaTime;
        float t = dashTimer / dashDuration;
        t = Mathf.Clamp01(t);

        float dashSpeed = dashDistance / dashDuration;

        Vector3 forward = dashDirection;

        Vector3 dashDirWithUp = (forward + Vector3.up * 0.2f).normalized;

        Vector3 dashStep = dashDirWithUp * dashSpeed * Time.deltaTime;

        controller.Move(dashStep);

        velocity += dashDirWithUp * dashSpeed * Time.deltaTime;
        verticalVelocity = velocity.y;

        if (t >= 1f)
        {
            isDashing = false;
            dashCooldownTimer = dashCooldown;

            postDashGravityTimer = postDashGravityDelay;

            TryStartWallRunFromDash();
        }
    }

    private void TryStartWallRunFromDash()
    {
        if (isWallRunning || controller.isGrounded)
            return;

        Vector3 origin = transform.position;
        Vector3 forward = cameraTransform != null ? cameraTransform.forward : transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f)
            forward = transform.forward;
        forward.Normalize();

        float checkDistance = wallCheckDistance;

        if (Physics.Raycast(origin, forward, out RaycastHit hit, checkDistance, wallLayer))
        {
            Vector3 normal = hit.normal;

            float dotRight = Vector3.Dot(normal, transform.right);
            wallOnRight = dotRight < 0f;
            wallOnLeft = dotRight > 0f;

            if (Mathf.Abs(normal.y) < 0.2f)
            {
                StartWallRun();
            }
        }
    }

    // ---------- WALLRUN ----------

    private void CheckWalls()
    {
        Vector3 origin = transform.position;

        wallOnRight = Physics.Raycast(origin, transform.right, wallCheckDistance, wallLayer);
        wallOnLeft = Physics.Raycast(origin, -transform.right, wallCheckDistance, wallLayer);

        bool canStartWallRun =
            !controller.isGrounded &&
            (wallOnRight || wallOnLeft) &&
            moveInput.y > 0.1f &&
            controller.transform.position.y > minWallRunHeight &&
            (grapplingGun == null || !grapplingGun.IsGrappling);

        if (canStartWallRun)
        {
            if (!isWallRunning)
                StartWallRun();
        }
        else
        {
            StopWallRun();
        }

        if (isWallRunning)
        {
            wallRunTimer += Time.deltaTime;
            if (wallRunTimer >= maxWallRunTime)
                StopWallRun();
        }
    }

    private void StartWallRun()
    {
        isWallRunning = true;
        wallRunTimer = 0f;
        wallJumpsLeft = maxWallJumps;

        // cortar Y solo si NO vienes de un salto reciente
        if (Time.time - lastJumpTime > recentJumpTime)
        {
            verticalVelocity = 0f;
        }
    }

    private void StopWallRun()
    {
        isWallRunning = false;
    }

    // ---------- MOVIMIENTO ----------

    private void HandleMovement()
    {
        float targetSpeed = runHeld ? runSpeed : moveSpeed;

        Vector3 moveHorizontal = transform.right * moveInput.x + transform.forward * moveInput.y;

        if (isWallRunning)
        {
            Vector3 wallNormal;
            if (wallOnRight) wallNormal = -transform.right;
            else if (wallOnLeft) wallNormal = transform.right;
            else wallNormal = Vector3.zero;

            Vector3 alongWall = Vector3.Cross(Vector3.up, wallNormal).normalized;
            if (Vector3.Dot(alongWall, transform.forward) < 0f)
                alongWall = -alongWall;

            moveHorizontal = alongWall * wallRunSpeed;

            verticalVelocity += wallRunGravity * Time.deltaTime;

            if (moveInput.y <= 0f)
                StopWallRun();
        }
        else
        {
            moveHorizontal *= targetSpeed;

            if (controller.isGrounded)
            {
                if (verticalVelocity < 0f)
                    verticalVelocity = -1f;
            }

            if (postDashGravityTimer > 0f)
            {
                postDashGravityTimer -= Time.deltaTime;
            }
            else
            {
                verticalVelocity += gravity * Time.deltaTime;
            }
        }

        velocity = new Vector3(moveHorizontal.x, verticalVelocity, moveHorizontal.z);
        controller.Move(velocity * Time.deltaTime);
    }

    // ---------- CÁMARA ----------

    private void HandleLook()
    {
        float yaw = lookInput.x * mouseSensitivity * Time.deltaTime;
        transform.Rotate(Vector3.up * yaw);

        pitch -= lookInput.y * mouseSensitivity * Time.deltaTime;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        float targetTilt = 0f;
        if (isWallRunning)
        {
            if (wallOnRight) targetTilt = -wallRunTilt;
            else if (wallOnLeft) targetTilt = wallRunTilt;
        }

        currentTilt = Mathf.Lerp(currentTilt, targetTilt, wallRunTiltSpeed * Time.deltaTime);

        if (cameraTransform != null)
            cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, -currentTilt);
    }

    // ---------- INPUT SYSTEM CALLBACKS ----------

    public void OnMove(InputValue value)
    {
        moveInput = value.Get<Vector2>();
    }

    public void OnLook(InputValue value)
    {
        lookInput = value.Get<Vector2>();
    }

    public void OnJump(InputValue value)
    {
        if (!value.isPressed) return;

        // salto desde pared
        if (isWallRunning && wallJumpsLeft > 0)
        {
            Vector3 wallNormal;
            if (wallOnRight) wallNormal = -transform.right;
            else if (wallOnLeft) wallNormal = transform.right;
            else wallNormal = Vector3.zero;

            Vector3 alongWall = Vector3.Cross(Vector3.up, wallNormal).normalized;
            if (Vector3.Dot(alongWall, transform.forward) < 0f)
                alongWall = -alongWall;

            Vector3 jumpDir = (wallNormal * 0.7f + alongWall * 0.3f).normalized;

            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

            Vector3 impulse =
                jumpDir * wallJumpHorizontalForce +
                Vector3.up * wallJumpUpForce;

            controller.Move(impulse * Time.deltaTime);

            wallJumpsLeft--;
            StopWallRun();
            return;
        }

        // salto normal
        if (controller.isGrounded)
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            lastJumpTime = Time.time;   // registrar salto para el wallrun
            return;
        }
    }

    public void OnRun(InputValue value)
    {
        runHeld = value.isPressed;
    }

    // GANCHO: acción "Grapple"
    public void OnGrapple(InputValue value)
    {
        if (!value.isPressed) return;

        if (grapplingGun != null)
        {
            if (!grapplingGun.IsGrappling)
            {
                grapplingGun.StartGrapple();
                grappleVelocity = Vector3.zero;
            }
            else
            {
                grapplingGun.StopGrapple();

                Vector3 forward = cameraTransform != null ? cameraTransform.forward : transform.forward;
                forward.y = 0f;
                if (forward.sqrMagnitude < 0.001f)
                    forward = transform.forward;
                forward.Normalize();

                float forwardBoost = 5f;
                float upBoost = 6f;

                Vector3 extra = forward * forwardBoost + Vector3.up * upBoost;

                Vector3 launchVelocity = grappleVelocity + extra;

                velocity.x = launchVelocity.x;
                velocity.z = launchVelocity.z;
                verticalVelocity = launchVelocity.y;
            }
        }
    }

    // DASH: acción "Dash"
    public void OnDash(InputValue value)
    {
        if (!value.isPressed) return;
        if (isDashing) return;
        if (dashCooldownTimer > 0f) return;
        if (grapplingGun != null && grapplingGun.IsGrappling) return;

        Vector3 forward = cameraTransform != null ? cameraTransform.forward : transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f)
            forward = transform.forward;

        dashDirection = forward.normalized;

        isDashing = true;
        dashTimer = 0f;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawLine(transform.position,
            transform.position + transform.right * wallCheckDistance);

        Gizmos.color = Color.blue;
        Gizmos.DrawLine(transform.position,
            transform.position - transform.right * wallCheckDistance);
    }

    public void ResetPosition(Vector3 newPosition)
    {
        grapplingGun.StopGrapple();
        controller.enabled = false;
        transform.position = newPosition;
        controller.enabled = true;
        velocity = Vector3.zero;
        verticalVelocity = 0f;
        grappleVelocity = Vector3.zero;
    }

    public void OnInteract()
    {
 
        Debug.Log("Interact action triggered.");

        if (cameraTransform == null) return;

        Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);
        RaycastHit hit;
        float interactDistance = 3f;

        if (Physics.Raycast(ray, out hit, interactDistance))
        {
            if (hit.collider.TryGetComponent<Checkpoint>(out var checkpoint))
            {
                Respawn respawn = FindObjectOfType<Respawn>();
                if (respawn != null)
                {
                    checkpoint.ActivateCheckpoint(respawn);
                }
            }
        }
    }
}
