using _LumenLib.FsmSystem.Runtime;
using Members.PSW._01.Code.BossSystem.Hydra;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Amoeba
{
    [CreateAssetMenu(fileName = "Amoeba grab", menuName = "SO/Boss/Amoeba/Grab state", order = 4)]
    public class AmoebaGrabStateSO : StateSO
    {
        [Tooltip("빗나가면 다른 아메바가 다시 시도한다. 최대 시도 횟수")]
        [Min(1)] public int tryCount = 2;
        public TentacleStab stab = new() { aimTime = 0.7f, lockTime = 0.25f, holdTime = 0.15f, overshoot = 1f, isBlockedByGround = true };
        [Tooltip("붙잡고 끌어당기는 최대 시간")]
        public float pullTime = 1.1f;
        public float recoverTime = 0.5f;
    }
}
