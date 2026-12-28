using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(DistanceJoint2D))]
[RequireComponent(typeof(LineRenderer))]
public class GrappleHook2D : MonoBehaviour
{
    private enum HookState
    {
        Idle,
        Shooting,
        Returning,
        Anchored
    }

    public LayerMask grappleLayer;
    public Transform fireOrigin;
    public Transform hookHead;
    public float maxDistance = 16f;
    public float hookSpeed = 48f;
    public float returnSpeed = 60f;
    public float hitRadius = 0.25f;
    public float cancelRadius = 1.6f;
    public float horizontalCancelRadius = 1.8f;
    public float verticalCancelRadius = 1.6f;
    public float pullForce = 48f;
    public float reelSpeed = 24f;
    public float swingForce = 24f;
    public float minDistance = 0.35f;
    public float maxSpeed = 28f;
    public float releaseVelocityMultiplier = 1.08f;
    public float arrivalUpwardImpulse = 3.0f;

    private Rigidbody2D rb;
    private DistanceJoint2D joint;
    private LineRenderer line;
    private Camera mainCam;

    private HookState state = HookState.Idle;
    private Vector2 targetPoint;
    private Vector2 hookPos;
    private Vector2 anchorPoint;
    private float moveInput;
    private bool isHoldingGrapple;

    public bool IsGrappling => state == HookState.Anchored;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        joint = GetComponent<DistanceJoint2D>();
        line = GetComponent<LineRenderer>();
        mainCam = Camera.main;

        rb.freezeRotation = true;
        transform.rotation = Quaternion.identity;

        joint.enabled = false;
        joint.autoConfigureDistance = false;
        joint.maxDistanceOnly = true;

        line.enabled = false;
        line.positionCount = 2;
        line.useWorldSpace = true;
        line.startWidth = 0.06f;
        line.endWidth = 0.06f;

