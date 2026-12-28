using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    // 땅속에서 멈춰 자리를 표시한 뒤 튀어나와 위에 있는 플레이어를 띄운다. 그 뒤 recovery 동안 밖에 드러나 있다.
    public class EnemyBurstAttackModule : EnemyBodyAttackModule
    {
        private const float MarkHeight = 0.49f;

        [SerializeField] private SpriteRenderer mark;

        private BurstAttackDataSo _data;
        private EnemyBurrowMovementModule _burrow;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _data = GetData<BurstAttackDataSo>();
            _burrow = owner.GetModule<EnemyBurrowMovementModule>();
            mark.enabled = false;
        }

        // 사거리 안에서도 땅속에서 계속 따라간다.
        public override void MoveInRange(Vector2 target) => _movement.MoveTo(target);

        public override void Begin(Vector2 target)
        {
            base.Begin(target);
            _burrow.Burrow();
            mark.enabled = true;
            mark.transform.position = _burrow.Foot + Vector2.up * (MarkHeight * .31f);
            mark.transform.localScale = new Vector3(_data.size.x, MarkHeight, 1f);
        }

        public override void Execute()
        {
            mark.enabled = false;
            _burrow.Surface();
            if (TryHit(out HealthModule target))
                PlayerEffects.Get(target).Launch(Vector2.up * _data.launchSpeed);
            Finish();
        }

        public override void End()
        {
            base.End();
            mark.enabled = false;
        }

        protected override bool FindHitTarget(out HealthModule target) =>
            _detection.TryGetTargetInBox(_burrow.Foot + Vector2.up * (_data.size.y * 0.5f), _data.size, 0f, out target);

        private void OnDisable() => mark.enabled = false;
    }
}
