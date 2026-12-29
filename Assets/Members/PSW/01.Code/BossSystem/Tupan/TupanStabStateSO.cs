using _LumenLib.FsmSystem.Runtime;
using Members.PSW._01.Code.BossSystem.Hydra;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tupan
{
    [CreateAssetMenu(fileName = "Tupan stab", menuName = "SO/Boss/Tupan/Stab state", order = 2)]
    public class TupanStabStateSO : StateSO
    {
        [Tooltip("이어서 찌르는 횟수")]
        [Min(1)] public int count = 2;
        public TentacleStab stab = new() { aimTime = 0.55f, lockTime = 0.2f, holdTime = 0.25f, overshoot = 3f };
        [Tooltip("맞은 플레이어의 이동 방향이 뒤집히는 시간")]
        public float reverseTime = 3f;
        public float recoverTime = 0.5f;
    }
}
