using UnityEngine;

namespace Members.PSW._01.Code.LightingSystem
{
    /// <summary>
    /// 맵에 수백 개 있는 LightPulse를 한곳에서 돌린다. 화면 밖의 조명은 건너뛴다.
    /// 첫 LightPulse가 켜질 때 저절로 만들어지므로 씬에 놓지 않아도 된다.
    /// </summary>
    public class LightPulseRunner : MonoBehaviour
    {
        // 이 스크립트 다음에 카메라가 움직여도 가장자리의 조명이 멈춰 보이지 않게 한다
        private const float Margin = 3f;

        private static LightPulseRunner _instance;

        private Camera _camera;

        internal static void Ensure()
        {
            if (_instance == null)
                _instance = new GameObject(nameof(LightPulseRunner)).AddComponent<LightPulseRunner>();
        }

        private void LateUpdate()
        {
            if (_camera == null)
            {
                _camera = Camera.main;
                if (_camera == null) return;
            }

            Vector2 center = _camera.transform.position;
            float halfHeight = _camera.orthographicSize + Margin;
            float halfWidth = halfHeight * _camera.aspect;
            float time = Time.time;

            foreach (LightPulse light in LightPulse.Active)
            {
                Vector2 offset = (Vector2)light.transform.position - center;
                if (Mathf.Abs(offset.x) <= halfWidth + light.Reach && Mathf.Abs(offset.y) <= halfHeight + light.Reach)
                    light.Pulse(time);
            }
        }
    }
}
