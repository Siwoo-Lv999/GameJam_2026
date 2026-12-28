using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Rigidbody2D))]
public class ShopNPC2D : MonoBehaviour
{
    public Transform player;
    public string shopSceneName = "Shop";
    public float moveSpeed = 1.5f;
    public float patrolDistance = 1.5f;
    public float waitTime = 0.8f;
    public float interactRange = 2.5f;
    public GameObject promptUI;
    public string promptText = "F";
    public Vector3 promptOffset = new Vector3(0f, 1.35f, 0f);
    public float promptFontSize = 6f;

    private Rigidbody2D rb;
    private TextMeshPro runtimePrompt;
    private Vector2 startPos;
    private int direction = 1;
    private float waitTimer;
    private bool isWaiting;
    private bool playerInRange;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        startPos = rb.position;

        if (player == null)
        {
            PlayerMove playerMove = FindFirstObjectByType<PlayerMove>();
            if (playerMove != null)
            {
                player = playerMove.transform;
            }
        }

        SetupRuntimePrompt();
    }

    private void SetupRuntimePrompt()
    {
        if (promptUI != null)
        {
            promptUI.SetActive(false);
            return;
        }

        GameObject go = new GameObject("ShopPromptText");
        runtimePrompt = go.AddComponent<TextMeshPro>();
        runtimePrompt.text = promptText;
        runtimePrompt.fontSize = promptFontSize;
        runtimePrompt.alignment = TextAlignmentOptions.Center;
        runtimePrompt.color = Color.white;

        MeshRenderer renderer = go.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            renderer.sortingOrder = 50;
        }

        go.SetActive(false);
    }

    private void Update()
    {
        if (player == null)
        {
            PlayerMove playerMove = FindFirstObjectByType<PlayerMove>();
            if (playerMove != null)
            {
                player = playerMove.transform;
            }
        }

        playerInRange = player != null && Vector2.Distance(transform.position, player.position) <= interactRange;
        SetPromptActive(playerInRange);

        if (playerInRange && Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
        {
            SceneManager.LoadScene(shopSceneName);
        }
    }

    private void FixedUpdate()
    {
        if (playerInRange)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        if (isWaiting)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            waitTimer -= Time.fixedDeltaTime;
            if (waitTimer <= 0f)
            {
                isWaiting = false;
                direction *= -1;
                Flip();
            }
            return;
        }

        float offsetX = rb.position.x - startPos.x;
        if (direction > 0 && offsetX >= patrolDistance)
        {
            StartWait();
            return;
        }

        if (direction < 0 && offsetX <= -patrolDistance)
        {
            StartWait();
            return;
        }

        rb.linearVelocity = new Vector2(direction * moveSpeed, rb.linearVelocity.y);
    }

    private void LateUpdate()
    {
        if (!playerInRange) return;

        if (runtimePrompt != null)
        {
            runtimePrompt.transform.position = transform.position + promptOffset;
            runtimePrompt.transform.rotation = Quaternion.identity;
            runtimePrompt.transform.localScale = Vector3.one;
            runtimePrompt.text = promptText;
            runtimePrompt.fontSize = promptFontSize;
        }
        else if (promptUI != null)
        {
            Transform promptTransform = promptUI.transform;
            if (promptTransform.parent == transform)
            {
                Vector3 localScale = promptTransform.localScale;
                localScale.x = Mathf.Abs(localScale.x) * (transform.localScale.x < 0f ? -1f : 1f);
                promptTransform.localScale = localScale;
            }
            else
            {
                promptTransform.position = transform.position + promptOffset;
            }
        }
    }

    private void SetPromptActive(bool active)
    {
        if (runtimePrompt != null)
        {
            runtimePrompt.gameObject.SetActive(active);
        }

        if (promptUI != null)
        {
            promptUI.SetActive(active);
        }
    }

    private void OnDestroy()
    {
        if (runtimePrompt != null)
        {
            Destroy(runtimePrompt.gameObject);
        }
    }

    private void StartWait()
    {
        isWaiting = true;
        waitTimer = waitTime;
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
    }

    private void Flip()
    {
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * direction;
        transform.localScale = scale;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 origin = Application.isPlaying ? (Vector3)startPos : transform.position;
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(origin + Vector3.left * patrolDistance, origin + Vector3.right * patrolDistance);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactRange);
    }
}