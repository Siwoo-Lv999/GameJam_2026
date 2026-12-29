using System.Collections.Generic;
using _LumenLib.AnimatorSystem;
using _LumenLib.ModuleSystem;
using _LumenLib.ServiceLocatorSystem;
using _LumenLib.SoundSystem.Runtime;
using Members.KJS._01.Scripts.Modules;
using Members.PSW._01.Code.BossSystem;
using Members.PSW._01.Code.CombatSystem;
using Members.PSW._01.Code.PlayerSystem.States;
using UnityEngine;

namespace Members.PSW._01.Code.PlayerSystem.Modules
{
    /// <summary>
    /// 마우스 쪽으로 상하좌우 베기. 이동, 점프, 갈고리와 동시에 쓸 수 있어서 상태로 나누지 않는다.
    /// 맞힐 대상(레이어)은 같은 오브젝트의 AttackModule에서 정한다.
    /// </summary>
    [RequireComponent(typeof(AttackModule))]
    public class PlayerAttack : MonoModule
    {
        [Header("Slash")]
        [SerializeField] private int damage = 5;
        [Tooltip("몸에서 판정 중심까지의 거리이자 판정 반지름")]
        [SerializeField] private float reach = 1.35f;
        [SerializeField] private float cooldown = 0.27f;
        [Tooltip("베기 시작부터 판정이 남아 있는 시간")]
        [SerializeField] private float hitTime = 0.08f;
        [SerializeField] private float slashTime = 0.17f;
        [SerializeField] private float attackBufferTime = 0.13f;

        [Header("Critical")]
        [Tooltip("크리티컬이 나올 확률. 상점의 크리티컬 물약이 늘린다")]
        [SerializeField, Range(0f, 1f)] private float criticalChance;
        [SerializeField, Min(1)] private int criticalMultiplier = 2;

        [Header("On Hit")]
        [Tooltip("옆으로 벴을 때 뒤로 밀리는 속도")]
        [SerializeField] private float recoilSpeed = 5f;
        [Tooltip("아래로 벴을 때 튀어 오르는 속도 (점프 속도 배율)")]
        [SerializeField] private float pogoJumpMultiplier = 0.8f;
        [Tooltip("착지하지 않고 이어서 튀어 오를 때마다 순서대로 곱하는 배율. 다 쓴 뒤에 또 아래로 베면 옆으로 밀려난다. 착지하면 처음부터 다시 센다")]
        [SerializeField] private float[] pogoFalloff = { 1f, 0.6f, 0.3f };
        [Tooltip("다 튀어 오른 뒤 적에게서 밀려나는 속도 (옆, 위)")]
        [SerializeField] private Vector2 pogoKnockback = new(9f, 5f);
        [Tooltip("밀려나는 동안 좌우로 움직일 수 없는 시간")]
        [SerializeField] private float pogoKnockbackTime = 0.35f;
        [Tooltip("갈고리로 맞힌 적을 벴을 때 떠오르는 속도")]
        [SerializeField] private float hoverHitUpSpeed = 6f;
        [Tooltip("체액이 튀는 레이어. AttackModule이 때리는 레이어와 같게 둔다")]
        [SerializeField] private LayerMask whatIsEnemy;

        [Header("Visual")]
        [SerializeField] private SpriteRenderer slashEffect;
        [Tooltip("오른쪽(+X)을 위에서 아래로 베는 그림을 순서대로 넣는다")]
        [SerializeField] private Sprite[] slashFrames;
        [Tooltip("베기 그림이 다 사라질 때까지의 시간. 판정과는 상관없다")]
        [SerializeField] private float effectTime = 0.22f;
        [Tooltip("베기 시작할 때 켜는 애니메이터 트리거")]
        [SerializeField] private AnimationHashSO attackHash;

        [Header("Sound")]
        [Tooltip("벨 때마다 난다. 맞히지 못해도 난다")]
        [SerializeField] private SoundClipSO slashSound;
        [Tooltip("갈고리로 적 뒤에 멈춰 있는 동안 베면 slashSound와 같이 난다")]
        [SerializeField] private SoundClipSO ambushSound;

        // 세로로 조금 더 기울어야 위아래 베기가 나간다
        private const float VerticalAimRatio = 1.15f;
        private const float DownHitThreshold = -0.6f;
        // 처음엔 빠르게, 흩어질 때는 느리게 넘어간다
        private const float FrameEase = 0.7f;
        // 이때 베기 그림이 가장 크다
        private const float PeakProgress = 0.25f;

        public bool IsSlashing { get; private set; }

        private PlayerController _player;
        private PlayerMover _mover;
        private PlayerDash _dash;
        private GrappleHookModule _hook;
        private GroundChecker _ground;
        private PlayerFlip _flip;
        private PlayerAnimator _animator;
        private AttackModule _attack;
        private PlayerFeedback _feedback;
        private Camera _camera;

