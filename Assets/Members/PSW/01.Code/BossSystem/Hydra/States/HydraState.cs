using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra.States
{
    public abstract class HydraState : AbstractState
    {
        protected readonly Boss _boss;
        protected readonly HydraBodyModule _body;
        protected readonly StaggerModule _stagger;

        protected HydraState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _boss = owner.GetComponent<Boss>();
            _body = _boss.GetModule<HydraBodyModule>();
            _stagger = _boss.GetModule<StaggerModule>();
        }

        // 도중에 끊겨도 뻗은 촉수가 남지 않게 한다
        public override void Exit()
        {
            SetExposed(false);
            _body.CancelAll();
        }

        /// <summary>촉수가 땅에 묶여 가릴 수 없는 동안 입의 약점을 드러낸다. 재생하는 중이면 드러나지 않는다.</summary>
        protected void SetExposed(bool isExposed) => _stagger.SetExposed(isExposed && !_stagger.IsBlocked);
    }
}
