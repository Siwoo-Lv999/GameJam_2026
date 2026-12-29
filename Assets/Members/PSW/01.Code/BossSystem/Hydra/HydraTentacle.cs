using System;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra
{
    /// <summary>
    /// 히드라의 촉수 하나. 끝이 갈 곳만 정하면 나머지 마디는 IK가 따라온다.
    /// 공격 상태는 Stab이나 Sweep을 부르기만 하고, 예고부터 돌아오기까지는 촉수가 알아서 한다.
    /// </summary>
    public class HydraTentacle : MonoBehaviour, IBodyMark
    {
        private enum Phase { Idle, Aim, Lock, Strike, Hold, SweepReady, Sweep, SwingReady, Swing, Retract, Limp, Latch, PlantReady, Extend, Sustain, Withdraw, Coil }

        [Header("Shape")]
        [Tooltip("촉수 그림을 마디를 따라 입히는 선. 그림의 왼쪽이 뿌리, 오른쪽이 끝")]
        [SerializeField] private LineRenderer line;
        [Tooltip("찌를 곳을 미리 보여 주는 선")]
        [SerializeField] private LineRenderer aimLine;
        [SerializeField, Range(0f, 120f)] private float maxBend = 40f;

        [Header("Idle")]
        [Tooltip("쉴 때 뻗는 방향. 0은 위, 양수는 왼쪽")]
        [SerializeField] private float restAngle;
        [SerializeField] private float restLength = 4f;
        [SerializeField] private float swayAngle = 14f;
        [SerializeField] private float swaySpeed = 1.3f;
        [SerializeField] private float waveAmount = 1.2f;

        [Header("Attack")]
        [SerializeField] private float maxLength = 16f;
        [SerializeField] private float hitRadius = 0.25f;
        [SerializeField] private Color warningColor = new(1f, 0.35f, 0.3f);
        [SerializeField] private LayerMask whatIsTarget;
        [SerializeField] private LayerMask whatIsGround;

        private const int PointCount = 24;
        private const float AimLength = 1.8f;
        // 죽으면 몸이 주저앉으므로 바닥을 뚫지 않게 오그라든다
        private const float LimpLength = 2.4f;
        private const float BlinkInterval = 0.08f;

        /// <summary>촉수에 맞아 실제로 데미지를 입은 대상을 넘긴다</summary>
        public event Action<HealthModule> OnHit;

        internal bool IsPlanted => _phase == Phase.Sustain;
        public bool IsIdle => _phase == Phase.Idle;
        public Renderer Mark => aimLine;
        public float MaxLength => maxLength;
        public Vector2 TipPosition => _tipPosition;
        public Vector2 RestDirection => GetDirection(restAngle);

        private readonly Vector3[] _linePoints = new Vector3[PointCount];

        private IkChain _chain;
        private Phase _phase;
        private float _phaseEndTime;
        private float _length;
        private float _seed;
        private float _lineWidth;
        private float _widthScale = 1f;
        private Color _color;
        private Color _tint = Color.white;

        private Vector2 _tipPosition;
        private Vector2 _aimPoint;
        private Vector2 _strikePoint;
        private Transform _target;
        private TentacleStab _stab;

        private TentacleSweep _sweep;
        private Vector2 _sweepStart;
        private Vector2 _sweepEnd;

        private TentacleSwing _swing;
        private float _swingStartAngle;
        private float _swingArc;

        // A planted joint splits this arm into a harmless reach and a striking tip.
        private IkChain _extension;
        private Vector3[] _extendedPoints;
        private Vector2 _plant, _end, _origin;
        private float _warning, _travel, _hold, _lift, _reach;
        private int _damage;
        private BossSound _sound, _hitSound;
        private float _coilSide, _coilStart;
        private bool _returningFromPlant;
        private bool Extended => _phase is Phase.Extend or Phase.Sustain or Phase.Withdraw;

        private Vector2 Root => transform.position;

        private void Awake()
        {
            _chain = new IkChain(PointCount, maxBend);
            _color = line.startColor;
            _lineWidth = line.widthMultiplier;
            _seed = restAngle * 0.1f;
            _length = restLength;
            ResetPose();
            line.positionCount = PointCount;
            aimLine.positionCount = 2;
            aimLine.enabled = false;
        }

        #region Command

        /// <summary>몸이 순간이동했을 때 촉수가 옛 자리에서 끌려오지 않게 한다.</summary>
        public void ResetPose()
        {
            _length = restLength;
            _tipPosition = GetRestPoint();
            _chain.Reset(Root, _tipPosition);
        }

        /// <summary>대상을 따라가며 조준하다가 찌른다.</summary>
        public void Stab(TentacleStab stab, Transform target)
        {
            _target = target;
            Stab(stab, target.position);
        }

        /// <summary>정해진 곳을 찌른다.</summary>
        public void Stab(TentacleStab stab, Vector2 point)
        {
            _stab = stab;
            _aimPoint = point;
            SetPhase(Phase.Aim, stab.aimTime);
        }

        /// <summary>start에서 바닥을 스치며 end까지 휩쓴다. 두 점은 바닥 높이로 넣는다.</summary>
        public void Sweep(TentacleSweep sweep, Vector2 start, Vector2 end)
        {
            _sweep = sweep;
            _sweepStart = start;
            _sweepEnd = end;
            SetPhase(Phase.SweepReady, sweep.readyTime);
        }

        /// <summary>뿌리를 가운데 두고 둥글게 휘두른다. 각도는 0이 오른쪽이고 arc가 양수면 반시계 방향이다.</summary>
        public void Swing(TentacleSwing swing, float startAngle, float arc)
        {
            _swing = swing;
            _swingStartAngle = startAngle;
            _swingArc = arc;
            SetPhase(Phase.SwingReady, swing.readyTime);
        }

        /// <summary>대상에 들러붙는다. Cancel을 부를 때까지 촉수 끝이 대상을 따라다닌다.</summary>
        internal void Plant(Vector2 start, Vector2 end, float warning, float hold, int damage,
            BossSound sound, BossSound hitSound, float lift = 0f)
        {
            _extension ??= new IkChain(PointCount, maxBend);
            _extendedPoints ??= new Vector3[PointCount * 2 - 1];
            _origin = _tipPosition;
            _plant = start;
            _end = end;
            _lift = lift;
            _warning = Mathf.Max(.01f, warning);
            _travel = Mathf.Clamp(Vector2.Distance(start, end) / 60f, .08f, .18f);
            _hold = Mathf.Max(.01f, hold);
            _damage = damage;
            _sound = sound;
            _hitSound = hitSound;
            aimLine.enabled = true;
            SetPhase(Phase.PlantReady, _warning);
        }

        private float Progress(float duration) => Mathf.Clamp01(1f - (_phaseEndTime - Time.time) / duration);

        private void UpdatePlant()
        {
            switch (_phase)
            {
                case Phase.PlantReady:
                    float ready = Mathf.SmoothStep(0f, 1f, Progress(_warning));
                    _tipPosition = Vector2.Lerp(_origin, _plant, ready);
                    Vector2 offset = Vector2.up * (_lift * ready);
                    aimLine.SetPosition(0, _plant + offset);
                    aimLine.SetPosition(1, _end + offset);
                    if (Time.time < _phaseEndTime) return;
                    aimLine.enabled = false;
                    _reach = 0f;
                    _extension.Reset(_plant, _plant);
                    SetPhase(Phase.Extend, _travel);
                    BossSfx.Play(_sound);
                    break;
                case Phase.Extend:
                    _reach = Progress(_travel);
                    if (_reach >= 1f) SetPhase(Phase.Sustain, _hold);
                    break;
                case Phase.Sustain:
                    float t = Progress(_hold);
                    _tipPosition = _plant + Vector2.up * (_lift * Mathf.Sin(Mathf.PI * t));
                    if (t >= 1f) SetPhase(Phase.Withdraw, _travel);
                    break;
                case Phase.Withdraw:
                    _reach = 1f - Mathf.SmoothStep(0f, 1f, Progress(_travel));
                    if (_reach <= 0f) Cancel();
                    break;
            }
        }

        internal void Coil(Transform target, float side)
        {
            Cancel();
            _target = target;
            _coilSide = side;
            _coilStart = Time.time;
            _origin = _tipPosition;
            _phase = Phase.Coil;
        }

        private float CoilTime => Time.time - _coilStart;
        private float Squeeze => Mathf.SmoothStep(0f, 1f, (CoilTime - .48f) / .48f);

        private Vector2 CoilPoint(float fraction)
        {
            float angle = -1.2f + fraction * 5.4f * Mathf.SmoothStep(0f, 1f, CoilTime / .48f);
            float radius = Mathf.Lerp(.84f, .36f, Squeeze);
            float shake = .045f * Squeeze * Mathf.Sin(CoilTime * 85f);
            return (Vector2)_target.position + new Vector2(
                _coilSide * Mathf.Cos(angle) * radius + shake,
                Mathf.Sin(angle) * (radius + .18f) + _coilSide * .12f);
        }

        public void Latch(Transform target)
        {
            _target = target;
            _phase = Phase.Latch;
        }

        /// <summary>하던 공격을 그만두고 돌아간다.</summary>
        public void Cancel()
        {
            _target = null;
            aimLine.enabled = false;
            if (Extended || _phase is Phase.PlantReady or Phase.Coil)
            {
                line.positionCount = PointCount;
                _returningFromPlant = true;
            }
            if (_phase != Phase.Idle && _phase != Phase.Limp)
                _phase = Phase.Retract;
        }

        /// <summary>힘이 빠져 축 늘어진다. 죽을 때 쓴다.</summary>
        public void GoLimp()
        {
            Cancel();
            _phase = Phase.Limp;
        }

        /// <summary>늘어졌던 촉수에 다시 힘이 들어간다.</summary>
        public void WakeUp()
        {
            if (_phase == Phase.Limp)
                _phase = Phase.Retract;
        }

        public void SetTint(Color tint) => _tint = tint;

        public void SetWidthScale(float scale) => _widthScale = scale;

        #endregion

        // 몸이 이번 프레임에 뿌리를 옮긴 뒤에 풀어야 촉수가 몸에서 떨어져 보이지 않는다
        private void LateUpdate()
        {
            UpdatePhase();
            UpdateChain();
            Draw();
        }

        private void UpdatePhase()
        {
            switch (_phase)
            {
                case Phase.PlantReady:
                case Phase.Extend:
                case Phase.Sustain:
                case Phase.Withdraw:
                    UpdatePlant();
                    break;
                case Phase.Idle:
                    Follow(GetRestPoint(), 5f);
                    break;
                case Phase.Aim:
                    if (_target != null)
                        _aimPoint = _target.position;
                    Aim();
                    if (Time.time >= _phaseEndTime)
                        SetPhase(Phase.Lock, _stab.lockTime);
                    break;
                case Phase.Lock:
                    Aim();
                    if (Time.time >= _phaseEndTime)
                        StartStrike();
                    break;
                case Phase.Strike:
                    _tipPosition = Vector2.MoveTowards(_tipPosition, _strikePoint, _stab.strikeSpeed * Time.deltaTime);
                    if (_tipPosition == _strikePoint)
                        SetPhase(Phase.Hold, _stab.holdTime);
                    break;
                case Phase.Hold:
                    if (Time.time >= _phaseEndTime)
                        Cancel();
                    break;
                case Phase.SweepReady:
                    Follow(GetSweepPoint(0f), 8f);
                    if (Time.time >= _phaseEndTime)
                    {
                        SetPhase(Phase.Sweep, _sweep.sweepTime);
                        BossSfx.Play(_sweep.sound);
                    }
                    break;
                case Phase.Sweep:
                    float progress = Mathf.Clamp01(1f - (_phaseEndTime - Time.time) / _sweep.sweepTime);
                    _tipPosition = GetSweepPoint(progress);
                    if (progress >= 1f)
                        Cancel();
                    break;
                case Phase.SwingReady:
                    Follow(GetSwingPoint(0f), 8f);
                    if (Time.time >= _phaseEndTime)
                    {
                        SetPhase(Phase.Swing, _swing.swingTime);
                        BossSfx.Play(_swing.sound);
                    }
                    break;
                case Phase.Swing:
                    float swung = Mathf.Clamp01(1f - (_phaseEndTime - Time.time) / _swing.swingTime);
                    _tipPosition = GetSwingPoint(swung);
                    if (swung >= 1f)
                        Cancel();
                    break;
                case Phase.Retract:
                    Follow(GetRestPoint(), 7f);
                    if (Vector2.Distance(_tipPosition, GetRestPoint()) < 0.6f)
                    {
                        _returningFromPlant = false;
                        _phase = Phase.Idle;
                    }
                    break;
                case Phase.Coil:
                    if (!_target) Cancel();
                    else _tipPosition = Vector2.Lerp(_origin, CoilPoint(0f), Mathf.SmoothStep(0f, 1f, CoilTime / .15f));
                    break;
                case Phase.Latch:
                    if (_target == null)
                        Cancel();
                    else
                        _tipPosition = _target.position;
                    break;
                case Phase.Limp:
                    Follow(Root + new Vector2(RestDirection.x * 1.8f, -LimpLength * 0.7f), 2.5f);
                    break;
            }
        }

        private void SetPhase(Phase phase, float duration)
        {
            _phase = phase;
            _phaseEndTime = Time.time + duration;
        }

        // 노린 쪽으로 짧게 움츠려서 어디를 찌를지 보여 준다
        private void Aim()
        {
            _strikePoint = GetStrikePoint();
            Follow(Root + (_strikePoint - Root).normalized * AimLength, 12f);

            aimLine.enabled = true;
            aimLine.SetPosition(0, Root);
            aimLine.SetPosition(1, _strikePoint);
        }

        private void StartStrike()
        {
            _target = null;
            aimLine.enabled = false;
            _phase = Phase.Strike;
            BossSfx.Play(_stab.sound);
        }

        // 노린 곳을 지나서 땅에 닿으면 거기에 박힌다
        private Vector2 GetStrikePoint()
        {
            Vector2 toAim = _aimPoint - Root;
            Vector2 direction = toAim.normalized;
            float distance = Mathf.Min(toAim.magnitude + _stab.overshoot, maxLength);
            float freeDistance = _stab.isBlockedByGround ? 0f : Mathf.Min(toAim.magnitude, distance);
            RaycastHit2D hit = Physics2D.Raycast(Root + direction * freeDistance, direction, distance - freeDistance, whatIsGround);

            return Root + direction * (hit ? freeDistance + hit.distance : distance);
        }

        private Vector2 GetSweepPoint(float progress)
        {
            Vector2 point = Vector2.Lerp(_sweepStart, _sweepEnd, Mathf.SmoothStep(0f, 1f, progress));
            float edge = Mathf.Abs(progress * 2f - 1f);
            point.y += _sweep.groundGap + _sweep.lift * edge * edge * edge * edge;
            return point;
        }

        private Vector2 GetSwingPoint(float progress)
        {
            float angle = _swingStartAngle + _swingArc * Mathf.SmoothStep(0f, 1f, progress);
            return Root + (Vector2)(Quaternion.Euler(0f, 0f, angle) * Vector3.right) * _swing.radius;
        }

        private Vector2 GetRestPoint()
        {
            float time = Time.time * swaySpeed + _seed;
            float reach = restLength * (0.85f + Mathf.Sin(time * 0.7f) * 0.08f);
            return Root + GetDirection(restAngle + Mathf.Sin(time) * swayAngle) * reach;
        }

        // 뿌리가 달린 갓이 기울면 촉수 방향도 같이 기운다
        private Vector2 GetDirection(float angle) => Quaternion.Euler(0f, 0f, angle) * transform.up;

        private void Follow(Vector2 point, float sharpness) =>
            _tipPosition = Vector2.Lerp(_tipPosition, point, 1f - Mathf.Exp(-sharpness * Time.deltaTime));

        private void UpdateChain()
        {
            // 쉴 때는 느슨하게 늘어뜨리고, 찌를 때는 팽팽하게 당긴다
            bool isTense = _phase is Phase.Strike or Phase.Hold or Phase.Latch or Phase.Swing;
            float distance = Vector2.Distance(Root, _tipPosition);
            _length = Mathf.MoveTowards(_length, isTense ? 0f : GetSlackLength(), 25f * Time.deltaTime);
            _length = Mathf.Max(_length, distance * 1.02f);

            if (!isTense)
                _chain.Wave(waveAmount * Time.deltaTime, Time.time * swaySpeed * 2f + _seed);
            if (Extended || _phase == Phase.PlantReady)
                _length = distance * 1.01f;
            else if (_returningFromPlant)
                _length = Mathf.Max(restLength, distance * 1.02f);
            _chain.Solve(Root, _tipPosition, _length);
            if (!Extended) return;

            Vector2 joint = _chain.Tip;
            Vector2 tip = _tipPosition + (_end - _plant) * _reach;
            float reach = Vector2.Distance(joint, tip);
            // Carry the joints with the moving base during the floor sweep.
            Vector2 shift = joint - _extension.Points[0];
            for (int i = 0; i < PointCount; i++)
                _extension.Points[i] += shift;
            _extension.Wave(waveAmount * Time.deltaTime, Time.time * swaySpeed * 2f + _seed);
            _extension.Solve(joint, tip, reach + Mathf.Min(.015f, reach * .002f));
        }

        private float GetSlackLength() => _phase switch
        {
            Phase.Aim or Phase.Lock => AimLength * 1.3f,
            Phase.Limp => LimpLength,
            _ => restLength
        };

        private void Draw()
        {
            bool coiling = _phase == Phase.Coil;
            Vector3[] points = Extended || coiling ? _extendedPoints : _linePoints;
            float z = transform.position.z;
            for (int i = 0; i < points.Length; i++)
            {
                Vector2 point;
                if (i < PointCount) point = _chain.Points[i];
                else if (coiling)
                {
                    float fraction = (i - PointCount + 1f) / (PointCount - 1);
                    point = Vector2.Lerp(_chain.Tip, CoilPoint(fraction), Mathf.SmoothStep(0f, 1f, CoilTime / .15f));
                }
                else point = _extension.Points[i - PointCount + 1];
                points[i] = new Vector3(point.x, point.y, z);
            }
            if (line.positionCount != points.Length) line.positionCount = points.Length;
            line.SetPositions(points);
            line.widthMultiplier = _lineWidth * _widthScale * (coiling ? 1f + .45f * Squeeze : 1f);

            bool isWarning = _phase is Phase.Aim or Phase.Lock or Phase.SweepReady or Phase.SwingReady or Phase.PlantReady;
            bool isBlinkOn = (int)(Time.time / BlinkInterval) % 2 == 0;
            line.startColor = line.endColor = (isWarning && isBlinkOn || coiling && Squeeze > .8f) ? warningColor : _color * _tint;
        }

        private void FixedUpdate()
        {
            if ((_phase is Phase.Extend or Phase.Sustain) && _reach > 0f)
                Hit(1, _damage, _hitSound, _extension.Points);
            else if (_phase is Phase.Strike or Phase.Hold)
                Hit(1, _stab.damage, _stab.hitSound);
            else if (_phase == Phase.Sweep)
                Hit(Mathf.Max(1, Mathf.RoundToInt(_sweep.hitFrom * (PointCount - 1))), _sweep.damage, _sweep.hitSound);
            else if (_phase == Phase.Swing)
                Hit(1, _swing.damage, _swing.hitSound);
        }

        // 계속 닿아 있어도 플레이어의 피격 무적 시간이 연속으로 맞는 것을 막는다
        private void Hit(int from, int damage, BossSound hitSound, Vector2[] points = null)
        {
            points ??= _chain.Points;
            for (int i = from; i < points.Length; i++)
            {
                Vector2 start = points[i - 1];
                Vector2 segment = points[i] - start;
                RaycastHit2D hit = Physics2D.CircleCast(start, hitRadius, segment.normalized, segment.magnitude, whatIsTarget);

                if (!hit || !hit.collider.TryGetComponent(out HealthModule health)) continue;

                int before = health.Health;
                health.CastDamage(damage);
                if (health.Health < before)
                {
                    BossSfx.PlayHit(hitSound);
                    OnHit?.Invoke(health);
                }
                return;
            }
        }
    }
}
