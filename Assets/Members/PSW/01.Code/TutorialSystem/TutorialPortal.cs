using Members.PSW._01.Code.MapSystem;
using Members.PSW._01.Code.PlayerSystem;
using Members.PSW._01.Code.PlayerSystem.States;
using Members.PSW._01.Code.ScreenSystem;
using UnityEngine;

namespace Members.PSW._01.Code.TutorialSystem
{
    /// <summary>튜토리얼 끝의 포탈. 쓰면 맵을 여는 대신 게임 씬으로 넘어간다. 저장이 없으므로 지상에서 시작한다.</summary>
    [RequireComponent(typeof(QuantumPortal))]
    public class TutorialPortal : MonoBehaviour
    {
        [Tooltip("Build Settings에 들어 있어야 한다")]
        [SerializeField] private string gameSceneName = "LumenScene";

        private QuantumPortal _portal;

        private void Awake()
        {
            _portal = GetComponent<QuantumPortal>();
            _portal.OnUsed += Leave;
        }

        private void OnDestroy() => _portal.OnUsed -= Leave;

        private void Leave(QuantumPortal _, PlayerController player)
        {
            if (!Application.CanStreamedLevelBeLoaded(gameSceneName))
            {
                Debug.LogError($"'{gameSceneName}' 씬이 Build Settings에 없어 튜토리얼을 끝낼 수 없습니다.", this);
                return;
            }

            // 화면이 어두워지는 동안 포탈 속에 들어가 있는다
            player.ChangeState(PlayerState.Rest);
            ScreenFader.LoadScene(gameSceneName);
        }
    }
}
