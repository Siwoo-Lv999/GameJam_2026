using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.BossSystem.Hydra;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Amoeba
{
    /// <summary>위족에 붙은 대상을 그 아메바 쪽으로 끌어당긴다.</summary>
    // 플레이어가 이번 스텝에 어디로 갈지 정한 뒤에 끌어당긴다
    [DefaultExecutionOrder(20)]
    public class GrabModule : MonoModule
    {
        [Tooltip("끌려가는 속도. 플레이어 달리기는 8.5")]
        [SerializeField] private float pullSpeed = 13f;
        [Tooltip("아메바와 이만큼 가까워지면 놓는다")]
        [SerializeField] private float releaseDistance = 2f;
        [Tooltip("붙잡힌 곳보다 이만큼 멀어지면 끊어진다. 대시로 뿌리칠 수 있다")]
        [SerializeField] private float breakDistance = 1.2f;
        [SerializeField] private LayerMask whatIsGround;

        // 바닥에 붙은 채로는 위로 끌려가지 않는다
        private const float LiftHeight = 0.15f;

        public bool IsGrabbing => _tentacle != null;

        private PullMove _pull;
        private HydraTentacle _tentacle;
        private AmoebaCell _cell;
        private HealthModule _target;
        private Rigidbody2D _rigid;
        private float _maxDistance;
        private float _endTime;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _pull = new PullMove(whatIsGround);
        }

        public void Grab(HydraTentacle tentacle, HealthModule target, float duration)
        {
            if (!target.TryGetComponent(out _rigid)) return;

            _tentacle = tentacle;
            _cell = tentacle.GetComponentInParent<AmoebaCell>();
            _target = target;
            _endTime = Time.time + duration;
            _maxDistance = Vector2.Distance(tentacle.transform.position, _rigid.position) + breakDistance;

            _rigid.position += Vector2.up * LiftHeight;
            tentacle.Latch(target.transform);
            BossSfx.Play(BossSound.CoPull);
        }

        public void Release()
        {
            if (!IsGrabbing) return;

            _tentacle.Cancel();
            _tentacle = null;
            BossSfx.Stop(BossSound.CoPull);
        }

        private void OnDisable()
        {
            if (IsGrabbing) BossSfx.Stop(BossSound.CoPull);
        }

        private void FixedUpdate()
        {
            if (!IsGrabbing) return;

            // 붙잡고 있던 아메바가 죽으면 놓친다
            if (!_cell.IsAlive || _target == null || _target.IsDead || Time.time >= _endTime)
            {
                Release();
                return;
            }

            Vector2 root = _tentacle.transform.position;
            float distance = Vector2.Distance(root, _rigid.position);
            if (distance <= releaseDistance || distance > _maxDistance)
            {
                Release();
                return;
            }

            // 떨어지는 속도가 쌓이면 위로 끌려가지 않는다
            Vector2 velocity = _rigid.linearVelocity;
            _rigid.linearVelocity = new Vector2(velocity.x, Mathf.Max(velocity.y, 0f));
            _pull.Pull(_rigid, root, pullSpeed);
        }
    }
}
