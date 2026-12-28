using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using UnityEngine;

namespace Members.PSW._01.Code.PlayerSystem.Modules
{
    /// <summary>바닥에 닿아 있는지 확인한다. 무버보다 먼저 실행되어야 한다.</summary>
    [DefaultExecutionOrder(-10)]
    public class GroundChecker : MonoModule
    {
        [SerializeField] private LayerMask whatIsGround;
        [SerializeField] private float checkDistance = 0.06f;

        // 45도 경사(0.707)까지 바닥으로 본다
        private const float MinNormal = 0.65f;

        public bool IsGround { get; private set; }

        /// <summary>바닥의 수직 방향. 공중이면 위쪽</summary>
        public Vector2 Normal { get; private set; } = Vector2.up;

        /// <summary>발에서 바닥까지 남은 거리</summary>
        public float Distance { get; private set; }

        private Rigidbody2D _rb;
        private ContactFilter2D _filter;
        private bool _isWalking;
        private readonly List<RaycastHit2D> _hits = new();

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            _rb = (owner as PlayerController).Rb;
            _filter.SetLayerMask(whatIsGround);
            _filter.useTriggers = false;
        }

        /// <summary>바닥을 걷는 중이면 매 스텝 true로 부른다. 경사가 꺾이는 곳에서 발이 떠도 바닥으로 본다.</summary>
        public void SetWalking(bool isWalking) => _isWalking = isWalking;

        private void FixedUpdate()
        {
            Vector2 velocity = _rb.linearVelocity;
            float distance = checkDistance;

            // 한 스텝에 움직인 만큼은 바닥에서 떨어질 수 있다
            if (_isWalking)
                distance += velocity.magnitude * Time.fixedDeltaTime;

            IsGround = FindGround(distance, out RaycastHit2D ground);

            // 점프 직후 아직 바닥이 가까울 때 다시 착지한 것으로 보지 않는다
            if (IsGround && !_isWalking && Vector2.Dot(velocity, ground.normal) > 0.1f)
                IsGround = false;

            Normal = IsGround ? ground.normal : Vector2.up;
            Distance = IsGround ? ground.distance : 0f;
            _isWalking = false;
        }

        // Rigidbody2D.Cast는 자기 콜라이더를 제외한다
        private bool FindGround(float distance, out RaycastHit2D ground)
        {
            _rb.Cast(Vector2.down, _filter, _hits, distance);

            foreach (RaycastHit2D hit in _hits)
            {
                if (hit.normal.y < MinNormal) continue;

                ground = hit;
                return true;
            }

            ground = default;
            return false;
        }
    }
}