        if (hookHead != null)
        {
            hookHead.gameObject.SetActive(false);
        }
    }

    public void OnGrapple(InputValue value)
    {
        bool pressed = value.Get<float>() > 0.5f;
        if (pressed)
        {
            isHoldingGrapple = true;
            BeginShoot();
        }
        else
        {
            bool wasAnchored = state == HookState.Anchored;
            isHoldingGrapple = false;

            if (wasAnchored)
            {
                Vector2 vel = rb.linearVelocity * releaseVelocityMultiplier;
                rb.linearVelocity = Vector2.ClampMagnitude(vel, maxSpeed);
            }

            if (state != HookState.Idle)
            {
                StartReturn();
            }
        }
    }

    public void OnMove(InputValue value)
    {
        moveInput = value.Get<Vector2>().x;
    }

    private void BeginShoot()
    {
        if (state != HookState.Idle)
        {
            ClearActiveHook();
            isHoldingGrapple = true;
        }

        if (mainCam == null)
        {
            mainCam = Camera.main;
            if (mainCam == null) return;
        }

        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        Vector2 origin = GetOrigin();
        Vector2 mouseWorld = mainCam.ScreenToWorldPoint(mouse.position.ReadValue());
        Vector2 toMouse = mouseWorld - origin;
        float dist = toMouse.magnitude;

        if (dist <= 0.01f) return;

        float clampedDist = Mathf.Min(dist, maxDistance);
        targetPoint = origin + toMouse.normalized * clampedDist;
        hookPos = origin;
        state = HookState.Shooting;

        line.enabled = true;
        if (hookHead != null)
        {
            hookHead.position = hookPos;
            hookHead.gameObject.SetActive(true);
        }
    }

    private void ClearActiveHook()
    {
        joint.enabled = false;
        state = HookState.Idle;
        isHoldingGrapple = false;
        line.enabled = false;

        if (hookHead != null)
        {
            hookHead.gameObject.SetActive(false);
        }
    }

    private void FinishAtAnchor()
    {
        Vector2 vel = rb.linearVelocity * releaseVelocityMultiplier;
        vel.y = Mathf.Max(vel.y, arrivalUpwardImpulse);
        rb.linearVelocity = Vector2.ClampMagnitude(vel, maxSpeed);
        ClearActiveHook();
    }

    private void StartReturn()
    {
        joint.enabled = false;
        if (state == HookState.Anchored)
        {
            hookPos = anchorPoint;
        }
        state = HookState.Returning;
    }

    private void Update()
    {
        if (state == HookState.Idle) return;

        Vector2 origin = GetOrigin();

        if (state == HookState.Shooting)
        {
            Vector2 prevPos = hookPos;
            Vector2 nextPos = Vector2.MoveTowards(prevPos, targetPoint, hookSpeed * Time.deltaTime);
            Vector2 step = nextPos - prevPos;
            float stepDist = step.magnitude;

            if (stepDist > 0.0001f)
            {
                RaycastHit2D hit = Physics2D.CircleCast(prevPos, hitRadius, step / stepDist, stepDist, grappleLayer);
                if (hit.collider != null)
                {
                    AttachToAnchor(hit.point, origin);
                    return;
                }
            }

            hookPos = nextPos;

            if (Vector2.Distance(origin, hookPos) >= maxDistance || Vector2.Distance(hookPos, targetPoint) <= 0.02f)
            {
                Collider2D finalCheck = Physics2D.OverlapCircle(hookPos, hitRadius, grappleLayer);
                if (finalCheck != null)
                {
                    AttachToAnchor(finalCheck.ClosestPoint(hookPos), origin);
                    return;
                }

                StartReturn();
            }
        }
        else if (state == HookState.Returning)
        {
            hookPos = Vector2.MoveTowards(hookPos, origin, returnSpeed * Time.deltaTime);
            if (Vector2.Distance(hookPos, origin) <= 0.25f)
            {
                ClearActiveHook();
            }
        }
    }

    private void AttachToAnchor(Vector2 point, Vector2 origin)
    {
        anchorPoint = point;
        hookPos = point;
        state = HookState.Anchored;

        float dist = Vector2.Distance(origin, anchorPoint);
        joint.connectedAnchor = anchorPoint;
        joint.distance = Mathf.Clamp(dist, minDistance, maxDistance);
        joint.enabled = true;
    }

    private void FixedUpdate()
    {
        if (state != HookState.Anchored) return;

        Vector2 toAnchor = anchorPoint - rb.position;
        float dist = toAnchor.magnitude;
        bool nearByAxis = Mathf.Abs(toAnchor.x) <= horizontalCancelRadius && Mathf.Abs(toAnchor.y) <= verticalCancelRadius;

        if (dist <= cancelRadius || nearByAxis || (joint.enabled && joint.distance <= minDistance + 0.05f && dist <= cancelRadius * 1.35f))
        {
            FinishAtAnchor();
            return;
        }

        if (!joint.enabled)
        {
            joint.connectedAnchor = anchorPoint;
            joint.distance = Mathf.Clamp(dist, minDistance, maxDistance);
            joint.enabled = true;
        }

        Vector2 dir = toAnchor / dist;
        Vector2 tangent = new Vector2(-dir.y, dir.x);

        if (Mathf.Abs(moveInput) > 0.01f)
        {
            float sign = Mathf.Sign(moveInput);
            if (Vector2.Dot(tangent, new Vector2(sign, 0f)) < 0f)
            {
                tangent = -tangent;
            }
            rb.AddForce(tangent * (Mathf.Abs(moveInput) * swingForce), ForceMode2D.Force);
        }

        if (pullForce > 0.01f)
        {
            rb.AddForce(dir * pullForce, ForceMode2D.Force);
        }

        if (reelSpeed > 0.01f)
        {
            joint.distance = Mathf.Max(minDistance, joint.distance - reelSpeed * Time.fixedDeltaTime);
        }

        if (rb.linearVelocity.magnitude > maxSpeed)
        {
            rb.linearVelocity = rb.linearVelocity.normalized * maxSpeed;
        }
    }

    private void LateUpdate()
    {
        if (state == HookState.Idle) return;

        Vector3 origin = GetOrigin();
        Vector3 end = state == HookState.Anchored ? (Vector3)anchorPoint : (Vector3)hookPos;

        line.SetPosition(0, origin);
        line.SetPosition(1, end);

        if (hookHead != null)
        {
            hookHead.position = end;
            Vector2 dir = end - origin;
            if (dir.sqrMagnitude > 0.0001f)
            {
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                hookHead.rotation = Quaternion.Euler(0f, 0f, angle);
            }
        }
    }

    private Vector2 GetOrigin()
    {
        return fireOrigin != null ? (Vector2)fireOrigin.position : (Vector2)transform.position;
    }
}