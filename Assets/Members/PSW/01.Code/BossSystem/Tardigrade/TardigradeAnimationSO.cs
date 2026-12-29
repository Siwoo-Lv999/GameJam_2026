using System;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tardigrade
{
    public enum TardigradeClip
    {
        Idle,
        ChargeReady, Charge,
        StompReady, Stomp,
        LeapReady, LeapUp, LeapDown, Land,
        SweepFrontReady, SweepFront, SweepBackReady, SweepBack,
        Tumble, FlipIdle, Rise,
        Dead
    }

    /// <summary>물곰의 동작별 그림. 왼쪽을 보고 발밑이 원점이다.</summary>
    [CreateAssetMenu(fileName = "Tardigrade animation", menuName = "SO/Boss/Tardigrade/Animation", order = 10)]
    public class TardigradeAnimationSO : ScriptableObject
    {
        [Serializable]
        public class Clip
        {
            public TardigradeClip type;
            [Tooltip("한 장을 보여 주는 시간. 상태가 전체 시간을 정하면 무시한다")]
            public float frameTime = 0.12f;
            public bool isLooping;
            public Sprite[] frames;
        }

        [SerializeField] private Clip[] clips;

        public Clip Get(TardigradeClip type)
        {
            Clip clip = Array.Find(clips, item => item.type == type);
            Debug.Assert(clip != null && clip.frames.Length > 0, $"물곰의 {type} 그림이 없다.", this);
            return clip;
        }
    }
}
