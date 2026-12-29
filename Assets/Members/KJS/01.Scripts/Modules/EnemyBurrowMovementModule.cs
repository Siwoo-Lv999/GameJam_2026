using _LumenLib.ModuleSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    // 추적할 때 땅속으로 다닌다. 땅속에서는 물리를 꺼서 맞지도 부딪히지도 않고, 서 있던 땅 위로만 움직인다.
    public class EnemyBurrowMovementModule : EnemyGroundMovementModule
    {
        private const float ProbeDistance = 0.3f;

        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private SpriteRenderer mound;
        [Tooltip("땅속에서 이만큼 길이 막혀 있으면 밖으로 나온다.")]
        [SerializeField] private float giveUpTime = 1.5f;

        private Vector3 _moundScale, _moundPosition;
        private Vector2 _halfSize;
        private float _footHeight;
        private float _blockedTime;

        public bool IsBurrowed { get; private set; }
        public Vector2 Foot => (Vector2)_rigidbody.transform.position + Vector2.up * _footHeight;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            Bounds bounds = owner.GetComponent<Collider2D>().bounds;
            _halfSize = bounds.extents;
            _footHeight = bounds.min.y - owner.transform.position.y;
            _moundScale = mound.transform.localScale;
            _moundPosition = mound.transform.localPosition;
            mound.enabled = false;
        }

        public override void Patrol()
        {
            Surface();
            base.Patrol();
        }

        public override void MoveTo(Vector2 target)
        {
            base.MoveTo(target);

            if (IsBurrowed)
            {
                if (_blockedTime >= giveUpTime) Surface();
            }
            else if (_velocity.x == 0f || CanMove(Mathf.Sign(_velocity.x)))
            {
                Burrow();
            }

            if (!IsBurrowed) Stop();
        }

        public void Burrow()
        {
            if (IsBurrowed || !HasLanded) return;
            Stop();
            SetBurrowed(true);
        }

        public void Surface()
        {
            if (IsBurrowed) SetBurrowed(false);
        }

        protected override void ApplyVelocity()
        {
            if (!IsBurrowed)
            {
                base.ApplyVelocity();
                return;
            }

            if (_velocity.x == 0f)
            {
                _blockedTime = 0f;
                return;
            }

            float direction = Mathf.Sign(_velocity.x);
            if (!CanMove(direction))
            {
                _blockedTime += Time.fixedDeltaTime;
                return;
            }

            _blockedTime = 0f;
            _rigidbody.transform.position += Vector3.right * (_velocity.x * Time.fixedDeltaTime);
        }

        private bool CanMove(float direction)
        {
            Vector2 edge = Foot + Vector2.right * (direction * _halfSize.x);
            return GroundPath.GetReach(edge, direction, ProbeDistance, _halfSize.y * 2f, SolidFilter) >= ProbeDistance;
        }

        internal void ShakeMound(float charge)
        {
            float shake = Mathf.Sin(Time.time*68)*charge;
            mound.transform.localScale = Vector3.Scale(_moundScale,
                new Vector3(1+.24f*charge,1+.64f*charge+.16f*shake,1));
            mound.transform.localPosition = _moundPosition + new Vector3(.075f*shake,.12f*charge,0);
        }

        private void SetBurrowed(bool isBurrowed)
        {
            ShakeMound(0);
            IsBurrowed = isBurrowed;
            _blockedTime = 0f;
            _rigidbody.simulated = !isBurrowed;
            visual.enabled = !isBurrowed;
            mound.enabled = isBurrowed;
        }

        private void OnDisable() => Surface();
    }
}
