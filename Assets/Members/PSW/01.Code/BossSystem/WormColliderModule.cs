using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>
    /// 루트의 콜라이더 하나를 머리와 모든 마디의 스프라이트 크기에 맞춘다.
    /// 루트는 움직이지 않으므로, WormMoveModule이 몸을 옮긴 뒤에 매번 모양을 갱신한다.
    /// </summary>
    // Rigidbody2D가 없으면 CustomCollider2D 모양이 루트 위치를 무시하고 어긋난다
    [RequireComponent(typeof(Rigidbody2D), typeof(CustomCollider2D))]
    [DefaultExecutionOrder(10)]
    public class WormColliderModule : MonoModule, IAfterInit
    {
        private readonly PhysicsShapeGroup2D _shapes = new();
        private readonly List<float> _radiuses = new();

        private CustomCollider2D _collider;
        private WormMoveModule _move;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            _collider = GetComponent<CustomCollider2D>();
        }

        // 마디는 WormMoveModule의 Initialize에서 만들어진다
        public void AfterInit()
        {
            _move = Owner.GetModule<WormMoveModule>();

            // 월드 bounds는 회전하면 커지므로 스프라이트 원본 크기로 계산한다
            foreach (Rigidbody2D body in _move.Bodies)
            {
                Sprite sprite = body.GetComponent<SpriteRenderer>().sprite;
                _radiuses.Add(sprite.bounds.extents.x * body.transform.lossyScale.x);
            }

            UpdateShapes();
        }

        private void FixedUpdate() => UpdateShapes();

        private void UpdateShapes()
        {
            _shapes.Clear();

            for (int i = 0; i < _radiuses.Count; i++)
                _shapes.AddCircle(transform.InverseTransformPoint(_move.Positions[i]), _radiuses[i]);

            _collider.SetCustomShapes(_shapes);
        }
    }
}
