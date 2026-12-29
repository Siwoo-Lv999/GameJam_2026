using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    // 준비할 때 본 위치로 높이 뛰고, 착지하는 순간 주변에 한 번 피해를 준다.
    public class EnemyJumpAttackModule : EnemyBodyAttackModule
    {
        private const float MaxJumpTime = 3f;
        private const float MarkHeight = 0.78f;

        [SerializeField] private SpriteRenderer mark;

        private readonly List<RaycastHit2D> _hits = new();
        private JumpAttackDataSo _data;
        private Collider2D _body;
        private Vector2 _landing;
        private float _footHeight;
        private float _endTime;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _data = GetData<JumpAttackDataSo>();
            _body = owner.GetComponent<Collider2D>();
            mark.enabled = false;
        }

        public override void Begin(Vector2 target)
        {
            base.Begin(target);
            _footHeight = _body.bounds.min.y - _enemy.transform.position.y;
            _landing = GetLandingPoint(target);
            DrawMark();
        }

        public override void Execute()
        {
            Vector2 start = _enemy.transform.position;
            float gravity = _movement.Gravity;
            float rise = _landing.y - start.y;
            // 낮은 천장에 부딪히면 못 미쳐 떨어지므로 뛸 수 있는 높이까지만 뛴다.
            float height = Mathf.Min(_data.jumpHeight, GetClearance(start), rise + GetClearance(_landing));
            height = Mathf.Max(height, rise + 0.2f, 0.2f);

            float jumpSpeed = Mathf.Sqrt(2f * gravity * height);
            float airTime = jumpSpeed / gravity + Mathf.Sqrt(2f * (height - rise) / gravity);
            _movement.SetVelocity(Vector2.right * ((_landing.x - start.x) / airTime));
            _movement.Jump(jumpSpeed);
            _endTime = Time.time + MaxJumpTime;
        }

        public override void Tick()
        {
            DrawMark();

            // 플레이어 머리 위로 떨어져도 착지로 친다.
            bool isOnPlayer = _movement.IsFalling && _detection.TryGetTouchingTarget(out _);
            if (_movement.HasLanded || isOnPlayer)
            {
                EnemySfx.Play(EnemySfx.Cue.Landing, _enemy.transform.position);
                TryHit();
                Finish();
                mark.enabled = false;
            }
            else if (Time.time >= _endTime)
            {
                Finish();
                mark.enabled = false;
            }
            else if (_movement.IsBlocked(_landing.x < _enemy.transform.position.x ? Vector2.left : Vector2.right))
            {
                _movement.Stop();
            }
        }

        public override void End()
        {
            base.End();
            mark.enabled = false;
        }

        protected override bool FindHitTarget(out HealthModule target) =>
            _detection.TryGetTargetInCircle(_enemy.transform.position, _data.hitRadius, out target);

        // 목표 아래의 땅에 섰을 때의 몸 중심 위치
        private Vector2 GetLandingPoint(Vector2 target)
        {
            Vector2 start = _enemy.transform.position;
            target.x = Mathf.Clamp(target.x, start.x - _data.maxDistance, start.x + _data.maxDistance);

            bool hasGround = Physics2D.Raycast(target, Vector2.down, _movement.SolidFilter, _hits, 30f) > 0;
            float height = hasGround ? _hits[0].point.y - _footHeight : start.y;
            return new Vector2(target.x, height);
        }

        private float GetClearance(Vector2 from)
        {
            Vector2 size = _body.bounds.size * 0.9f;
            from += (Vector2)(_body.bounds.center - _enemy.transform.position);
            int count = Physics2D.BoxCast(from, size, 0f, Vector2.up, _movement.SolidFilter, _hits, _data.jumpHeight);
            return count > 0 ? _hits[0].distance - 0.1f : _data.jumpHeight;
        }

        private void DrawMark()
        {
            mark.enabled = true;
            mark.transform.position = _landing + Vector2.up * (_footHeight + MarkHeight * .27f);
            mark.transform.localScale = new Vector3(_data.hitRadius * 2f, MarkHeight, 1f) / mark.transform.parent.lossyScale.x;
        }
    }
}
