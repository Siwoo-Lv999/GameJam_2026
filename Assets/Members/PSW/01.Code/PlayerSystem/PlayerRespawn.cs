using Members.PSW._01.Code.ScreenSystem;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Members.PSW._01.Code.PlayerSystem
{
    /// <summary>죽으면 씬을 다시 열어 적과 보스방을 처음으로 돌린다. 마지막으로 쉰 병에서 깨어날지는 다시 열린 씬이 확인한다.</summary>
    public static class PlayerRespawn
    {
        private static bool _isPending;
        private static Vector2 _deathPosition;

        public static void Begin(Vector2 deathPosition)
        {
            string scene = SceneManager.GetActiveScene().name;
            // Build Settings에 없는 테스트 씬은 다시 열 수 없어서 쓰러진 채로 둔다
            if (!Application.CanStreamedLevelBeLoaded(scene)) return;

            _isPending = true;
            _deathPosition = deathPosition;
            ScreenFader.LoadScene(scene);
        }

        /// <summary>죽어서 다시 열린 씬이면 한 번만 true</summary>
        public static bool TryConsume(out Vector2 deathPosition)
        {
            deathPosition = _deathPosition;
            bool isPending = _isPending;
            _isPending = false;
            return isPending;
        }
    }
}
