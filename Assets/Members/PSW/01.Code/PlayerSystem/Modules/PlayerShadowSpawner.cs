using System;
using _LumenLib.ModuleSystem;
using UnityEngine;

namespace Members.PSW._01.Code.PlayerSystem.Modules
{
    /// <summary>죽은 자리에 그림자를 남기고, 그림자를 잡을 때까지 갈고리를 잠근다.</summary>
    public class PlayerShadowSpawner : MonoModule
    {
        [SerializeField] private PlayerShadow shadowPrefab;

        /// <summary>그림자를 잡아 갈고리를 되찾았을 때</summary>
        public event Action OnDefeated;

        private Vector2? _position;
        private GrappleHookModule _hook;

        /// <summary>씬이 시작될 때 position에 그림자를 놓는다. Start 전에 불러야 한다.</summary>
        public void SetShadow(Vector2 position) => _position = position;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _hook = owner.GetModule<GrappleHookModule>();
        }

        private void Start()
        {
            if (_position == null) return;

            PlayerShadow shadow = Instantiate(shadowPrefab, _position.Value, Quaternion.identity);
            shadow.Setup((PlayerController)Owner);
            shadow.OnDefeated += HandleDefeated;
            _hook.SetLocked(true);
        }

        private void HandleDefeated()
        {
            _hook.SetLocked(false);
            OnDefeated?.Invoke();
        }
    }
}
