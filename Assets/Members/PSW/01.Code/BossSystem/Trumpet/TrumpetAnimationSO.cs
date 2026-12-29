using System;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Trumpet
{
    public enum TrumpetClip
    {
        Idle,
        SuctionReady, Suction, SuctionEnd,
        SpitReady, Spit, SpitEnd,
        RoarReady, Roar, RoarEnd,
        SlamReady, Slam,
        Move, Stun, Dead
    }

    /// <summary>나팔벌레의 동작별 그림과, 그림마다 다른 입과 몸통의 위치.</summary>
    [CreateAssetMenu(fileName = "Trumpet animation", menuName = "SO/Boss/Trumpet/Animation", order = 10)]
    public class TrumpetAnimationSO : ScriptableObject
    {
        /// <summary>좌표는 발이 원점이고 왼쪽을 보는 그림 기준이다.</summary>
        [Serializable]
        public class Frame
        {
            public Sprite sprite;
            public Vector2 mouth;
            [Tooltip("몸통 판정 캡슐의 양 끝")]
            public Vector2 bellStart;
            public Vector2 bellEnd;
            public float bellRadius;
        }

        [Serializable]
        public class Clip
        {
            public TrumpetClip type;
            [Tooltip("한 장을 보여 주는 시간. 상태가 전체 시간을 정하면 무시한다")]
            public float frameTime = 0.12f;
            public bool isLooping;
            [Tooltip("조준한 쪽으로 몸이 기우는 비율. 음수면 반대로 젖힌다")]
            [Range(-1f, 1f)] public float lean;
            public Frame[] frames;
        }

        [SerializeField] private Clip[] clips;

        public Clip Get(TrumpetClip type)
        {
            Clip clip = Array.Find(clips, item => item.type == type);
            Debug.Assert(clip != null && clip.frames.Length > 0, $"나팔벌레의 {type} 그림이 없다.", this);
            return clip;
        }
    }
}
