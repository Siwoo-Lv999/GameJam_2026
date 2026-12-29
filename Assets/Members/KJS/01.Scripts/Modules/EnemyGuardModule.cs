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
        private Vector3 _shellSize;
        private Color _shellColor;
        private float _blocked = -1;

        public bool IsGuarding => _enemy.CurrentState == EnemyStateType.Chase;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _enemy = (Enemy)owner;
            shell.enabled = false;
            _shellSize = shell.transform.localScale;
            _shellColor = shell.color;
        }

        public int Reduce(int damage)
        {
            if (IsGuarding)
            {
                _blocked = Time.time;
                EnemySfx.Play(EnemySfx.Cue.Block, shell.bounds.center);
                CombatParticles.Instance.Pulse(shell.bounds.center,new Color32(255,211,93,255),2.15f);
            }
            return IsGuarding ? Mathf.Max(1, Mathf.RoundToInt(damage * (1f - damageReduction))) : damage;
        }

        private void Update()
        {
            if (!_enemy) return;
            shell.enabled = IsGuarding;
            if (!shell.enabled) return;
            float hit = Mathf.Max(0,1-(Time.time-_blocked)/.22f);
            shell.transform.localScale = _shellSize*(1+.035f*Mathf.Sin(Time.time*7)+hit*.14f);
            shell.color = Color.Lerp(_shellColor,new Color(1,.83f,.35f,1),hit);
        }
    }
}
