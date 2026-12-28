using System.Collections.Generic;
using UnityEngine;

namespace Members.KJS._01.Scripts
{
    public static class GroundPath
    {
        private const float StepLength = 0.2f;
        private const float MaxStepHeight = 0.25f;

        private static readonly List<RaycastHit2D> Hits = new();

        // 발밑에서 땅을 따라 갈 수 있는 거리. 벽이나 낭떠러지, 큰 턱에서 멈춘다.
        public static float GetReach(Vector2 foot, float direction, float distance, float height, ContactFilter2D filter)
        {
            Vector2 forward = Vector2.right * direction;
            Vector2 middle = foot + Vector2.up * (height * 0.5f + 0.05f);
            if (Physics2D.BoxCast(middle, new Vector2(0.02f, height - 0.1f), 0f, forward, filter, Hits, distance) > 0)
                distance = Hits[0].distance;

            for (float reach = 0f; ; reach = Mathf.Min(reach + StepLength, distance))
            {
                Vector2 above = foot + forward * reach + Vector2.up * MaxStepHeight;
                if (Physics2D.Raycast(above, Vector2.down, filter, Hits, MaxStepHeight * 2f) == 0)
                    return Mathf.Max(0f, reach - StepLength);
                if (reach >= distance) return distance;
            }
        }
    }
}
