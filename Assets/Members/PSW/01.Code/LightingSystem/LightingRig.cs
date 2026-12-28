using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Members.PSW._01.Code.LightingSystem
{
    /// <summary>
    /// 씬에 놓고 Player만 연결하면 전역광, 플레이어 조명, 비네트·블룸이 적용된다.
    /// 씬에 원래 있던 전역광은 끄고, 메인 카메라의 포스트 프로세싱은 켠다.
    /// </summary>
    [ExecuteAlways]
    [DefaultExecutionOrder(1000)]
    public class LightingRig : MonoBehaviour
    {
        [Tooltip("조명이 따라다닐 플레이어")]
        [SerializeField] private Transform player;

        [Header("프리팹 내부 참조 (건드리지 않아도 됨)")]
        [SerializeField] private Light2D globalLight;
        [SerializeField] private Light2D playerLight;
        [SerializeField] private SpriteRenderer background;

        private Camera _camera;
        private bool _isApplied;

        private void OnEnable() => _isApplied = false;

        private void LateUpdate()
        {
            // 편집 모드에서는 플레이어를 연결하기 전까지 씬을 바꾸지 않는다
            if (!Application.isPlaying && player == null) return;

            if (!_isApplied) Apply();

            if (player != null) playerLight.transform.position = player.position;
            FitBackground();
        }

        private void Apply()
        {
            _isApplied = true;

            if (player == null)
                Debug.LogWarning("LightingRig에 Player가 연결되지 않아 플레이어 조명을 끕니다.", this);

            DisableOtherGlobalLights();
            globalLight.enabled = true;
            playerLight.enabled = player != null;
            EnablePostProcessing();
        }

        // 같은 레이어에 전역광이 둘이면 유니티가 에러를 낸다
        private void DisableOtherGlobalLights()
        {
            foreach (Light2D light in FindObjectsByType<Light2D>(FindObjectsSortMode.None))
            {
                if (light == globalLight || !light.enabled) continue;
                if (light.lightType != Light2D.LightType.Global) continue;

                RecordChange(light);
                light.enabled = false;
            }
        }

        private void EnablePostProcessing()
        {
            _camera = Camera.main;
            if (_camera == null)
            {
                Debug.LogWarning("MainCamera 태그가 붙은 카메라가 없어 비네트와 블룸이 적용되지 않습니다.", this);
                return;
            }

            UniversalAdditionalCameraData data = _camera.GetUniversalAdditionalCameraData();
            if (data.renderPostProcessing) return;

            RecordChange(data);
            data.renderPostProcessing = true;
        }

        // 카메라 배경색은 조명을 받지 않으므로 같은 색의 스프라이트를 화면 크기로 깔아 준다
        private void FitBackground()
        {
            bool isUsable = _camera != null && _camera.orthographic
                            && _camera.clearFlags == CameraClearFlags.SolidColor;
            background.enabled = isUsable;
            if (!isUsable) return;

            Vector3 position = _camera.transform.position;
            position.z = 0f;
            float height = _camera.orthographicSize * 2f;

            // 카메라가 흔들리거나 이 스크립트보다 늦게 움직여도 가장자리가 비지 않게 여유를 둔다
            const float margin = 1.5f;
            background.transform.position = position;
            background.transform.localScale = new Vector3(height * _camera.aspect * margin, height * margin, 1f);

            Color color = _camera.backgroundColor;
            color.a = 1f;
            background.color = color;
        }

        private static void RecordChange(Object target)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying) UnityEditor.Undo.RecordObject(target, "Apply Lighting Rig");
#endif
        }

#if UNITY_EDITOR
        private void OnValidate() => _isApplied = false;
#endif
    }
}
