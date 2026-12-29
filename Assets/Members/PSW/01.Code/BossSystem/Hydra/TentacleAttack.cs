using System;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra
{
    /// <summary>촉수 하나가 조준하고, 뻗고, 버티다가 돌아오는 찌르기 한 번의 수치</summary>
    [Serializable]
    public class TentacleStab
    {
        [Tooltip("움츠리며 조준하는 시간")]
        public float aimTime = 0.5f;
        [Tooltip("조준을 멈추고 뻗기까지의 시간. 플레이어가 피할 틈")]
        public float lockTime = 0.2f;
        public float strikeSpeed = 60f;
        [Tooltip("뻗은 채 버티는 시간. 이 동안에도 닿으면 맞는다")]
        public float holdTime = 0.25f;
        [Tooltip("노린 곳을 지나 더 뻗는 거리")]
        public float overshoot = 2f;
        [Tooltip("켜면 발판이나 벽 뒤에 숨어 막을 수 있다. 끄면 노린 곳까지는 뚫고 간다")]
        public bool isBlockedByGround;
        public int damage = 1;
        [Tooltip("뻗거나 휘두르는 순간 나는 소리")]
        public BossSound sound;
        [Tooltip("맞아서 다쳤을 때 일반 피격음 대신 나는 소리. None이면 일반 피격음이 난다")]
        public BossSound hitSound;
    }

    /// <summary>촉수 하나로 바닥을 쓰는 공격의 수치</summary>
    [Serializable]
    public class TentacleSweep
    {
        [Tooltip("촉수를 치켜들고 예고하는 시간")]
        public float readyTime = 0.7f;
        public float sweepTime = 0.75f;
        [Tooltip("히드라에서 양옆으로 쓸고 가는 거리")]
        public float range = 10f;
        [Tooltip("쓸기 시작하고 끝낼 때 치켜드는 높이")]
        public float lift = 5f;
        [Tooltip("바닥에서 촉수 끝까지의 높이. 점프로 넘을 수 있어야 한다")]
        public float groundGap = 0.4f;
        [Tooltip("촉수의 이 지점부터 끝까지만 맞는다. 0은 뿌리, 1은 끝")]
        [Range(0f, 1f)] public float hitFrom = 0.6f;
        public int damage = 1;
        [Tooltip("뻗거나 휘두르는 순간 나는 소리")]
        public BossSound sound;
        [Tooltip("맞아서 다쳤을 때 일반 피격음 대신 나는 소리. None이면 일반 피격음이 난다")]
        public BossSound hitSound;
    }

    /// <summary>촉수 하나를 뿌리 둘레로 크게 휘두르는 공격의 수치</summary>
    [Serializable]
    public class TentacleSwing
    {
        [Tooltip("촉수를 뻗어 들고 예고하는 시간")]
        public float readyTime = 0.8f;
        public float swingTime = 0.7f;
        [Tooltip("뿌리에서 촉수 끝까지의 거리. 이 밖으로 나가면 맞지 않는다")]
        public float radius = 7f;
        public int damage = 1;
        [Tooltip("뻗거나 휘두르는 순간 나는 소리")]
        public BossSound sound;
        [Tooltip("맞아서 다쳤을 때 일반 피격음 대신 나는 소리. None이면 일반 피격음이 난다")]
        public BossSound hitSound;
    }
}
