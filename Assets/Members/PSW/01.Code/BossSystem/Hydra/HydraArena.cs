using Members.PSW._01.Code.CombatSystem;
using Members.PSW._01.Code.PlayerSystem;
using Members.PSW._01.Code.PlayerSystem.Modules;
using Members.PSW._01.Code.PlayerSystem.States;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra
{
    internal sealed class HydraArena
    {
        private readonly HydraBodyModule _body;
        private readonly HealthModule _health;
        private readonly ArmCutModule _armCut;
        private readonly GameObject[] _anchors = new GameObject[2];
        private readonly HydraTentacle[] _walls = new HydraTentacle[3];
        private readonly EdgeCollider2D _barrier;
        private Rect _cage;
        private Transform _captive;
        private bool _mirror;
        private bool _rising;

        private HydraTentacle[] _tideArms;
        private readonly Behaviour[] _pausedControls = new Behaviour[4];
        private PlayerController _caught;
        private HealthModule _victim;
        private RigidbodyConstraints2D _previousConstraints;
        private float _crushAt;
        private bool _holding;
        private HydraTentacle _first, _second;

        public bool Enraged => _health.Health <= _health.MaxHealth * .5f;
        public bool Critical => _health.Health <= _health.MaxHealth * .25f;
        public bool Busy => !_body.IsAllIdle;

        public HydraArena(HydraBodyModule body)
        {
            _body = body;
            _tideArms = new HydraTentacle[body.TentacleCount];
            _health = body.GetComponent<HealthModule>();
            _armCut = body.GetComponent<ArmCutModule>();
            // A single open-bottom edge seals the corners, without blocking other enemies.
            var fence = new GameObject("Hydra enclosure") { layer = LayerMask.NameToLayer("Ignore Raycast") };
            fence.transform.SetParent(body.transform.parent, true);
            _barrier = fence.AddComponent<EdgeCollider2D>();
            _barrier.enabled = false;
            _barrier.edgeRadius = .1f;
            _barrier.excludeLayers = ~LayerMask.GetMask("Player");

            // A child of the boss would be treated as an enemy by GrappleHookModule.
            for (int i = 0; i < _anchors.Length; i++)
            {
                var anchor = new GameObject("Hydra grapple point");
                anchor.transform.SetParent(body.transform.parent, true);
                var trigger = anchor.AddComponent<CircleCollider2D>();
                trigger.isTrigger = true;
                trigger.radius = .78f;
                anchor.AddComponent<GrapplePoint>();
                anchor.SetActive(false);
                _anchors[i] = anchor;
            }
        }

        private Rect Room
        {
            get
            {
                Rect room = _body.MoveArea;
                if (room.width > 0f && room.height > 0f) return room;
                // Boss test scenes may not have a MapGenerator.
                return Rect.MinMaxRect(_body.GetSidePoint(-1, 25).x, _body.FootPosition.y,
                    _body.GetSidePoint(1, 25).x, _body.FootPosition.y + 16f);
            }
        }

        public void Enclose(Transform target, HydraBlockStateSO data)
        {
            Rect room = Room;
            float gap = Mathf.Min(data.gap, room.width * .45f);
            float center = Mathf.Clamp(target.position.x, room.xMin + gap, room.xMax - gap);
            float warning = data.block.aimTime + data.block.lockTime;
            float floor = _body.FootPosition.y;
            float top = Mathf.Min(floor + 10f, room.yMax);
            int cuttable = _armCut.CuttableCount;
            _captive = target;
            _mirror = !_mirror;
            _cage = Rect.MinMaxRect(center - gap, floor, center + gap, top);
            _barrier.enabled = false;
            _barrier.transform.position = new Vector3(center, floor, 0f);
            _barrier.points = new[] { new Vector2(-gap, 0f), new Vector2(-gap, top - floor),
                new Vector2(gap, top - floor), new Vector2(gap, 0f) };
            for (int i = 0; i < 2; i++)
            {
                Vector2 foot = new(center + (i == 0 ? -gap : gap), floor);
                _walls[i] = _body.FindTentacle(foot);
                _walls[i]?.Plant(foot, new Vector2(foot.x, top),
                    warning, data.block.holdTime, data.block.damage, i == 0 ? data.block.sound : BossSound.None, data.block.hitSound,
                    cutHealth: i < cuttable ? _armCut.CutHealth : 0);
            }

            // Overlap the corners slightly so the moving IK tips leave no opening.
            Vector2 left = new(Mathf.Max(room.xMin, center - gap - .2f), top);
            Vector2 right = new(Mathf.Min(room.xMax, center + gap + .2f), top);
            _walls[2] = _body.FindTentacle(left);
            _walls[2]?.Plant(left, right, warning, data.block.holdTime,
                data.block.damage, BossSound.None, data.block.hitSound);
        }

        public bool TryCageStrike(Vector2 target, TentacleStab attack, int index)
        {
            float x = Mathf.Clamp(target.x, _cage.xMin + .5f, _cage.xMax - .5f);
            float y = Mathf.Clamp(target.y, _cage.yMin + .55f, _cage.yMax - .55f);
            float left = _mirror ? _cage.xMax : _cage.xMin;
            float right = _mirror ? _cage.xMin : _cage.xMax;
            float bottom = _cage.yMin;
            float top = _cage.yMax;
            // Alternate faces and corners. Lock the aim when the warning appears.
            Vector2 start = (index % 8) switch
            {
                0 => new Vector2(x, bottom),
                1 => new Vector2(left, top),
                2 => new Vector2(right, y),
                3 => new Vector2(left, bottom),
                4 => new Vector2(x, top),
                5 => new Vector2(right, bottom),
                6 => new Vector2(left, y),
                _ => new Vector2(right, top)
            };
            var arm = _body.FindTentacle(start);
            if (!arm) return false;
            Vector2 aim = _barrier.enabled ? new Vector2(x, y) : target;
            Vector2 direction = (aim - start).normalized;
            float extra = attack.overshoot;
            // Shorten the strike along its ray so clipping at the floor preserves the aim.
            if (direction.y < 0f)
                extra = Mathf.Min(extra, Mathf.Max(0f, aim.y - bottom) / -direction.y);
            Vector2 end = aim + direction * extra;
            arm.Plant(start, end, attack.aimTime + attack.lockTime, attack.holdTime,
                attack.damage, attack.sound, attack.hitSound);
            return true;
        }

        public void Cut(Vector2 target, float warning, int damage, bool cross)
        {
            Rect room = Room;
            _rising = !_rising;
            // Keep the crossing inside the room even when the player hugs the floor or a wall.
            target.x = Mathf.Clamp(target.x, room.xMin + .7f, room.xMax - .7f);
            target.y = Mathf.Clamp(target.y, room.yMin + .8f, room.yMax - .8f);
            if (target.x < room.xMin + 5f) _rising = target.y < room.center.y;
            if (target.x > room.xMax - 5f) _rising = target.y >= room.center.y;
            if (cross)
            {
                // Slide along the first slash, so it still passes through the locked position.
                float dy = Mathf.Clamp(target.y, room.yMin + 3f, room.yMax - 3f) - target.y;
                target += new Vector2((_rising ? dy : -dy) / .58f, dy);
            }
            for (int i = 0; i < (cross ? 2 : 1); i++)
            {
                Vector2 dir = new((_rising == (i == 0)) ? 1f : -1f, .58f);
                float left = dir.x > 0 ? target.x - room.xMin : room.xMax - target.x;
                float right = room.width - left;
                Vector2 start = target - dir * Mathf.Min(left, (target.y - room.yMin) / dir.y);
                Vector2 end = target + dir * Mathf.Min(right, (room.yMax - target.y) / dir.y);
                _body.FindTentacle(start)?.Plant(start, end, warning, .21f, damage,
                    i == 0 ? BossSound.HySweep : BossSound.None, BossSound.HyThrustHit);
            }
        }

        public void Tide(Transform target, float warning, int damage)
        {
            Rect room = Room;
            var player = target.GetComponentInParent<PlayerController>();
            var hook = player ? player.GetModule<GrappleHookModule>() : null;
            bool grapple = hook && !hook.IsLocked && (hook.ChargeRatio > 0f || hook.IsControlling);
            float height = grapple ? Mathf.Min(3.6f, room.height * .35f) : 1.1f;
            if (grapple)
            {
                float x = Mathf.Clamp(target.position.x, room.xMin + 4.2f, room.xMax - 4.2f);
                float anchorY = Mathf.Min(room.yMax - 1f, _body.FootPosition.y + 6.2f);
                for (int i = 0; i < _anchors.Length; i++)
                {
                    _anchors[i].transform.position = new Vector3(x + (i == 0 ? -3.2f : 3.2f), anchorY);
                    _anchors[i].SetActive(true);
                }
            }
            // Each arm sweeps one overlapping section of the floor.
            int count = _body.TentacleCount;
            // 촉수는 두 갈래로 자라면서 늘어난다
            if (_tideArms.Length < count) System.Array.Resize(ref _tideArms, count);
            float span = room.width / count;
            for (int i = 0; i < count; i++)
            {
                float left = room.xMin + span * i;
                Vector2 start = new(left, _body.FootPosition.y + .1f);
                Vector2 end = new(Mathf.Min(room.xMax, left + span + .25f), start.y);
                if (end.x < _body.CrownPosition.x) (start, end) = (end, start);
                var arm = _body.FindTentacle(start);
                if (!arm) continue;
                _tideArms[i] = arm;
                arm.OnHit += CatchPlayer;
                arm.Plant(start, end, warning, grapple ? .36f : .2f,
                    damage, i == 0 ? BossSound.HyRadial : BossSound.None, BossSound.HyThrustHit, height);
            }
        }

        // OnHit fires only after CastDamage actually reduces health.
        private void CatchPlayer(HealthModule victim)
        {
            if (_holding || victim.IsDead || _health.IsDead ||
                !victim.TryGetComponent(out PlayerController player) || !player.isActiveAndEnabled ||
                !player.Rb.simulated || player.CurrentState is PlayerState.Rest or PlayerState.Dead) return;

            float nearest = float.PositiveInfinity, next = float.PositiveInfinity;
            foreach (var arm in _tideArms)
            {
                if (!arm) continue;
                float distance = (arm.TipPosition - player.Rb.position).sqrMagnitude;
                if (distance < nearest)
                {
                    (_second, next) = (_first, nearest);
                    (_first, nearest) = (arm, distance);
                }
                else if (distance < next) (_second, next) = (arm, distance);
            }
            if (!_first) return;

            foreach (var arm in _tideArms)
                if (arm) arm.Cancel();
            ClearTide();
            _caught = player;
            _victim = victim;
            _holding = true;
            _crushAt = Time.time + 1.1f; // Let the first hit's one-second immunity expire.
            var mover = player.GetModule<PlayerMover>();
            var dash = player.GetModule<PlayerDash>();
            var hook = player.GetModule<GrappleHookModule>();
            var attack = player.GetModule<PlayerAttack>();
            dash.Cancel();
            hook.Cancel();
            attack.Cancel();
            mover.ConsumeJumpBuffer();
            if (player.CurrentState is PlayerState.Dash or PlayerState.Grapple)
                player.ChangeState(PlayerState.Air);
            _pausedControls[0] = mover;
            _pausedControls[1] = dash;
            _pausedControls[2] = hook;
            _pausedControls[3] = attack;
            for (int i = 0; i < _pausedControls.Length; i++)
            {
                if (_pausedControls[i].enabled) _pausedControls[i].enabled = false;
                else _pausedControls[i] = null;
            }
            _previousConstraints = player.Rb.constraints;
            player.Rb.linearVelocity = Vector2.zero;
            player.Rb.constraints = RigidbodyConstraints2D.FreezeAll;
            _first.Coil(player.transform, 1f);
            _second?.Coil(player.transform, -1f);
            BossSfx.Play(BossSound.HyBarrier);
        }

        private void ClearTide()
        {
            for (int i = 0; i < _tideArms.Length; i++)
            {
                if (_tideArms[i]) _tideArms[i].OnHit -= CatchPlayer;
                _tideArms[i] = null;
            }
            foreach (var anchor in _anchors)
                if (anchor) anchor.SetActive(false);
        }

        private void ReleasePlayer(bool crush)
        {
            if (!_holding) return;
            _holding = false;
            if (_first) _first.Cancel();
            if (_second) _second.Cancel();
            _first = _second = null;
            var player = _caught;
            var victim = _victim;
            _caught = null;
            _victim = null;
            if (!player || !player.Rb) return;

            player.Rb.constraints = _previousConstraints;
            bool dead = !victim || victim.IsDead || player.CurrentState == PlayerState.Dead;
            if (player.CurrentState == PlayerState.Rest) return;
            for (int i = 0; i < _pausedControls.Length; i++)
            {
                var control = _pausedControls[i];
                if (control && (!dead || control is PlayerMover)) control.enabled = true;
                _pausedControls[i] = null;
            }
            if (!crush || dead) return;

            victim.CastDamage(1);
            BossSfx.PlayHit(BossSound.HyThrustHit);
            if (victim.IsDead) return;
            float side = player.Rb.position.x < _body.FootPosition.x ? -1f : 1f;
            if (player.Rb.position.x < Room.xMin + 2f) side = 1f;
            if (player.Rb.position.x > Room.xMax - 2f) side = -1f;
            ConeArea.Knockback(victim, new Vector2(16f * side, 12f));
            player.GetModule<PlayerMover>().LockAirMove(.18f);
        }

        public void Tick()
        {
            if (_holding)
            {
                if (!_caught || !_caught.isActiveAndEnabled || !_victim || _victim.IsDead ||
                    _health.IsDead || !_first || !_first.isActiveAndEnabled || !_caught.Rb.simulated)
                    ReleasePlayer(false);
                else if (Time.time >= _crushAt) ReleasePlayer(true);
            }
            // Never trap a player outside the enclosure if they dodged the telegraph.
            bool closed = _captive && _walls[0] && _walls[0].IsPlanted &&
                _walls[1] && _walls[1].IsPlanted && _walls[2] && _walls[2].IsPlanted;
            bool solid = closed && (_barrier.enabled || _cage.Contains(_captive.position));
            if (_barrier.enabled != solid) _barrier.enabled = solid;
            if (_anchors[0].activeSelf && !Busy) ClearTide();
        }

        public void Cancel()
        {
            _captive = null;
            if (_barrier) _barrier.enabled = false;
            ClearTide();
            ReleasePlayer(false);
        }

        public void Dispose()
        {
            Cancel();
            if (_barrier) Object.Destroy(_barrier.gameObject);
            foreach (var anchor in _anchors)
                if (anchor) Object.Destroy(anchor);
        }
    }
}
