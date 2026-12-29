using _LumenLib.FsmSystem.Runtime;
using Members.PSW._01.Code.BossSystem.Hydra;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Amoeba
{
    [CreateAssetMenu(fileName = "Amoeba radial", menuName = "SO/Boss/Amoeba/Radial state", order = 1)]
    public class AmoebaRadialStateSO : StateSO
    {
        [Tooltip("위족을 뻗는 횟수. 뻗을 때마다 방향이 엇갈린다")]
        [Min(1)] public int volleyCount = 3;
        [Tooltip("주변 아메바들이 위족을 뻗는 거리")]
        public float range = 13f;
        public TentacleStab stab = new() { aimTime = 0.6f, lockTime = 0.1f, holdTime = 0.3f, overshoot = 0f };
        public float recoverTime = 0.6f;
    }
}
