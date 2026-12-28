using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>카메라가 있는 구역의 색으로 동굴 배경과 전역광을 물들인다. 구역 경계에서는 두 색이 서서히 섞인다.</summary>
    [DefaultExecutionOrder(900)]
    public class ZoneBackdrop : MonoBehaviour
    {
        [Serializable]
        private struct Layer
        {
            public SpriteRenderer renderer;
            [Tooltip("구역 배경색에 곱하는 밝기. 가까운 층일수록 어둡게 둔다")]
            public float brightness;
        }

        [SerializeField] private MapGenerator generator;
        [SerializeField] private Layer[] layers;
        [Tooltip("구역 경계에서 색이 섞이는 폭 (칸)")]
        [SerializeField, Min(1f)] private float blendWidth = 14f;

        [Header("Light")]
        [Tooltip("구역마다 색을 바꿀 전역광. 처음 색은 지상에서 쓴다")]
        [SerializeField] private Light2D globalLight;
        [Tooltip("카메라가 이 높이보다 위면 지상 조명색만 쓴다")]
        [SerializeField] private float surfaceY = 29f;
        [Tooltip("카메라가 이 높이보다 아래면 구역 조명색만 쓴다")]
        [SerializeField] private float caveY = 20f;

        private Camera _camera;
        private Color _surfaceLight;

        private void Awake() => _surfaceLight = globalLight.color;

        private void LateUpdate()
        {
            if (_camera == null)
            {
                _camera = Camera.main;
                if (_camera == null) return;
            }

            Vector2 position = _camera.transform.position;
            GetColors(position, out Color color, out Color lightColor);

            float surface = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(caveY, surfaceY, position.y));
            globalLight.color = Color.Lerp(lightColor, _surfaceLight, surface);

            // 맨 뒤는 LightingRig가 카메라 배경색으로 칠한다
            _camera.backgroundColor = color;
            foreach (Layer layer in layers)
            {
                Color layerColor = color * layer.brightness;
                layerColor.a = 1f;
                layer.renderer.color = layerColor;
            }
        }

        private void GetColors(Vector2 position, out Color backdrop, out Color lightColor)
        {
            IReadOnlyList<MapZone> zones = generator.Zones;
            float nearest = float.MaxValue;
            foreach (MapZone zone in zones)
                nearest = Mathf.Min(nearest, MapTerrain.GetZoneDistance(zone, position.x, position.y));

            // 안쪽은 음수, 바깥은 양수라서 경계를 사이에 둔 두 구역의 차이는 경계까지 거리의 두 배다
            backdrop = lightColor = Color.clear;
            float total = 0f;
            foreach (MapZone zone in zones)
            {
                float distance = MapTerrain.GetZoneDistance(zone, position.x, position.y) - nearest;
                float weight = Mathf.SmoothStep(0f, 1f, 1f - distance / blendWidth);
                backdrop += zone.backdropColor * weight;
                lightColor += zone.lightColor * weight;
                total += weight;
            }

            backdrop /= total;
            lightColor /= total;
            backdrop.a = lightColor.a = 1f;
        }
    }
}
