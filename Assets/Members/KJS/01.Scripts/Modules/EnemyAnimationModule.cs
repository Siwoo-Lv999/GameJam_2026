using _LumenLib.AnimatorSystem;
using _LumenLib.ModuleSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    // StateSO에 animHash가 있는 상태에서만 재생하고, 없는 상태에서는 원래 그림을 보여 준다.
    public class EnemyAnimationModule : MonoModule
    {
        [SerializeField] private Animator animator;

        private SpriteRenderer _visual;
        private Sprite _still;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _still = ((Enemy)owner).Info.enemySprite;
            _visual = animator.GetComponent<SpriteRenderer>();
        }

        public void Play(AnimationHashSO state)
        {
            _visual.sprite = _still;
            animator.enabled = state != null;
            if (state != null) animator.Play(state.HashValue, 0, 0f);
        }
    }
}
