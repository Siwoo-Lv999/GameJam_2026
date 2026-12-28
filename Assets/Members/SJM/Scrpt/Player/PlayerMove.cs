using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
[RequireComponent(typeof(PlayerInput))]
public class PlayerMove : MonoBehaviour
{
    public float moveSpeed = 12f;
    public float jumpForce = 12f;
    public float groundProbeDistance = 0.08f;
    public LayerMask groundLayer;
    public GrappleHook2D grappleHook;

    private Rigidbody2D rb;
    private BoxCollider2D boxCol;
    private float moveInput;
    private bool jumpRequested;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        boxCol = GetComponent<BoxCollider2D>();
        rb.freezeRotation = true;

        if (grappleHook == null)
        {
            grappleHook = GetComponent<GrappleHook2D>();
        }
    }

    public void OnMove(InputValue value)
    {
        Vector2 input = value.Get<Vector2>();
        moveInput = input.x;

        if (Mathf.Abs(moveInput) > 0.01f && (grappleHook == null || !grappleHook.IsGrappling))
        {
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * Mathf.Sign(moveInput);
            transform.localScale = scale;
        }
    }

    public void OnJump(InputValue value)
    {
        if (value.isPressed)
        {
            jumpRequested = true;
        }
    }

    private bool IsGrounded()
    {
        Bounds bounds = boxCol.bounds;
        Vector2 origin = new Vector2(bounds.center.x, bounds.min.y - groundProbeDistance * 0.5f);
        Vector2 size = new Vector2(bounds.size.x * 0.85f, groundProbeDistance);
        RaycastHit2D hit = Physics2D.BoxCast(origin, size, 0f, Vector2.down, groundProbeDistance, groundLayer);
        return hit.collider != null;
    }

    private void FixedUpdate()
    {
        if (grappleHook != null && grappleHook.IsGrappling)
        {
            jumpRequested = false;
            return;
        }

        rb.linearVelocity = new Vector2(moveInput * moveSpeed, rb.linearVelocity.y);

        if (jumpRequested)
        {
            jumpRequested = false;
            if (IsGrounded())
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            }
        }
    }
}