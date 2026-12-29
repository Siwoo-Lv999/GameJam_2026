using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using Members.PSW._01.Code.PlayerSystem;
using Members.PSW._01.Code.PlayerSystem.Modules;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tupan
{
    /// <summary>플레이어의 이동 방향을 잠시 뒤집고, 그동안 머리 위에 표시를 띄운다.</summary>
    public class ReverseModule : MonoModule, IBodyMark
    {
        [SerializeField] private SpriteRenderer mark;
        [SerializeField] private float markHeight = 1.7f;

        public Renderer Mark => mark;

        private PlayerMover _mover;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            mark.enabled = false;
        }

        public void Apply(HealthModule target, float duration)
        {
            if (!target.TryGetComponent(out PlayerController player)) return;

            _mover = player.GetModule<PlayerMover>();
            _mover.ReverseMove(duration);
            BossSfx.Play(BossSound.ViReverseOn);
        }

        public void Clear()
        {
            if (_mover != null)
                _mover.ReverseMove(0f);
        }

        // 보스의 자식이지만 플레이어를 따라다닌다
        private void LateUpdate()
        {
            bool wasReversed = mark.enabled;
            mark.enabled = _mover != null && _mover.IsMoveReversed;
            if (wasReversed && !mark.enabled) BossSfx.Play(BossSound.ViReverseOff);
            if (!mark.enabled) return;

            mark.transform.SetPositionAndRotation(_mover.transform.position + Vector3.up * markHeight, Quaternion.identity);
            mark.transform.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 9f) * 0.1f);
        }
    }
}