        private Vector2 _direction;
        private float _slashTimer;
        private float _cooldownEnd;
        private float _bufferEnd;
        private bool _hasHit;
        private int _pogoCount;
        private float _hitCenterX;
        private bool _isReversed = true;
        private float _effectAge;
        private readonly List<Vector2> _hitPoints = new();
        private float _dashUntil = -1f, _hookUntil = -1f;
        private float _power;
        private bool _killedEnemy;
        private bool _isCritical;
        private int _slashDamage;
        private float _slashReach;
        private Vector3 _slashScale;
        private System.Action<HealthModule, Vector2> _onHit;

        private void DashEnded() => _dashUntil = Time.time + 0.12f;
        private void HookEnded() => _hookUntil = Time.time + 0.15f;

        private void Impact(HealthModule target, Vector2 point)
        {
            if (target.TryGetComponent(out EnemyFeedbackModule enemy))
            {
                enemy.Impact(point, _direction, _power);
                _killedEnemy |= target.IsDead;
            }
            else
            {
                CombatParticles.Instance.Splash(point, _direction, Color.cyan, 8);
                // 보스는 맞는 소리를 스스로 낸다
                if (target.GetComponentInParent<Boss>() == null) BossSfx.Play(BossSound.PlHit);
            }

            if (_power > 1f) CombatParticles.Instance.Ripple(point, 1.25f * _power);
        }

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            _player = owner as PlayerController;
            _mover = owner.GetModule<PlayerMover>();
            _dash = owner.GetModule<PlayerDash>();
            _hook = owner.GetModule<GrappleHookModule>();
            _ground = owner.GetModule<GroundChecker>();
            _flip = owner.GetModule<PlayerFlip>();
            _animator = owner.GetModule<PlayerAnimator>();
            _feedback = owner.GetModule<PlayerFeedback>();

            _attack = GetComponent<AttackModule>();
            _attack.ChangeHitRange(reach);
            _onHit = Impact;
            _slashScale = slashEffect.transform.localScale;
            _dash.OnDashEnded += DashEnded;
            _hook.OnControlEnded += HookEnded;

            slashEffect.enabled = false;
            _player.Input.OnAttack += HandleAttack;
        }

        private void OnDestroy()
        {
            if (_player != null)
                _player.Input.OnAttack -= HandleAttack;
            if (_dash != null) _dash.OnDashEnded -= DashEnded;
            if (_hook != null) _hook.OnControlEnded -= HookEnded;
        }

        private void HandleAttack() => _bufferEnd = Time.time + attackBufferTime;

        public void AddDamage(int amount) => damage += amount;

        public void AddCriticalChance(float amount) => criticalChance += amount;

        /// <summary>피격처럼 밖에서 베기를 끊어야 할 때 쓴다.</summary>
        public void Cancel()
        {
            EndSlash();
            slashEffect.enabled = false;
        }

        private void EndSlash()
        {
            IsSlashing = false;
            _flip.Unlock();
        }

        private void FixedUpdate()
        {
            if (_ground.IsGround) _pogoCount = 0;

            bool isPressed = Time.time < _bufferEnd;
            if (isPressed && Time.time >= _cooldownEnd && !_hook.IsPiercing)
                StartSlash();

            if (!IsSlashing) return;

            if (!_hasHit && _slashTimer < hitTime)
                TryHit();

            _slashTimer += Time.fixedDeltaTime;
            if (_slashTimer >= slashTime)
                EndSlash();
        }

        private void StartSlash()
        {
            _bufferEnd = 0f;
            _cooldownEnd = Time.time + cooldown;

            bool dash = _dash.IsDashing || Time.time <= _dashUntil;
            bool hook = _hook.IsHovering || _hook.IsControlling || Time.time <= _hookUntil;
            float speed = _player.Rb.linearVelocity.magnitude;
            // A dash has its own bonus. Swing and dive momentum scale up to double damage.
            float momentum = dash ? 1f : 1f + Mathf.InverseLerp(17f, 24f, speed);
            _power = Mathf.Max(momentum, hook ? 1.5f : dash ? 1.3f : 1f);
            _slashDamage = Mathf.FloorToInt(damage * _power + 0.5f);
            // 한 번 벨 때 한 번만 정해서 같이 맞은 적에게 똑같이 들어간다
            _isCritical = Random.value < criticalChance;
            if (_isCritical) _slashDamage *= criticalMultiplier;
            _dashUntil = _hookUntil = -1f;
            slashEffect.transform.localScale = _slashScale * (dash ? 1.25f : 1f);
            _slashReach = reach * (dash ? 1.25f : 1f);
            _attack.ChangeHitRange(_slashReach);

            if (_dash.IsDashing)
                _player.ChangeState(PlayerState.Air);

            _direction = GetDirection();
            _slashTimer = 0f;
            _hasHit = false;
            IsSlashing = true;

            _flip.LockFacing(_direction.x);
            _animator.SetTrigger(attackHash);
            StartEffect();
            PlaySound();
        }

        private void PlaySound()
        {
            if (!ServiceLocator.TryGet(out SoundManager sound)) return;

            sound.Play(slashSound);
            if (_hook.IsHovering) sound.Play(ambushSound);
        }

