using _LumenLib.PoolingSystem.Runtime;
using Members.KJS._01.Scripts.Modules;
using UnityEngine;

/// <summary>적이 떨군 골드. 퍼지며 튀어나온 뒤 플레이어를 끝까지 쫓아가고, 닿으면 지갑에 들어간다.</summary>
public class GoldDrop : PoolingObject
{
    private const float Drag = 5f;
    private const float FlipSpeed = 7f;

    [Tooltip("튀어나온 뒤 쫓아가기 시작할 때까지의 시간. 한꺼번에 몰려오지 않게 이 사이에서 고른다")]
    [SerializeField] private Vector2 followDelay = new(0.45f, 0.8f);
    [SerializeField] private float followAcceleration = 45f;
    [SerializeField] private float pickupRange = 0.6f;
    [SerializeField] private Color pickupColor = new(1f, 0.82f, 0.3f);
    [Tooltip("빙글빙글 도는 그림")]
    [SerializeField] private Transform visual;

    private PlayerWallet _wallet;
    private int _amount;
    private Vector2 _velocity;
    private float _followSpeed;
    private float _delay;
    private float _age;
    private float _flipOffset;
    private Vector3 _visualScale;

    private void Awake() => _visualScale = visual.localScale;

    public override void Init()
    {
        _wallet = null;
        _velocity = Vector2.zero;
        _followSpeed = 0f;
        _age = 0f;
        _delay = Random.Range(followDelay.x, followDelay.y);
        _flipOffset = Random.value * Mathf.PI;
    }

    /// <summary>velocity로 튀어나온다. wallet에 닿으면 amount만큼 들어간다.</summary>
    public void Launch(PlayerWallet wallet, int amount, Vector2 velocity)
    {
        _wallet = wallet;
        _amount = amount;
        _velocity = velocity;
    }

    private void Update()
    {
        _age += Time.deltaTime;
        float flip = Mathf.Cos(_age * FlipSpeed + _flipOffset);
        visual.localScale = new Vector3(_visualScale.x * flip, _visualScale.y, _visualScale.z);

        _velocity *= Mathf.Exp(-Drag * Time.deltaTime);
        transform.position += (Vector3)(_velocity * Time.deltaTime);

        if (_age >= _delay && _wallet != null)
            Follow();
    }

    private void Follow()
    {
        _followSpeed += followAcceleration * Time.deltaTime;
        Vector2 target = _wallet.transform.position;
        Vector2 position = Vector2.MoveTowards(transform.position, target, _followSpeed * Time.deltaTime);
        transform.position = new Vector3(position.x, position.y, transform.position.z);
        if (Vector2.Distance(position, target) > pickupRange) return;

        _wallet.AddGold(_amount);
        CombatParticles.Instance.Splash(position, Vector2.up, pickupColor, 3);
        ReturnToPool();
    }
}
