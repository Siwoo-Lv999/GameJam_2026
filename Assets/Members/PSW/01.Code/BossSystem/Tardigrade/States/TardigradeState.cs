using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tardigrade.States
{
    public abstract class TardigradeState : AbstractState
    {
        protected readonly Boss _boss;
        protected readonly TardigradeBodyModule _body;
        protected readonly TardigradeHealthModule _health;
        protected readonly StaggerModule _stagger;

        protected TardigradeState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _boss = owner.GetComponent<Boss>();
            _body = _boss.GetModule<TardigradeBodyModule>();
            _health = owner.GetComponent<TardigradeHealthModule>();
            _stagger = _boss.GetModule<StaggerModule>();
        }

        // 공격 도중에 뒤집혀도 움직임과 표시가 남지 않게 한다
        public override void Exit()
        {
            _body.Stop();
            _body.SetShake(0f);
            _body.SetTilt(0f);
            _body.HideMark();
            _stagger.SetExposed(false);
        }

        protected void FaceTarget()
        {
            if (_boss.Target != null)
                _body.Face(_boss.Target.position.x);
        }
    }
}
