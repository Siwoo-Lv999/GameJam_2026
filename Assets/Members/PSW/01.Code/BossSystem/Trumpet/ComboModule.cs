using _LumenLib.ModuleSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Trumpet
{
    /// <summary>공격이 끝났을 때 확률에 따라 쉬지 않고 다음 공격으로 잇는다.</summary>
    public class ComboModule : MonoModule
    {
        [Tooltip("공격이 끝날 때마다 바로 다음 공격으로 이어질 확률")]
        [SerializeField, Range(0f, 1f)] private float chance = 0.5f;

        private Boss _boss;
        private PatternModule _pattern;
        private TrumpetBodyModule _body;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            _boss = owner as Boss;
            _pattern = _boss.GetModule<PatternModule>();
            _body = _boss.GetModule<TrumpetBodyModule>();
        }

        /// <summary>이어서 공격하면 상태를 바꾸고 true. false면 원래대로 쉰다.</summary>
        public bool TryCombo()
        {
            if (_boss.Target == null || Random.value >= chance) return false;

            _boss.ChangeState(PickAttack());
            return true;
        }

        private BossStateType PickAttack()
        {
            // 분열한 짝이 빨아들이는 동안에는 뱉어서 압박한다
            if (_boss.Group.Suctioner != null) return BossStateType.Spit;

            // 직전에 이동한 것으로 쳐서 공격만 고른다
            _pattern.MarkUsed(BossStateType.Move);
            return _pattern.PickNext(Vector2.Distance(_boss.Target.position, _body.FootPosition)).state;
        }
    }
}
