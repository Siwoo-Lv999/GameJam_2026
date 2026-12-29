using Members.PSW._01.Code.CombatSystem;
using Members.PSW._01.Code.PlayerSystem;
using Members.PSW._01.Code.PlayerSystem.Modules;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra
{
    internal sealed class HydraArena
    {
        private readonly HydraBodyModule _body;
        private readonly HealthModule _health;
        private readonly GameObject[] _anchors = new GameObject[2];
        private bool _rising;

        public bool Enraged => _health.Health <= _health.MaxHealth * .5f;
        public bool Critical => _health.Health <= _health.MaxHealth * .25f;
        public bool Busy => !_body.IsAllIdle;

        public HydraArena(HydraBodyModule body)
        {
            _body = body;
            _health = body.GetComponent<HealthModule>();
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

        public void Enclose(float playerX, HydraBlockStateSO data)
        {
            Rect room = Room;
            float gap = Mathf.Min(data.gap * (Enraged ? .85f : 1f), room.width * .45f);
            float center = Mathf.Clamp(playerX, room.xMin + gap, room.xMax - gap);
            float warning = data.block.aimTime + data.block.lockTime;
            float floor = _body.FootPosition.y;
            float top = floor + Mathf.Min(10f, room.height);
            for (int i = 0; i < 2; i++)
            {
                Vector2 foot = new(center + (i == 0 ? -gap : gap), floor);
                _body.FindTentacle(foot)?.Plant(foot, new Vector2(foot.x, top),
                    warning, data.block.holdTime, data.block.damage, i == 0 ? data.block.sound : BossSound.None, data.block.hitSound);
            }

            // Overlap the corners slightly so the moving IK tips leave no opening.
            Vector2 left = new(Mathf.Max(room.xMin, center - gap - .2f), top);
            Vector2 right = new(Mathf.Min(room.xMax, center + gap + .2f), top);
            _body.FindTentacle(left)?.Plant(left, right, warning, data.block.holdTime,
                data.block.damage, BossSound.None, data.block.hitSound);
        }

        public void Erupt(Vector2 target, TentacleStab attack)
        {
            Rect room = Room;
            Vector2 foot = new(Mathf.Clamp(target.x, room.xMin + .55f, room.xMax - .55f), _body.FootPosition.y);
            float height = Mathf.Clamp(target.y - foot.y + 2f, 5f, room.height);
            _body.FindTentacle(foot)?.Plant(foot, foot + Vector2.up * height,
                attack.aimTime + attack.lockTime, attack.holdTime, attack.damage, attack.sound, attack.hitSound);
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
            float span = room.width / _body.TentacleCount;
            for (int i = 0; i < _body.TentacleCount; i++)
            {
                float left = room.xMin + span * i;
                Vector2 start = new(left, _body.FootPosition.y + .1f);
                Vector2 end = new(Mathf.Min(room.xMax, left + span + .25f), start.y);
                if (end.x < _body.CrownPosition.x) (start, end) = (end, start);
                _body.FindTentacle(start)?.Plant(start, end, warning, grapple ? .58f : .26f,
                    damage, i == 0 ? BossSound.HyRadial : BossSound.None, BossSound.HyThrustHit, height);
            }
        }

        public void Tick()
        {
            if (_anchors[0].activeSelf && !Busy) Cancel();
        }

        public void Cancel()
        {
            foreach (var anchor in _anchors)
                if (anchor) anchor.SetActive(false);
        }

        public void Dispose()
        {
            foreach (var anchor in _anchors)
                if (anchor) Object.Destroy(anchor);
        }
    }
}
