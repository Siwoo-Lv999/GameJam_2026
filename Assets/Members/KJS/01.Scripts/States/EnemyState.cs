using _LumenLib.FsmSystem.Runtime;
using Members.KJS._01.Scripts.Modules;
using UnityEngine;

namespace Members.KJS._01.Scripts.States
{
    public abstract class EnemyState : AbstractState
    {
        protected readonly Enemy _enemy;
        protected readonly EnemyMovementModule _movement;
        protected readonly EnemyDetectionModule _detection;
        protected readonly EnemyAttackModule _attack;
        private readonly EnemyAnimationModule _animation;

        protected EnemyInfoSo Info => _enemy.Info;

        protected EnemyState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _enemy = owner.GetComponent<Enemy>();
            _movement = _enemy.GetModule<EnemyMovementModule>();
            _detection = _enemy.GetModule<EnemyDetectionModule>();
            _attack = _enemy.GetModule<EnemyAttackModule>();
            _animation = _enemy.GetModule<EnemyAnimationModule>();
        }

        public override void Enter()
        {
            if (_animation != null) _animation.Play(_stateSO.animHash);
        }
    }
}
