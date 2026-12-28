using System.Collections;
using UnityEngine;

namespace Members.KJS._01.Scripts
{
    // 적의 기믹이 플레이어를 띄우고, 끌고, 늦추고, 붙잡는 곳.
    // 플레이어 코드가 속도를 매번 새로 쓰므로 그보다 늦게 실행해서 이번 물리 스텝의 속도만 바꾸고, 스텝이 끝나면 되돌린다.
    // 위치 대신 속도를 바꾸기 때문에 벽을 뚫지 않는다. 필요할 때 Get으로 플레이어에게 붙는다.
    [DefaultExecutionOrder(1000)]
    public class PlayerEffects : MonoBehaviour
    {
        private const float LaunchGravity = 30f;
        private const float MinLaunchTime = 0.25f;
        private const float HoldImmuneTime = 1.5f;
        private const float MaxHoldSpeed = 12f;
        private const float HoldMoveTime = 0.25f;

        private readonly WaitForFixedUpdate _afterStep = new();
        private Rigidbody2D _body;

        private Vector2 _pull;
        private float _moveRate = 1f;
        private float _jumpRate = 1f;

        private Vector2 _launch;
        private float _launchEnd;
        private bool _isLaunchApplied;

        private MonoBehaviour _holder;
        private Vector2 _holdPoint;
        private float _holdStart;
        private float _holdEnd;
        private float _holdImmuneEnd;

        // 이번 스텝 동안만 바꾸고 바로 되돌리는 값
        private RigidbodyConstraints2D _constraints;
        private CollisionDetectionMode2D _collisionMode;
        private bool _isBodyChanged;
        private bool _isChanged;
        private Vector2 _wanted;
        private Vector2 _written;
        private float _lastSpeedY;

        private bool IsHeld => _holder != null && _holder.isActiveAndEnabled && Time.time < _holdEnd;
        private bool IsLaunched => Time.time < _launchEnd;
        private Vector2 GravityStep => Physics2D.gravity * (_body.gravityScale * Time.fixedDeltaTime);

        public static PlayerEffects Get(Component player) =>
            player.TryGetComponent(out PlayerEffects effects) ? effects : player.gameObject.AddComponent<PlayerEffects>();

        // Pull과 Slow는 효과가 이어지는 동안 FixedUpdate마다 부른다. 부르지 않으면 바로 풀린다.
        public void Pull(Vector2 velocity) => _pull += velocity;

        public void Slow(float moveRate, float jumpRate)
        {
            _moveRate = Mathf.Min(_moveRate, moveRate);
            _jumpRate = Mathf.Min(_jumpRate, jumpRate);
        }

        // 붙잡혀 있는 동안에는 띄우지 않는다.
        public void Launch(Vector2 velocity)
        {
            if (IsHeld) return;
            _launch = velocity;
            _launchEnd = Time.time + Mathf.Max(MinLaunchTime, velocity.y / LaunchGravity);
        }

        // 이미 붙잡혔거나 막 풀려났으면 실패한다. 붙잡은 적이 사라지면 저절로 풀린다.
        public bool Hold(MonoBehaviour holder, Vector2 point, float time)
        {
            if (IsHeld || Time.time < _holdImmuneEnd) return false;

            _holder = holder;
            _holdPoint = point;
            _holdStart = Time.time;
            _holdEnd = Time.time + time;
            _holdImmuneEnd = _holdEnd + HoldImmuneTime;
            _launchEnd = 0f;
            return true;
        }

        public bool IsHeldBy(MonoBehaviour holder) => IsHeld && _holder == holder;

        public void Release(MonoBehaviour holder)
        {
            if (!IsHeldBy(holder)) return;
            _holder = null;
            _holdImmuneEnd = Time.time + HoldImmuneTime;
        }

        private void Awake() => _body = GetComponent<Rigidbody2D>();

        private void OnEnable()
        {
            _lastSpeedY = _body.linearVelocityY;
            StartCoroutine(RestoreAfterStep());
        }

        private void OnDisable()
        {
            RestoreBody();
            _isChanged = false;
            _holder = null;
            _launchEnd = 0f;
        }

        private void FixedUpdate()
        {
            bool isPulled = _pull != Vector2.zero || _moveRate < 1f || _jumpRate < 1f;
            if (IsHeld || IsLaunched || isPulled) ChangeBody();

            if (IsHeld) ApplyHold();
            else if (IsLaunched) ApplyLaunch();
            else if (isPulled) ApplyPullAndSlow();

            _pull = Vector2.zero;
            _moveRate = 1f;
            _jumpRate = 1f;
        }

        private void ApplyHold()
        {
            Vector2 delta = _holdPoint - _body.position;
            if (delta.magnitude > 0.05f && Time.time < _holdStart + HoldMoveTime)
            {
                _body.linearVelocity = Vector2.ClampMagnitude(delta / Time.fixedDeltaTime, MaxHoldSpeed) - GravityStep;
                return;
            }

            // 갈고리 줄이 당겨도 움직이지 않도록 이번 스텝만 고정한다.
            _body.linearVelocity = Vector2.zero;
            _body.constraints = RigidbodyConstraints2D.FreezeAll;
        }

        private void ApplyLaunch()
        {
            _launch.y -= LaunchGravity * Time.fixedDeltaTime;
            _body.linearVelocity = _launch - GravityStep;
            _isLaunchApplied = true;
        }

        private void ApplyPullAndSlow()
        {
            _wanted = _body.linearVelocity;
            // 위로 갑자기 빨라졌으면 이번 스텝에 점프한 것이다. 줄어든 점프는 되돌리지 않는다.
            float jump = _wanted.y - _lastSpeedY;
            if (jump > 1f) _wanted.y = _lastSpeedY + jump * _jumpRate;

            _written = new Vector2(_wanted.x * _moveRate, _wanted.y) + _pull;
            _body.linearVelocity = _written;
            _isChanged = true;
        }

        private IEnumerator RestoreAfterStep()
        {
            while (true)
            {
                yield return _afterStep;

                RestoreBody();
                // 이번 스텝에 부딪혔으면 부딪힌 뒤의 속도로 이어 간다.
                if (_isLaunchApplied) _launch = _body.linearVelocity;
                _isLaunchApplied = false;
                if (_isChanged) RestoreVelocity();
                _lastSpeedY = _body.linearVelocityY;
            }
        }

        // 빠르게 밀려도 얇은 벽을 지나치지 않게 한다.
        private void ChangeBody()
        {
            _isBodyChanged = true;
            _constraints = _body.constraints;
            _collisionMode = _body.collisionDetectionMode;
            _body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        private void RestoreBody()
        {
            if (!_isBodyChanged) return;
            _isBodyChanged = false;
            _body.constraints = _constraints;
            _body.collisionDetectionMode = _collisionMode;
        }

        // 부딪혀서 크게 바뀐 축은 물리 결과를 그대로 둔다.
        private void RestoreVelocity()
        {
            _isChanged = false;
            Vector2 velocity = _body.linearVelocity;
            Vector2 change = velocity - _written;
            if (Mathf.Abs(change.x) < 1f) velocity.x = _wanted.x + change.x;
            if (Mathf.Abs(change.y) < 1f) velocity.y = _wanted.y + change.y;
            _body.linearVelocity = velocity;
        }
    }
}