        private Vector2 GetDirection()
        {
            Vector2 position = _player.Rb.position;

            // 갈고리로 맞힌 적은 조준하지 않아도 그쪽으로 벤다
            if (_hook.IsHovering && _hook.Enemy != null)
            {
                Vector2 toEnemy = (Vector2)_hook.Enemy.ClosestPoint(position) - position;
                if (toEnemy.sqrMagnitude > 0.0001f)
                    return toEnemy.normalized;
            }

            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return Vector2.right * _flip.FacingDir;

            Vector2 toMouse = (Vector2)_camera.ScreenToWorldPoint(_player.Input.PointerPosition) - position;

            bool isVertical = Mathf.Abs(toMouse.y) > Mathf.Abs(toMouse.x) * VerticalAimRatio;
            bool isDownOnGround = toMouse.y < 0f && _ground.IsGround;
            if (isVertical && !isDownOnGround)
                return toMouse.y > 0f ? Vector2.up : Vector2.down;

            return Vector2.right * (Mathf.Abs(toMouse.x) > 0.01f ? Mathf.Sign(toMouse.x) : _flip.FacingDir);
        }

        private void TryHit()
        {
            Vector2 center = _player.Rb.position + _direction * reach;

            // 맞고 죽으면 콜라이더가 꺼지므로 때리기 전에 찾아 둔다
            FindHitPoints(center);
            _killedEnemy = false;
            _hasHit = _attack.TryAttack(center, _slashDamage, _onHit);
            if (!_hasHit) return;

            bool wasHovering = _hook.IsHovering;
            PlayFeedback(wasHovering);

            // 갈고리 기습은 빼고, 여럿을 맞혀도 한 번 벨 때 한 칸만 찬다
            if (!wasHovering) _hook.AddCharge();

            if (wasHovering)
                _player.ChangeState(PlayerState.Air);

            Vector2 velocity = _player.Rb.linearVelocity;

            if (_direction.y < DownHitThreshold && _pogoCount < pogoFalloff.Length)
            {
                velocity.y = _mover.JumpPower * pogoJumpMultiplier * pogoFalloff[_pogoCount++];
                _mover.ResetAirJump();
                _dash.ResetDash();
            }
            else if (wasHovering)
            {
                velocity.y = hoverHitUpSpeed;
            }
            else if (!_hook.IsControlling && _direction.y < DownHitThreshold)
            {
                // 적 머리 위에 서서 계속 베지 못하게 가까운 옆으로 떨어뜨린다
                float side = _player.Rb.position.x - _hitCenterX;
                if (Mathf.Abs(side) < 0.05f) side = -_flip.FacingDir;
                velocity = new Vector2(Mathf.Sign(side) * pogoKnockback.x, pogoKnockback.y);
                _mover.LockAirMove(pogoKnockbackTime);
            }
            else if (!_hook.IsControlling && Mathf.Abs(_direction.x) > 0.5f)
            {
                velocity.x = -_direction.x * recoilSpeed;
            }

            _player.Rb.linearVelocity = velocity;
        }

        private void FindHitPoints(Vector2 center)
        {
            _hitPoints.Clear();
            using var _ = OverlapQuery.Circle(center, _slashReach, whatIsEnemy, out List<Collider2D> hits);
            foreach (Collider2D hit in hits)
            {
                if (!hit.TryGetComponent(out HealthModule health) || health.IsDead) continue;

                _hitPoints.Add(hit.ClosestPoint(_player.Rb.position));
                _hitCenterX = hit.bounds.center.x;
            }
        }

        private void PlayFeedback(bool isAmbush)
        {
            foreach (Vector2 point in _hitPoints)
            {
                _feedback.PlaySplash(point, _direction, isAmbush);
                if (_isCritical) _feedback.PlayCritical(point);
            }

            if (isAmbush)
            {
                // 게임이 멈춘 동안 가장 큰 그림이 보이게 한다
                _effectAge = Mathf.Max(_effectAge, effectTime * PeakProgress);
                UpdateEffect();
            }

            if (_killedEnemy) _feedback.PlayKill(_direction, _power, isAmbush);
            else if (isAmbush) _feedback.PlayAmbush(_direction);
            else _feedback.PlayHit(_direction, _power);
        }

        private void StartEffect()
        {
            // 벨 때마다 위아래를 번갈아 바꾼다. 왼쪽은 그림이 반 바퀴 돌아 있어서 반대로 뒤집는다
            _isReversed = !_isReversed;
            slashEffect.flipY = _isReversed != _direction.x < 0f;

            float angle = Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg;
            slashEffect.transform.rotation = Quaternion.Euler(0f, 0f, angle);

            _effectAge = 0f;
            slashEffect.enabled = true;
            UpdateEffect();
        }

        private void LateUpdate()
        {
            if (!slashEffect.enabled) return;

            _effectAge += Time.deltaTime;
            UpdateEffect();
        }

        private void UpdateEffect()
        {
            float progress = _effectAge / effectTime;
            int frame = (int)(Mathf.Pow(progress, FrameEase) * slashFrames.Length);

            if (frame < slashFrames.Length) slashEffect.sprite = slashFrames[frame];
            else slashEffect.enabled = false;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position + transform.right * reach, reach);
        }
    }
}
