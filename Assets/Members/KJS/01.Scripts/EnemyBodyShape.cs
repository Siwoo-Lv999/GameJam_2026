using System.Collections.Generic;
using Members.PSW._01.Code.BossSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts
{
    /// <summary>적의 콜라이더가 덮지 못하는 팔, 꼬리, 가시까지 그림 모양 그대로 맞았는지 본다.</summary>
    public static class EnemyBodyShape
    {
        private const float Step = 0.1f;
        // 촉수와 꼬리 그림은 선 굵기의 이만큼만 채운다
        private const float LineFill = 0.7f;

        private static readonly List<Vector2> Points = new();
        private static readonly List<SpriteRenderer> Sprites = new();
        private static readonly List<LineRenderer> Lines = new();
        private static readonly List<IBodyMark> Marks = new();

        /// <summary>
        /// origin에서 direction으로 반지름 radius인 원을 밀 때, start와 end 사이에서 그림에 처음 닿는 거리와 곳을 구한다.
        /// </summary>
        public static bool TryHit(Enemy enemy, Vector2 origin, Vector2 direction, float radius, float start, float end,
            out float distance, out Vector2 point)
        {
            distance = float.PositiveInfinity;
            point = default;

            SpriteRenderer visual = enemy.GetComponentInChildren<SpriteRenderer>();
            if (visual == null || !visual.enabled) return false;

            // 움직이는 그림에 모양이 없으면 기본 그림의 모양을 쓴다
            Sprite sprite = visual.sprite;
            if (sprite == null || sprite.GetPhysicsShapeCount() == 0) sprite = enemy.Info.enemySprite;
            return sprite != null
                   && TryHitSprite(visual, sprite, origin, direction, radius, start, end, out distance, out point);
        }

        /// <summary>
        /// 보스처럼 그림 여러 장과 선으로 그린 몸에 처음 닿는 거리와 곳을 구한다. IBodyMark가 알려 준 그림은 뺀다.
        /// </summary>
        public static bool TryHit(Component body, Vector2 origin, Vector2 direction, float radius, float end,
            out float distance, out Vector2 point)
        {
            distance = float.PositiveInfinity;
            point = default;

            body.GetComponentsInChildren(Sprites);
            body.GetComponentsInChildren(Lines);
            body.GetComponentsInChildren(Marks);

            foreach (SpriteRenderer visual in Sprites)
            {
                if (visual.sprite == null || visual.color.a <= 0f || IsMark(visual)) continue;
                if (!TryGetRange(visual, origin, direction, radius, Mathf.Min(end, distance), out float from, out float to)) continue;
                if (!TryHitSprite(visual, visual.sprite, origin, direction, radius, from, to, out float hit, out Vector2 at)) continue;
                if (hit >= distance) continue;

                distance = hit;
                point = at;
            }

            foreach (LineRenderer line in Lines)
            {
                if (IsMark(line)) continue;
                if (!TryGetRange(line, origin, direction, radius, Mathf.Min(end, distance), out float from, out float to)) continue;
                if (!TryHitLine(line, origin, direction, radius, from, to, out float hit, out Vector2 at)) continue;
                if (hit >= distance) continue;

                distance = hit;
                point = at;
            }

            return distance < float.PositiveInfinity;
        }

        private static bool IsMark(Renderer visual)
        {
            foreach (IBodyMark mark in Marks)
                if (mark.Mark == visual) return true;
            return false;
        }

        // 원이 그림 근처를 지나는 구간만 살핀다
        private static bool TryGetRange(Renderer visual, Vector2 origin, Vector2 direction, float radius, float end,
            out float from, out float to)
        {
            Bounds bounds = visual.bounds;
            Vector2 toCenter = (Vector2)bounds.center - origin;
            float along = Vector2.Dot(toCenter, direction);
            float reach = ((Vector2)bounds.extents).magnitude + radius;
            from = Mathf.Max(along - reach, 0f);
            to = Mathf.Min(along + reach, end);
            return visual.enabled && from <= to && (toCenter - direction * along).magnitude <= reach;
        }

        private static bool TryHitLine(LineRenderer line, Vector2 origin, Vector2 direction, float radius, float start,
            float end, out float distance, out Vector2 point)
        {
            distance = float.PositiveInfinity;
            point = default;
            int last = line.positionCount - 1;

            for (int i = 1; i <= last; i++)
            {
                Vector2 a = GetLinePoint(line, i - 1);
                Vector2 b = GetLinePoint(line, i);
                float half = line.widthCurve.Evaluate((i - 0.5f) / last) * line.widthMultiplier * LineFill * 0.5f;
                if (half <= 0.01f) continue;

                for (float along = start; along <= end && along < distance; along += Step)
                {
                    Vector2 center = origin + direction * along;
                    Vector2 closest = GetClosestOnEdge(center, a, b);
                    if ((closest - center).sqrMagnitude > (radius + half) * (radius + half)) continue;

                    distance = along;
                    point = closest;
                }
            }

            return distance < float.PositiveInfinity;
        }

        private static Vector2 GetLinePoint(LineRenderer line, int index)
        {
            Vector3 position = line.GetPosition(index);
            return line.useWorldSpace ? position : line.transform.TransformPoint(position);
        }

        private static bool TryHitSprite(SpriteRenderer visual, Sprite sprite, Vector2 origin, Vector2 direction,
            float radius, float start, float end, out float distance, out Vector2 point)
        {
            distance = float.PositiveInfinity;
            point = default;

            for (int i = 0; i < sprite.GetPhysicsShapeCount(); i++)
            {
                sprite.GetPhysicsShape(i, Points);
                for (int j = 0; j < Points.Count; j++)
                {
                    Vector2 local = Points[j];
                    if (visual.flipX) local.x = -local.x;
                    if (visual.flipY) local.y = -local.y;
                    Points[j] = visual.transform.TransformPoint(local);
                }

                for (float along = start; along <= end && along < distance; along += Step)
                {
                    Vector2 center = origin + direction * along;
                    Vector2 closest = GetClosestPoint(center);
                    if ((closest - center).sqrMagnitude > radius * radius) continue;

                    distance = along;
                    point = closest;
                }
            }

            return distance < float.PositiveInfinity;
        }

        // 모양 안에 있으면 그 자리를 그대로 돌려준다
        private static Vector2 GetClosestPoint(Vector2 position)
        {
            bool isInside = false;
            float nearest = float.PositiveInfinity;
            Vector2 closest = position;

            for (int i = 0, j = Points.Count - 1; i < Points.Count; j = i++)
            {
                Vector2 a = Points[j];
                Vector2 b = Points[i];
                if (a.y > position.y != b.y > position.y &&
                    position.x < (b.x - a.x) * (position.y - a.y) / (b.y - a.y) + a.x)
                    isInside = !isInside;

                Vector2 candidate = GetClosestOnEdge(position, a, b);
                float distance = (candidate - position).sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance;
                closest = candidate;
            }

            return isInside ? position : closest;
        }

        private static Vector2 GetClosestOnEdge(Vector2 position, Vector2 a, Vector2 b)
        {
            Vector2 edge = b - a;
            float t = edge.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(position - a, edge) / edge.sqrMagnitude) : 0f;
            return a + edge * t;
        }
    }
}
