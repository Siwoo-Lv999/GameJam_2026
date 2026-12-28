using System;
using UnityEngine;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>
    /// 카메라가 움직일 때 배경과 전경 레이어를 깊이에 따라 다르게 움직인다.
    /// 방 하나짜리 씬이면 이 오브젝트를 방 중앙에 두고, 넓은 맵이면 레이어를 반복시켜 끝없이 이어지게 한다.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class ParallaxBackdrop : MonoBehaviour
    {
        [Serializable]
        private struct Layer
        {
            public Transform transform;
            [Tooltip("카메라를 따라가는 비율. 1이면 아주 먼 배경, 0이면 지형과 같은 깊이, 음수면 전경")]
            public float cameraFollow;
            [Tooltip("이 간격마다 같은 그림이 이어지는 레이어의 반복 간격. 0이면 반복하지 않는다")]
            public Vector2 repeatSize;
            [Tooltip("세로로는 화면에 붙인다. 화면 위아래 가장자리를 덮는 전경에 쓴다")]
            public bool lockVertical;
        }

        [SerializeField] private Layer[] layers;

        private Transform _camera;

        private void LateUpdate()
        {
            if (_camera == null)
            {
                if (Camera.main == null) return;
                _camera = Camera.main.transform;
            }

            Vector2 center = transform.position;
            Vector2 cameraPosition = _camera.position;

            foreach (Layer layer in layers)
            {
                Vector2 position = center + (cameraPosition - center) * layer.cameraFollow;
                position.x = Wrap(position.x, cameraPosition.x, layer.repeatSize.x);
                position.y = layer.lockVertical
                    ? cameraPosition.y
                    : Wrap(position.y, cameraPosition.y, layer.repeatSize.y);
                layer.transform.position = position;
            }
        }

        // 그림이 똑같아 보이는 위치 중 카메라에 가장 가까운 곳을 고른다
        private static float Wrap(float position, float target, float size) =>
            size > 0f ? position + Mathf.Round((target - position) / size) * size : position;
    }
}
