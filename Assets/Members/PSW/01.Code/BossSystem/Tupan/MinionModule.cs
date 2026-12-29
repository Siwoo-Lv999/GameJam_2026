using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.BossSystem.Amoeba;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tupan
{
    /// <summary>
    /// 앞 페이즈에서 넘겨받은 주변 아메바들을 부하로 부린다. 쫓아가서 터지고, 다시 생겨나 화면을 가리고, 모서리에서 쉰다.
    /// 언제 무엇을 할지는 보스의 상태가 정한다.
    /// </summary>
    public class MinionModule : MonoModule
    {
        private enum Phase { Hidden, Gather, Wake, Chase, Fuse, Cover, Corner, Melt }

        private class Minion
        {
            public AmoebaCell cell;
            public Phase phase;
            public Vector2 position;
            public float angle;
            public float endTime;
        }

        [Header("Life")]
        [Tooltip("하나의 체력. 쫓아오는 동안 잡으면 데미지 없이 터진다")]
        [SerializeField, Min(1)] private int minionHealth = 25;
        [Tooltip("막 생겨났을 때 보스와 떨어진 거리")]
        [SerializeField] private float gatherDistance = 2.6f;
        [SerializeField] private float meltTime = 1f;

        [Header("Chase")]
        [Tooltip("쫓아오기 전에 깜빡이는 시간")]
        [SerializeField] private float wakeTime = 0.8f;
        [Tooltip("플레이어 달리기는 8.5")]
        [SerializeField] private float chaseSpeed = 6f;
        [SerializeField] private float chaseTime = 5f;
        [Tooltip("한꺼번에 터지지 않게 하나마다 더 쫓는 시간")]
        [SerializeField] private float chaseTimeGap = 0.9f;
        [Tooltip("쫓아올 때 서로 겹치지 않게 벌리는 거리")]
        [SerializeField] private float chaseSpread = 1f;

        [Header("Explode")]
        [Tooltip("멈춰서 부풀다가 터지기까지의 시간. 플레이어가 피할 틈")]
        [SerializeField] private float fuseTime = 0.9f;
        [Tooltip("터질 때 맞는 범위. 이만큼까지 부푼다")]
        [SerializeField] private float explosionRadius = 2.6f;
        [SerializeField] private int damage = 1;

        [Header("Cover")]
        [Tooltip("화면을 가릴 때의 크기. 1이 원래 크기")]
        [SerializeField] private float coverScale = 2.7f;
        [Tooltip("화면 가운데에서 떨어진 거리. 1이면 화면 위아래 끝")]
        [SerializeField, Range(0f, 1f)] private float coverDistance = 0.5f;
        [Tooltip("화면을 가린 채 도는 속도 (도/초)")]
        [SerializeField] private float coverSpin = 25f;
        [SerializeField] private float coverFollowTime = 0.18f;
        [SerializeField] private int coverSortingOrder = 50;

        [Header("Corner")]
        [Tooltip("아메바와 벽 사이에 두는 거리")]
        [SerializeField] private float cellMargin = 1.8f;
        [Tooltip("모서리로 가는 데 걸리는 시간. 짧을수록 빠르다")]
        [SerializeField] private float cornerTime = 0.4f;

        [Header("Color")]
        [SerializeField] private Color dormantTint = new(0.5f, 0.55f, 0.6f);
        [SerializeField] private Color activeTint = new(1f, 0.52f, 0.48f);
        [SerializeField] private Color coverTint = new(1f, 0.7f, 0.66f, 0.93f);
        [SerializeField] private Color warningColor = new(1f, 0.3f, 0.25f);

        // 왼쪽 위, 오른쪽 위, 오른쪽 아래, 왼쪽 아래
        private static readonly Vector2[] Corners = { new(-1f, 1f), new(1f, 1f), new(1f, -1f), new(-1f, -1f) };
        private static readonly Vector2 DefaultRoomSize = new(24f, 12f);

        // 원래 크기일 때 몸의 반지름
        private const float CellRadius = 1.15f;
        private const float FollowTime = 0.1f;

        private readonly List<Minion> _minions = new();

        private Boss _boss;
        private TupanBodyModule _body;
        private BossBurstModule _burst;
        private AmoebaCell _core;
        private Camera _camera;
        private bool _isChaseSoundOn;

        /// <summary>부하가 전부 터져서 하나도 남지 않았는지</summary>
        public bool IsAllPopped => _minions.Count > 0 && _minions.TrueForAll(minion => minion.phase == Phase.Hidden);

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _boss = owner as Boss;
            _body = owner.GetModule<TupanBodyModule>();
            _burst = owner.GetModule<BossBurstModule>();
        }

        private void OnDestroy()
        {
            if (_core != null) Destroy(_core.gameObject);
            foreach (Minion minion in _minions)
            {
                if (minion.cell == null) continue;

                minion.cell.Health.OnDamage -= PlayHitSound;
                minion.cell.Health.OnDead -= HandleDead;
                Destroy(minion.cell.gameObject);
            }
        }

        #region Command

        /// <summary>군체의 아메바들을 넘겨받는다. 보스가 움직여도 끌려가지 않게 자식으로 두지 않는다.</summary>
        public void TakeOver(AmoebaCell core, AmoebaCell[] petals)
        {
            _core = core;
            _core.transform.SetParent(_boss.transform.parent, true);
            _body.SetFacing(_core.IsFacingRight);

            foreach (AmoebaCell petal in petals)
            {
                petal.transform.SetParent(_boss.transform.parent, true);
                petal.Health.OnDamage += PlayHitSound;
                petal.Health.OnDead += HandleDead;
                petal.Vanish();
                _minions.Add(new Minion { cell = petal, angle = petal.transform.eulerAngles.z });
            }
        }

        /// <summary>감싸인 가운데 아메바가 풀리며 보스의 모습이 드러난다. 1이 되면 없앤다.</summary>
        public void UnwrapCore(float progress)
        {
            if (_core == null) return;

            _core.SetShift(Mathf.Lerp(AmoebaCell.WrapProgress, 1f, progress));
            _core.Squash(0.06f);
            if (progress < 1f) return;

            Destroy(_core.gameObject);
            _core = null;
        }

        /// <summary>터져서 없어진 부하들을 보스 둘레에 다시 만든다.</summary>
        public void Summon()
        {
            int health = Mathf.Max(1, Mathf.RoundToInt(minionHealth * _boss.Group.HealthScale));

            foreach (Minion minion in _minions)
            {
                if (minion.phase != Phase.Hidden) continue;

                minion.position = _body.Position;
                minion.cell.Appear(_body.Position, health);
                SetPhase(minion, Phase.Gather);
            }

            BossSfx.Play(BossSound.CoSplit);
        }

        /// <summary>깜빡이다가 플레이어를 쫓아가고, 시간이 지나면 터진다.</summary>
        public void StartChase()
        {
            foreach (Minion minion in _minions)
            {
                if (minion.phase == Phase.Hidden) continue;

                SetPhase(minion, Phase.Wake, wakeTime);
                minion.cell.SetTint(activeTint);
                minion.cell.Squash(0.25f);
                minion.cell.Warn(warningColor, wakeTime);
            }

            BossSfx.Play(BossSound.ViInfect);
        }

        /// <summary>커져서 플레이어의 화면을 가린다. 가리는 동안에는 맞지 않는다.</summary>
        public void Cover()
        {
            foreach (Minion minion in _minions)
            {
                if (minion.phase == Phase.Hidden) continue;

                SetPhase(minion, Phase.Cover);
                minion.cell.SetTint(coverTint);
                minion.cell.SetSwell(coverScale);
                minion.cell.SetCovering(true, coverSortingOrder);
            }

            BossSfx.Play(BossSound.CoAttach);
        }

        /// <summary>방의 모서리로 가서 쉰다.</summary>
        public void MoveToCorners()
        {
            Rect area = _body.MoveArea;
            if (area.width <= 0f || area.height <= 0f)
                area = new Rect(_body.Position - DefaultRoomSize * 0.5f, DefaultRoomSize);
            Vector2 half = area.size * 0.5f - Vector2.one * cellMargin;

            for (int i = 0; i < _minions.Count; i++)
            {
                Minion minion = _minions[i];
                if (minion.phase == Phase.Hidden) continue;

                minion.position = area.center + Corners[i % Corners.Length] * half;
                SetPhase(minion, Phase.Corner);
                Uncover(minion);
                minion.cell.SetTint(dormantTint);
            }
        }

        public void MeltAll()
        {
            foreach (Minion minion in _minions)
            {
                if (minion.phase is Phase.Hidden or Phase.Melt) continue;

                minion.position = minion.cell.Position;
                Uncover(minion);
                SetPhase(minion, Phase.Melt, meltTime);
            }
        }

        #endregion

        private void Update()
        {
            bool isChasing = false;
            for (int i = 0; i < _minions.Count; i++)
            {
                if (_minions[i].phase == Phase.Hidden) continue;

                UpdateMinion(i, _minions[i]);
                isChasing |= _minions[i].phase == Phase.Chase;
            }

            SetChaseSound(isChasing);
        }

        private void UpdateMinion(int index, Minion minion)
        {
            switch (minion.phase)
            {
                case Phase.Gather:
                    minion.position = _body.Position + Corners[index % Corners.Length].normalized * gatherDistance;
                    break;
                case Phase.Wake:
                    if (Time.time >= minion.endTime)
                        SetPhase(minion, Phase.Chase, chaseTime + chaseTimeGap * index);
                    break;
                case Phase.Chase:
                    Chase(index, minion);
                    break;
                case Phase.Fuse:
                    if (Time.time < minion.endTime) break;
                    minion.cell.HitAround(explosionRadius, damage);
                    Pop(minion, explosionRadius);
                    return;
                case Phase.Cover:
                    minion.position = GetCoverPoint(index);
                    break;
                case Phase.Melt:
                    minion.cell.SetMelt(1f - (minion.endTime - Time.time) / Mathf.Max(meltTime, 0.01f));
                    if (Time.time < minion.endTime) break;
                    minion.phase = Phase.Hidden;
                    minion.cell.Vanish();
                    return;
            }

            minion.cell.Follow(minion.position, minion.angle, GetFollowTime(minion.phase));
            if (_boss.Target != null)
                minion.cell.LookAt(_boss.Target.position);
        }

        private float GetFollowTime(Phase phase) => phase switch
        {
            Phase.Gather or Phase.Corner => cornerTime,
            Phase.Cover => coverFollowTime,
            _ => FollowTime
        };

        private void Chase(int index, Minion minion)
        {
            if (_boss.Target != null)
            {
                Vector2 goal = (Vector2)_boss.Target.position + Corners[index % Corners.Length] * chaseSpread;
                minion.position = Vector2.MoveTowards(minion.position, goal, chaseSpeed * Time.deltaTime);
            }

            if (Time.time < minion.endTime) return;

            SetPhase(minion, Phase.Fuse, fuseTime);
            minion.cell.SetSwell(explosionRadius / CellRadius);
            minion.cell.Warn(warningColor, fuseTime);
        }

        private Vector2 GetCoverPoint(int index)
        {
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return _body.Position;

            float angle = 360f / _minions.Count * index + Time.time * coverSpin;
            Vector2 offset = Quaternion.Euler(0f, 0f, angle) * Vector2.right;
            // 화면이 가로로 길어서 옆으로 더 벌린다
            offset.x *= 1.4f;
            return (Vector2)_camera.transform.position + offset * (_camera.orthographicSize * coverDistance);
        }

        // 쫓아오는 동안 플레이어가 잡으면 데미지 없이 터진다
        private void HandleDead()
        {
            foreach (Minion minion in _minions)
                if (minion.phase != Phase.Hidden && minion.cell.Health.IsDead)
                    Pop(minion, CellRadius);
        }

        private void Pop(Minion minion, float radius)
        {
            minion.phase = Phase.Hidden;
            _burst.BurstAt(minion.cell.Position, radius);
            BossSfx.Play(BossSound.ViDissolve);
            minion.cell.Vanish();
        }

        private static void PlayHitSound() => BossSfx.Play(BossSound.CommonBossHit);

        private static void Uncover(Minion minion)
        {
            minion.cell.SetCovering(false);
            minion.cell.SetSwell(1f);
        }

        private void OnDisable() => SetChaseSound(false);

        // 여럿이 쫓아와도 소리는 하나만 낸다
        private void SetChaseSound(bool isOn)
        {
            if (_isChaseSoundOn == isOn) return;

            _isChaseSoundOn = isOn;
            if (isOn) BossSfx.Play(BossSound.ViChase);
            else BossSfx.Stop(BossSound.ViChase, 0.3f);
        }

        private static void SetPhase(Minion minion, Phase phase, float duration = 0f)
        {
            minion.phase = phase;
            minion.endTime = Time.time + duration;
            minion.cell.Health.IsInvincible = phase is not (Phase.Wake or Phase.Chase or Phase.Fuse);
        }
    }
}
