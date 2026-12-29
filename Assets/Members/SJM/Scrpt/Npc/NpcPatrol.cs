using UnityEngine;

/// <summary>
/// 처음 놓인 자리 근처를 땅을 따라 오간다. 플레이어가 가까이 오면 멈춰서 쳐다본다.
/// 구멍이나 높은 턱을 만나면 돌아서고, 맵을 새로 만들어 땅 높이가 달라져도 시작할 때 땅에 붙는다.
/// </summary>
[RequireComponent(typeof(Npc))]
public class NpcPatrol : MonoBehaviour
{
    // 한 번에 오르내릴 수 있는 턱의 높이
    private const float StepHeight = 0.6f;
    private const float SnapHeight = 6f;
    private const float SnapDepth = 30f;

    [Tooltip("그림. 오른쪽을 보고 있어야 한다")]
    [SerializeField] private SpriteRenderer visual;
    [SerializeField] private LayerMask whatIsGround;
    [SerializeField] private float moveSpeed = 1.5f;
    [Tooltip("처음 자리에서 좌우로 가는 거리. 0이면 제자리에 서 있는다")]
    [SerializeField] private float patrolDistance = 1.5f;
    [SerializeField] private float waitTime = 0.8f;

    [Header("Walk")]
    [Tooltip("걸을 때 좌우로 기우뚱하는 각도")]
    [SerializeField] private float swingAngle = 4f;
    [SerializeField] private float swingSpeed = 11f;

    private readonly RaycastHit2D[] _hits = new RaycastHit2D[1];
    private ContactFilter2D _filter;
    private Npc _npc;
    private float _startX;
    private int _direction = 1;
    private float _waitEnd;

    private void Awake()
    {
        _npc = GetComponent<Npc>();
        _filter.SetLayerMask(whatIsGround);
        _filter.useTriggers = false;
    }

    private void Start()
    {
        _startX = transform.position.x;
        // 맵이 방금 만든 땅을 콜라이더에도 반영해야 높이를 제대로 잰다
        Physics2D.SyncTransforms();
        if (TryGetGround(_startX, SnapHeight, SnapDepth, out float ground))
            SetPosition(_startX, ground);
    }

    private void Update()
    {
        if (visual == null) return;

        if (_npc.Player != null)
        {
            Look(_npc.Player.transform.position.x - transform.position.x);
            Swing(false);
            return;
        }

        bool isWalking = patrolDistance > 0f && Time.time >= _waitEnd && TryWalk();
        Swing(isWalking);
    }

    private bool TryWalk()
    {
        float x = transform.position.x + _direction * moveSpeed * Time.deltaTime;
        bool isFar = (x - _startX) * _direction > patrolDistance;

        if (isFar || !TryGetGround(x, StepHeight, StepHeight, out float ground))
        {
            _direction = -_direction;
            _waitEnd = Time.time + waitTime;
            return false;
        }

        Look(_direction);
        SetPosition(x, ground);
        return true;
    }

    private bool TryGetGround(float x, float up, float down, out float ground)
    {
        Vector2 origin = new(x, transform.position.y + up);
        bool isFound = Physics2D.Raycast(origin, Vector2.down, _filter, _hits, up + down) > 0;
        ground = isFound ? _hits[0].point.y : 0f;
        // 거리가 0이면 땅속에서 쏜 것이다
        return isFound && _hits[0].distance > 0f;
    }

    private void SetPosition(float x, float y) => transform.position = new Vector3(x, y, transform.position.z);

    private void Look(float direction)
    {
        if (Mathf.Abs(direction) > 0.1f) visual.flipX = direction < 0f;
    }

    private void Swing(bool isWalking)
    {
        float angle = isWalking ? Mathf.Sin(Time.time * swingSpeed) * swingAngle : 0f;
        visual.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 origin = Application.isPlaying ? new Vector3(_startX, transform.position.y) : transform.position;
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(origin + Vector3.left * patrolDistance, origin + Vector3.right * patrolDistance);
    }
}
