using _LumenLib.FsmSystem.Runtime;
using Members.PSW._01.Code.BossSystem.Hydra;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tupan
{
    [CreateAssetMenu(fileName = "Tupan infect", menuName = "SO/Boss/Tupan/Infect state", order = 5)]
    public class TupanInfectStateSO : StateSO
    {
        [Tooltip("아메바에게 다가가는 속도")]
        public float approachSpeed = 14f;
        [Tooltip("아메바와 이만큼 떨어진 곳에서 찌른다")]
        public float stabDistance = 6f;
        [Tooltip("이 시간이 지나도 다가가지 못하면 그 자리에서 찌른다")]
        public float approachTimeout = 4f;
        public TentacleStab stab = new() { aimTime = 0.6f, lockTime = 0.1f, holdTime = 0.35f, overshoot = 0f };
        public float recoverTime = 0.4f;
    }
}
