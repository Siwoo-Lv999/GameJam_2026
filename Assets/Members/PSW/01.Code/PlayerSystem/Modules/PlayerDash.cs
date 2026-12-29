using System;
using _LumenLib.ModuleSystem;
using _LumenLib.ServiceLocatorSystem;
using _LumenLib.SoundSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.PlayerSystem.Modules
{
    /// <summary>좌우로 짧게 돌진한다. 공중에서는 착지하거나 갈고리로 튀어 오를 때까지 한 번만 쓸 수 있다.</summary>
    public class PlayerDash : MonoModule
    {
        [SerializeField] private float dashSpeed = 25f;
        [SerializeField] private float dashTime = 0.16f;
        [Tooltip("대시를 시작한 순간부터 잰다")]
        [SerializeField] private float cooldown = 0.38f;
        [SerializeField] private float dashBufferTime = 0.13f;
        [SerializeField] private PlayerDashTrail trail;
        [SerializeField] private SoundClipSO dashSound;

        public event Action OnDashStarted;
        /// <summary>대시가 끝까지 갔을 때. Cancel로 끊으면 호출되지 않는다</summary>
        public event Action OnDashEnded;

        public bool IsDashing { get; private set; }

        private PlayerController _player;
        private PlayerMover _mover;
        private GroundChecker _ground;
        private PlayerFlip _flip;
        private GrappleHookModule _hook;

        private bool _canDash = true;
        private float _direction;
        private float _timeLeft;
        private float _cooldownEnd;
        private float _bufferEnd;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            _player = owner as PlayerController;
            _mover = owner.GetModule<PlayerMover>();
            _ground = owner.GetModule<GroundChecker>();
            _flip = owner.GetModule<PlayerFlip>();
            _hook = owner.GetModule<GrappleHookModule>();

            _player.Input.OnDash += HandleDash;
        }

        private void OnDestroy()
        {
            if (_player != null)
                _player.Input.OnDash -= HandleDash;
        }

        private void HandleDash() => _bufferEnd = Time.time + dashBufferTime;

        public void ResetDash() => _canDash = true;

        /// <summary>피격처럼 밖에서 대시를 끊어야 할 때 쓴다.</summary>
        public void Cancel()
        {
            IsDashing = false;
            trail.End();
        }

        private void FixedUpdate()
        {
            if (IsDashing)
            {
                UpdateDash();
                return;
            }

            if (_ground.IsGround)
                ResetDash();

            bool isPressed = Time.time < _bufferEnd;
            if (isPressed && _canDash && Time.time >= _cooldownEnd && !_hook.IsPiercing)
                StartDash();
        }

        private void StartDash()
        {
            _bufferEnd = 0f;
            _canDash = false;
            _cooldownEnd = Time.time + cooldown;
            _timeLeft = dashTime;
            _direction = _mover.MoveDirX != 0f ? _mover.MoveDirX : _flip.FacingDir;

            IsDashing = true;
            _flip.Flip(_direction);
            trail.Begin(_direction, dashTime);
            if (ServiceLocator.TryGet(out SoundManager sound)) sound.Play(dashSound);
            OnDashStarted?.Invoke();

            _player.Rb.linearVelocity = new Vector2(_direction * dashSpeed, 0f);
        }

        private void UpdateDash()
        {
            _timeLeft -= Time.fixedDeltaTime;

            if (_timeLeft > 0.001f)
            {
                _player.Rb.linearVelocity = new Vector2(_direction * dashSpeed, 0f);
                return;
            }

            _player.Rb.linearVelocity = new Vector2(_direction * _mover.MoveSpeed, 0f);
            Cancel();
            OnDashEnded?.Invoke();
        }
    }
}
