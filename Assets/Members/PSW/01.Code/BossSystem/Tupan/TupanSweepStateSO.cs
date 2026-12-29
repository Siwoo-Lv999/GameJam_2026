using _LumenLib.FsmSystem.Runtime;
using Members.PSW._01.Code.BossSystem.Hydra;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tupan
{
    [CreateAssetMenu(fileName = "Tupan sweep", menuName = "SO/Boss/Tupan/Sweep state", order = 3)]
    public class TupanSweepStateSO : StateSO
    {
        public TentacleSwing swing = new();
        [Tooltip("휘두르는 각도. 360이면 한 바퀴")]
        public float arc = 360f;
        public Color warningColor = new(1f, 0.45f, 0.4f);
        public float recoverTime = 0.6f;
    }
}
