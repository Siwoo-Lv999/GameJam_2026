using _LumenLib.FsmSystem.Runtime;
using Members.PSW._01.Code.BossSystem.Hydra;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tupan
{
    [CreateAssetMenu(fileName = "Tupan blind", menuName = "SO/Boss/Tupan/Blind state", order = 5)]
    public class TupanBlindStateSO : StateSO
    {
        [Tooltip("부하를 다시 만들고 화면을 가리러 가기까지의 시간")]
        public float gatherTime = 1.1f;
        [Tooltip("화면을 가리기 시작하고 첫 촉수가 나오기까지의 시간. 가릴 때부터 조작이 반대로 바뀐다")]
        public float coverTime = 0.9f;
        [Tooltip("바닥에서 찌르는 횟수")]
        [Min(1)] public int volleyCount = 6;
        public float volleyInterval = 1f;
        [Tooltip("한 번에 솟는 촉수 수. 가운데 것이 플레이어 바로 밑에서 나온다")]
        [Min(1)] public int spikeCount = 3;
        [Tooltip("촉수 사이의 거리")]
        public float spikeSpacing = 4f;
        public TentacleStab stab = new() { aimTime = 0.6f, lockTime = 0.2f, holdTime = 0.2f, overshoot = 0f };
        public float recoverTime = 0.3f;
    }
}
