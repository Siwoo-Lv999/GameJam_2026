using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.BossSystem.Tupan;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Amoeba
{
    /// <summary>
    /// 가운데 아메바와 상하좌우의 아메바 넷을 하나의 군체로 묶는다. 결합과 분리를 맡고 체력을 함께 쓰게 한다.
    /// </summary>
    public class AmoebaColonyModule : MonoModule, IBossArea
    {
        private enum Formation { Joined, Split }

        [SerializeField] private AmoebaCell core;
        [Tooltip("위, 오른쪽, 아래, 왼쪽 순서")]
        [SerializeField] private AmoebaCell[] petals;

        [Header("Joined")]
        [Tooltip("결합했을 때 가운데에서 주변 아메바까지의 거리")]
        [SerializeField] private float joinDistance = 1.7f;
        [SerializeField] private float swayAngle = 6f;
        [SerializeField] private float swaySpeed = 0.9f;

        [Header("Move")]
        [SerializeField] private float moveSpeed = 2.5f;
        [Tooltip("플레이어와 가로로 이만큼 떨어진 곳을 맴돈다")]
        [SerializeField] private float keepDistance = 5f;
        [Tooltip("플레이어보다 이만큼 위에 떠 있는다")]
        [SerializeField] private float hoverHeight = 2.5f;

        [Header("Split")]
        [Tooltip("가운데에서 튀어나가는 거리 (좌우, 상하)")]
        [SerializeField] private Vector2 splitDistance = new(8f, 5f);
        [SerializeField] private float floatAmount = 0.35f;

        [Header("Place")]
        [Tooltip("아메바 하나와 벽 사이에 두는 거리")]
        [SerializeField] private float cellMargin = 1.8f;
        [Tooltip("월드 좌표. 보스방이 넣어 준다. 크기가 0이면 벽을 신경 쓰지 않는다")]
        [SerializeField] private Rect moveArea;

        [Header("Phase")]
        [Tooltip("체력이 이 비율까지 줄면 공격을 멈추고 재결합한다")]
        [SerializeField, Range(0f, 1f)] private float phaseShiftRatio = 0.1f;
        [Tooltip("재결합한 뒤 가운데 아메바에서 나오는 보스. 비우면 여기서 전투가 끝난다")]
        [SerializeField] private Boss nextPhasePrefab;

        // 위, 오른쪽, 아래, 왼쪽
        private static readonly Vector2[] Directions = { Vector2.up, Vector2.right, Vector2.down, Vector2.left };

        private const float JoinedFollowTime = 0.08f;
        private const float ArriveDistance = 0.4f;

        public Rect MoveArea { get => moveArea; set => moveArea = value; }
        public AmoebaCell Core => core;
        public int PetalCount => petals.Length;
        public bool IsJoined => _formation == Formation.Joined;

        /// <summary>켜면 플레이어 쪽으로 천천히 떠다닌다</summary>
        public bool IsDrifting { get; set; }

        /// <summary>주변 아메바를 가운데 쪽으로 당기는 정도. 1이 보통</summary>
        public float JoinScale { get; set; } = 1f;

        /// <summary>주변 아메바가 전부 제자리에 왔는지</summary>
        public bool HasArrived
        {
            get
            {
                for (int i = 0; i < petals.Length; i++)
                    if (Vector2.Distance(petals[i].Position, GetGoal(i)) > ArriveDistance) return false;
                return true;
            }
        }

        /// <summary>공격 중인 위족이 하나도 없는지</summary>
        public bool IsAllIdle
        {
            get
            {
                foreach (AmoebaCell petal in petals)
                    if (!petal.IsIdle) return false;
                return core.IsIdle;
            }
        }

        private readonly Vector2[] _anchors = new Vector2[4];

        private Boss _boss;
        private HealthModule _health;
        private Formation _formation;
        private Vector2 _corePosition;
        private float _followTime = JoinedFollowTime;
        private float _lastHitTime = -1f;
        private bool _isPhaseShifted;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            _boss = owner as Boss;
            _health = owner.GetComponent<HealthModule>();
            _corePosition = core.Position;
        }

        public AmoebaCell GetPetal(int index) => petals[index];

        public Vector2 GetDirection(int index) => Directions[index];

        #region Health

        /// <summary>아메바가 맞은 데미지를 보스 체력에서 뺀다. 실제로 들어간 데미지를 돌려준다.</summary>
        public int ReceiveDamage(int value)
        {
            // 붙어 있는 아메바 여럿이 한 번에 맞아도 한 번만 들어간다
            if (value <= 0 || _isPhaseShifted || _health.IsDead || Time.time == _lastHitTime) return 0;

            _lastHitTime = Time.time;

            int limit = Mathf.CeilToInt(_health.MaxHealth * phaseShiftRatio);
            int damage = Mathf.Min(value, _health.Health - limit);
            _health.CastDamage(damage);

            if (_health.Health <= limit)
            {
                _isPhaseShifted = true;
                _boss.ChangeState(BossStateType.PhaseShift);
            }

            return damage;
        }

        /// <summary>다음 보스에게 아메바들을 넘기고 전투에서 빠진다.</summary>
        public void StartNextPhase()
        {
            if (nextPhasePrefab == null)
            {
                _health.CastDamage(_health.Health);
                return;
            }

            Boss next = Instantiate(nextPhasePrefab, _corePosition, Quaternion.identity, transform.parent);
            next.SetTarget(_boss.Target);
            next.JoinGroup(_boss.Group);
            next.GetComponent<IBossArea>().MoveArea = moveArea;
            next.GetModule<InfectModule>().TakeOver(core, petals);

            _boss.Retire();
        }

        #endregion

        #region Formation

        public void Join(float time)
        {
            _formation = Formation.Joined;
            _followTime = time;
        }

        /// <summary>합쳐진 뒤에는 몸이 움직여도 뒤처지지 않게 바짝 붙는다.</summary>
        public void Tighten() => _followTime = JoinedFollowTime;

        public void Split(float time)
        {
            for (int i = 0; i < petals.Length; i++)
            {
                _anchors[i] = ClampToArea(_corePosition + Directions[i] * splitDistance, cellMargin);
                petals[i].PlaySplit();
            }

            _formation = Formation.Split;
            _followTime = time;
        }

        public void CancelAttack()
        {
            core.CancelAttack();
            foreach (AmoebaCell petal in petals)
                petal.CancelAttack();
        }

        public void Warn(Color color, float duration)
        {
            core.Warn(color, duration);
            foreach (AmoebaCell petal in petals)
                petal.Warn(color, duration);
        }

        public void Squash(float amount)
        {
            core.Squash(amount);
            foreach (AmoebaCell petal in petals)
                petal.Squash(amount);
        }

        #endregion

        private void Update()
        {
            if (IsDrifting && _boss.Target != null)
                Drift(_boss.Target.position);

            core.Follow(_corePosition, 0f, JoinedFollowTime);

            for (int i = 0; i < petals.Length; i++)
                petals[i].Follow(GetGoal(i), GetAngle(i), _followTime);

            if (_boss.Target == null) return;

            core.LookAt(_boss.Target.position);
            foreach (AmoebaCell petal in petals)
                petal.LookAt(_boss.Target.position);
        }

        private void Drift(Vector2 target)
        {
            float side = _corePosition.x < target.x ? -1f : 1f;
            Vector2 goal = target + new Vector2(side * keepDistance, hoverHeight);
            // 분리해 있어도 다시 모였을 때 벽에 닿지 않을 곳에 머문다
            _corePosition = Vector2.MoveTowards(_corePosition, ClampToArea(goal, cellMargin + joinDistance), moveSpeed * Time.deltaTime);
        }

        private Vector2 GetGoal(int index)
        {
            if (_formation == Formation.Joined)
                return _corePosition + (Vector2)(Quaternion.Euler(0f, 0f, GetSway()) * Directions[index]) * (joinDistance * JoinScale);

            float time = Time.time * 1.3f + index * 1.7f;
            return _anchors[index] + new Vector2(Mathf.Cos(time * 0.7f), Mathf.Sin(time)) * floatAmount;
        }

        // 위쪽이 바깥을 향한다. 위족이 이 방향을 따라가고 몸 그림은 돌지 않는다
        private float GetAngle(int index) => -90f * index + GetSway();

        private float GetSway() => Mathf.Sin(Time.time * swaySpeed) * swayAngle;

        private bool HasArea => moveArea.width > 0f && moveArea.height > 0f;

        private Vector2 ClampToArea(Vector2 point, float margin)
        {
            if (!HasArea) return point;

            // 방이 군체보다 작으면 가운데에 머문다
            Vector2 half = Vector2.Max(moveArea.size * 0.5f - Vector2.one * margin, Vector2.zero);
            Vector2 center = moveArea.center;
            return new Vector2(Mathf.Clamp(point.x, center.x - half.x, center.x + half.x),
                Mathf.Clamp(point.y, center.y - half.y, center.y + half.y));
        }
    }
}
