using _LumenLib.FsmSystem.Runtime;
using Members.PSW._01.Code.BossSystem.Hydra;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Amoeba
{
    [CreateAssetMenu(fileName = "Amoeba stab", menuName = "SO/Boss/Amoeba/Stab state", order = 3)]
    public class AmoebaStabStateSO : StateSO
    {
        [Tooltip("뻗는 횟수. 네 아메바가 돌아가며 뻗는다")]
        [Min(1)] public int count = 5;
        [Tooltip("다음 아메바가 뻗기까지의 시간차")]
        public float interval = 0.45f;
        public TentacleStab stab = new() { aimTime = 0.55f, lockTime = 0.2f, holdTime = 0.2f, overshoot = 2f };
        public float recoverTime = 0.5f;
    }
}
