using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.BossSystem.Amoeba;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tupan
{
    /// <summary>
    /// 앞 페이즈에서 넘겨받은 아메바들을 맡는다. 모서리에서 잠들어 있다가, 꼬리에 찔리면 깨어나 플레이어를 쫓고, 시간이 지나면 녹는다.
    /// </summary>
    public class InfectModule : MonoModule
    {
        private enum Phase { Joined, Dormant, Wake, Chase, Melt }

        private class Host
        {
            public AmoebaCell cell;
            public Phase phase;
            public Vector2 position;
            public float angle;
            public float endTime;
        }

        [Header("Dormant")]
        [Tooltip("아메바와 벽 사이에 두는 거리")]
        [SerializeField] private float cellMargin = 1.8f;
        [Tooltip("모서리로 가는 데 걸리는 시간. 짧을수록 빠르다")]
        [SerializeField] private float cornerTime = 0.4f;
        [SerializeField] private Color dormantTint = new(0.5f, 0.55f, 0.6f);

        [Header("Active")]
        [Tooltip("찔린 뒤 쫓아오기 전까지 깜빡이는 시간")]
        [SerializeField] private float wakeTime = 0.8f;
        [Tooltip("플레이어 달리기는 8.5")]
        [SerializeField] private float chaseSpeed = 4.5f;
        [SerializeField] private float chaseTime = 8f;
        [Tooltip("녹기 전에 깜빡이는 시간")]
        [SerializeField] private float meltWarningTime = 1.5f;
        [SerializeField] private float meltTime = 1f;
        [SerializeField] private int damage = 1;
        [SerializeField] private Color activeTint = new(1f, 0.52f, 0.48f);
        [SerializeField] private Color warningColor = new(1f, 0.3f, 0.25f);

        // 왼쪽 위, 오른쪽 위, 오른쪽 아래, 왼쪽 아래
        private static readonly Vector2[] Corners = { new(-1f, 1f), new(1f, 1f), new(1f, -1f), new(-1f, -1f) };
        private static readonly Vector2 DefaultRoomSize = new(24f, 12f);

        private readonly List<Host> _hosts = new();

        private Boss _boss;
        private TupanBodyModule _body;
        private AmoebaCell _core;
        private bool _isChaseSoundOn;

        public bool HasDormant => _hosts.Exists(host => host.phase == Phase.Dormant);

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _boss = owner as Boss;
            _body = owner.GetModule<TupanBodyModule>();
        }

        private void OnDestroy()
        {
            if (_core != null) Destroy(_core.gameObject);
            foreach (Host host in _hosts)
                if (host.cell != null) Destroy(host.cell.gameObject);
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
                _hosts.Add(new Host
                {
                    cell = petal,
                    position = petal.Position,
                    angle = petal.transform.eulerAngles.z
                });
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

        /// <summary>남은 아메바들을 방의 모서리로 보내 잠재운다.</summary>
        public void MoveToCorners()
        {
            Rect area = _body.MoveArea;
            if (area.width <= 0f || area.height <= 0f)
                area = new Rect(_body.Position - DefaultRoomSize * 0.5f, DefaultRoomSize);
            Vector2 half = area.size * 0.5f - Vector2.one * cellMargin;

            for (int i = 0; i < _hosts.Count; i++)
            {
                _hosts[i].position = area.center + Corners[i % Corners.Length] * half;
                _hosts[i].phase = Phase.Dormant;
                _hosts[i].cell.SetTint(dormantTint);
            }
        }

        /// <summary>잠든 아메바 중 가장 가까운 것. 없으면 null</summary>
        public AmoebaCell FindDormant(Vector2 point)
        {
            AmoebaCell nearest = null;
            float minDistance = float.MaxValue;

            foreach (Host host in _hosts)
            {
                float distance = Vector2.Distance(host.position, point);
                if (host.phase != Phase.Dormant || distance >= minDistance) continue;

                nearest = host.cell;
                minDistance = distance;
            }

            return nearest;
        }

        public void Activate(AmoebaCell cell)
        {
            Host host = _hosts.Find(h => h.cell == cell);
            if (host == null || host.phase != Phase.Dormant) return;

            SetPhase(host, Phase.Wake, wakeTime);
            BossSfx.Play(BossSound.ViInfect);
            cell.SetTint(activeTint);
            cell.Squash(0.25f);
            cell.Warn(warningColor, wakeTime);
        }

        public void MeltAll()
        {
            foreach (Host host in _hosts)
                if (host.phase != Phase.Melt)
                    SetPhase(host, Phase.Melt, meltTime);
        }

        #endregion

        private void Update()
        {
            for (int i = _hosts.Count - 1; i >= 0; i--)
            {
                Host host = _hosts[i];
                UpdateHost(host);

                if (host.phase != Phase.Melt || Time.time < host.endTime) continue;

                Destroy(host.cell.gameObject);
                _hosts.RemoveAt(i);
            }

            SetChaseSound(_hosts.Exists(host => host.phase == Phase.Chase));
        }

        private void UpdateHost(Host host)
        {
            host.cell.Follow(host.position, host.angle, host.phase == Phase.Dormant ? cornerTime : 0.1f);
            if (_boss.Target != null)
                host.cell.LookAt(_boss.Target.position);

            switch (host.phase)
            {
                case Phase.Wake:
                    if (Time.time < host.endTime) return;
                    SetPhase(host, Phase.Chase, chaseTime);
                    break;
                case Phase.Chase:
                    Chase(host);
                    break;
                case Phase.Melt:
                    host.cell.SetMelt(1f - (host.endTime - Time.time) / Mathf.Max(meltTime, 0.01f));
                    break;
            }
        }

        private void Chase(Host host)
        {
            if (_boss.Target != null)
                host.position = Vector2.MoveTowards(host.position, _boss.Target.position, chaseSpeed * Time.deltaTime);

            host.cell.HitBody(damage);

            float remain = host.endTime - Time.time;
            if (remain <= meltWarningTime)
                host.cell.Warn(dormantTint, 0.1f);
            if (remain <= 0f)
            {
                SetPhase(host, Phase.Melt, meltTime);
                BossSfx.Play(BossSound.ViDissolve);
            }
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

        private static void SetPhase(Host host, Phase phase, float duration)
        {
            host.phase = phase;
            host.endTime = Time.time + duration;
        }
    }
}
