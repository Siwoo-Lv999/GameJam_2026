using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra
{
    [CreateAssetMenu(fileName = "Hydra radial", menuName = "SO/Boss/Hydra/Radial state", order = 4)]
    public class HydraRadialStateSO : StateSO
    {
        [Tooltip("모든 촉수를 뻗는 횟수. 뻗을 때마다 빈틈의 위치가 바뀐다")]
        [Min(1)] public int volleyCount = 2;
        public TentacleStab stab = new() { aimTime = 0.7f, lockTime = 0.1f, holdTime = 0.35f, overshoot = 0f, isBlockedByGround = true };
        [Min(.4f)] public float cutWarning = .85f;
        [Min(.5f)] public float tideWarning = 1.25f;
        public float recoverTime = 0.8f;
    }
}
