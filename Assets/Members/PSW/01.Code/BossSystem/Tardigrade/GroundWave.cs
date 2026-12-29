using _LumenLib.PoolingSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tardigrade
{
    /// <summary>바닥을 타고 퍼지는 충격파. 갈수록 낮아지다가 사라진다.</summary>
    public class GroundWave : PoolingObject
    {
        [SerializeField] private float speed = 11f;
        [SerializeField] private float distance = 10f;
        [SerializeField] private Vector2 hitSize = new(0.9f, 1f);
        [SerializeField] private int damage = 1;
        [SerializeField] private Vector2 knockback = new(6f, 9f);

        private Rect _area;
        private LayerMask _whatIsGround;
        private LayerMask _whatIsTarget;
        private float _direction;
        private float _moved;
        private bool _hasHit;

        public override void Init()
        {
            _moved = 0f;
            _hasHit = false;
        }

        public void Play(float direction, Rect area, LayerMask whatIsGround, LayerMask whatIsTarget)
        {
            _direction = direction;
            _area = area;
            _whatIsGround = whatIsGround;
            _whatIsTarget = whatIsTarget;
            ApplyScale(0f);
        }

        private void Update()
        {
            float step = speed * Time.deltaTime;
            _moved += step;

            Vector2 position = transform.position;
            position.x += _direction * step;
            position.y = RoomFloor.GetHeight(_area, position, _whatIsGround);
            transform.position = position;

            bool isOutside = RoomFloor.HasArea(_area) && (position.x < _area.xMin || position.x > _area.xMax);
            if (_moved >= distance || isOutside)
            {
                ReturnToPool();
                return;
            }

            float progress = _moved / distance;
            ApplyScale(Mathf.Clamp01(progress * 10f) * Mathf.Clamp01((1f - progress) * 3f));

            if (_hasHit) return;
            Vector2 center = position + Vector2.up * (hitSize.y * 0.5f);
            _hasHit = BoxHit.TryHit(center, hitSize, _whatIsTarget, damage, new Vector2(knockback.x * _direction, knockback.y));
        }

        private void ApplyScale(float height) => transform.localScale = new Vector3(_direction, height, 1f);
    }
}
