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

        private const float MinNormal = 0.7f;

        public bool IsGround { get; private set; }

        private Rigidbody2D _rb;
        private ContactFilter2D _filter;
        private readonly List<RaycastHit2D> _hits = new();

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            _rb = (owner as PlayerController).Rb;
            _filter.SetLayerMask(whatIsGround);
            _filter.useTriggers = false;
        }

        private void FixedUpdate()
        {
            // 점프 직후 아직 바닥이 가까울 때 다시 착지한 것으로 보지 않는다
            IsGround = _rb.linearVelocityY <= 0.1f && IsTouching(Vector2.down);
        }

        // Rigidbody2D.Cast는 자기 콜라이더를 제외한다
        private bool IsTouching(Vector2 direction)
        {
            _rb.Cast(direction, _filter, _hits, checkDistance);

            foreach (RaycastHit2D hit in _hits)
            {
                if (Vector2.Dot(hit.normal, -direction) >= MinNormal)
                    return true;
            }

            return false;
        }
    }
}
