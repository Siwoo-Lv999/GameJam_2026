using _LumenLib.ModuleSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    // 공격 준비, 공격, 복귀까지 따로 그린 적에 EnemyAnimationModule 대신 붙인다.
    public class EnemyFrameModule : MonoModule, IRespawnable
    {
        private enum Phase { Idle, Hurt, Windup, Strike, Recover, Dead }

        [SerializeField] private SpriteRenderer visual;
        [SerializeField, Min(1f)] private float idleFrameRate = 8f;
        [SerializeField] private Sprite[] idle;
        [Tooltip("준비 시간에 맞춰 한 번 재생한다.")]
        [SerializeField] private Sprite[] windup;
        [SerializeField] private Sprite[] strike;
        [Tooltip("공격 그림을 한 번 다 보여 주는 시간(초)")]
        [SerializeField, Min(0.01f)] private float strikeTime = 0.5f;
        [SerializeField] private bool loopStrike;
        [Tooltip("공격 뒤 쉬는 시간에 맞춰 한 번 재생한다.")]
        [SerializeField] private Sprite[] recover;
        [SerializeField] private Sprite dead;

        private Enemy _enemy;
        private EnemyAttackModule _attack;
        private Phase _phase;
        private float _startTime;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _enemy = (Enemy)owner;
            _attack = owner.GetModule<EnemyAttackModule>();
        }

        public void Respawn()
        {
            _phase = Phase.Idle;
            _startTime = Time.time;
            visual.sprite = idle[0];
        }

        // Enemy가 상태를 바꾼 뒤, EnemyFeedbackModule이 그림을 쓰기 전에 고른다.
        private void Update()
        {
            if (_enemy == null) return;

            Phase phase = GetPhase();
            if (phase != _phase)
            {
                _phase = phase;
                _startTime = Time.time;
            }

            float elapsed = Time.time - _startTime;
            visual.sprite = phase switch
            {
                Phase.Dead => dead,
                Phase.Hurt => idle[0],
                Phase.Windup => Pick(windup, elapsed / Mathf.Max(0.01f, _attack.Data.windup), false),
                Phase.Strike => Pick(strike, elapsed / strikeTime, loopStrike),
                Phase.Recover => Pick(recover, elapsed / Mathf.Max(0.01f, _attack.Data.recovery), false),
                _ => Pick(idle, elapsed * idleFrameRate / idle.Length, true)
            };
        }

        private Phase GetPhase()
        {
            switch (_enemy.CurrentState)
            {
                case EnemyStateType.Dead: return Phase.Dead;
                case EnemyStateType.Hit:
                case EnemyStateType.Stun: return Phase.Hurt;
                case EnemyStateType.Attack:
                    if (!_attack.HasExecuted) return Phase.Windup;
                    return _attack.IsFinished ? Phase.Recover : Phase.Strike;
                default: return Phase.Idle;
            }
        }

        private static Sprite Pick(Sprite[] frames, float progress, bool loop)
        {
            int index = Mathf.FloorToInt(progress * frames.Length);
            return frames[loop ? index % frames.Length : Mathf.Min(index, frames.Length - 1)];
        }
    }
}
