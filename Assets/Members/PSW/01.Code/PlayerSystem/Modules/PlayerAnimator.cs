using _LumenLib.AnimatorSystem;
using _LumenLib.ModuleSystem;
using UnityEngine;

namespace Members.PSW._01.Code.PlayerSystem.Modules
{
    [RequireComponent(typeof(Animator))]
    public class PlayerAnimator : MonoModule
    {
        [Tooltip("올라가는 동안 켠다. 켜져 있으면 걷기나 낙하 그림이 대기 그림으로 돌아가지 않는다")]
        [SerializeField] private AnimationHashSO risingHash;

        private Animator _animator;
        private SpriteRenderer _renderer;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _animator = GetComponent<Animator>();
            _renderer = GetComponent<SpriteRenderer>();
        }

        public void SetVisible(bool value) => _renderer.enabled = value;

        public void SetRising(bool value) => SetBool(risingHash, value);

        /// <summary>애니메이터의 bool 파라미터를 바꾼다. 해시가 없는 상태면 아무것도 하지 않는다.</summary>
        public void SetBool(AnimationHashSO hash, bool value)
        {
            if (hash != null)
                _animator.SetBool(hash.HashValue, value);
        }

        public void SetTrigger(AnimationHashSO hash)
        {
            if (hash != null)
                _animator.SetTrigger(hash.HashValue);
        }
    }
}
