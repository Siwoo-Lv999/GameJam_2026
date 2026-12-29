using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra
{
    [CreateAssetMenu(fileName = "Hydra sweep", menuName = "SO/Boss/Hydra/Sweep state", order = 2)]
    public class HydraSweepStateSO : StateSO
    {
        public TentacleSweep sweep = new();
        [Min(.5f)] public float tideWarning = 1.25f;
        public float recoverTime = 0.6f;
    }
}
