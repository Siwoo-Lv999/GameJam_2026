using _LumenLib.ModuleSystem;
using _LumenLib.ServiceLocatorSystem;
using _LumenLib.SoundSystem.Runtime;
using Members.PSW._01.Code.PlayerSystem.States;
using UnityEngine;

namespace Members.PSW._01.Code.PlayerSystem.Modules
{
    /// <summary>바닥을 걷는 동안 걷기 그림에서 발이 닿는 박자에 맞춰 발소리를 낸다.</summary>
    public class PlayerFootstep : MonoModule
    {
        [SerializeField] private SoundClipSO stepSound;
        [Tooltip("걷기 시작해서 첫 발이 닿을 때까지의 시간")]
        [SerializeField] private float firstStepTime = 0.15f;
        [Tooltip("발소리 간격. 걷기 애니메이션 한 바퀴(0.4초)에 두 번 닿는다")]
        [SerializeField, Min(0.05f)] private float stepInterval = 0.2f;
        [Tooltip("벽에 막힌 것처럼 이보다 느리면 소리를 내지 않는다")]
        [SerializeField] private float minSpeed = 1f;

        private PlayerController _player;
        private GroundChecker _ground;
        private float _timer;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            _player = owner as PlayerController;
            _ground = owner.GetModule<GroundChecker>();
            _timer = firstStepTime;
        }

        private void Update()
        {
            if (_player.CurrentState != PlayerState.Move)
            {
                _timer = firstStepTime;
                return;
            }

            _timer -= Time.deltaTime;
            if (_timer > 0f) return;

            _timer += stepInterval;
            if (_ground.IsGround && Mathf.Abs(_player.Rb.linearVelocity.x) >= minSpeed
                && ServiceLocator.TryGet(out SoundManager sound))
                sound.Play(stepSound);
        }
    }
}
