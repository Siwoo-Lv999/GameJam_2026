using _LumenLib.ModuleSystem;
using UnityEngine;

namespace Members.PSW._01.Code.PlayerSystem.Modules
{
    public class PlayerFlip : MonoModule
    {
        /// <summary>오른쪽 1, 왼쪽 -1</summary>
        public float FacingDir { get; private set; } = 1f;

        // 공격 중에는 이동 입력으로 돌아보지 않는다
        private bool _isLocked;

        public void Flip(float dir)
        {
            if (!_isLocked) ApplyFlip(dir);
        }

        /// <summary>dir 쪽을 보고 Unlock 전까지 고정한다. dir이 0이면 지금 방향으로 고정한다.</summary>
        public void LockFacing(float dir)
        {
            _isLocked = true;
            ApplyFlip(dir);
        }

        public void Unlock() => _isLocked = false;

        private void ApplyFlip(float dir)
        {
            if (Mathf.Abs(dir) < 0.01f) return;

            FacingDir = Mathf.Sign(dir);
            transform.localRotation = Quaternion.Euler(0f, dir < 0f ? 180f : 0f, 0f);
        }
    }
}
