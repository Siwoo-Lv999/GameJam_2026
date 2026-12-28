using _LumenLib.ModuleSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    // 추적하는 동안에만 껍데기로 받는 피해를 줄인다. 줄이는 계산은 EnemyHealthModule이 부른다.
    public class EnemyGuardModule : MonoModule
    {
        [SerializeField] private SpriteRenderer shell;
        [SerializeField, Range(0f, 1f)] private float damageReduction = 0.5f;
        private Enemy _enemy;

        public bool IsGuarding => _enemy.CurrentState == EnemyStateType.Chase;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _enemy = (Enemy)owner;
            shell.enabled = false;
        }

        public int Reduce(int damage) =>
            IsGuarding ? Mathf.Max(1, Mathf.RoundToInt(damage * (1f - damageReduction))) : damage;

        private void Update()
        {
            if (_enemy != null) shell.enabled = IsGuarding;
        }
    }
}
