using _LumenLib.ModuleSystem;
using _LumenLib.PoolingSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tardigrade
{
    /// <summary>발밑에서 양쪽으로 충격파를 보낸다.</summary>
    public class StompModule : MonoModule
    {
        [SerializeField] private GroundWave wavePrefab;
        [Tooltip("몸 한가운데에서 이만큼 떨어진 곳에서 시작한다")]
        [SerializeField] private float startOffset = 1.8f;

        private TardigradeBodyModule _body;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _body = owner.GetModule<TardigradeBodyModule>();
        }

        public void Stomp()
        {
            Spawn(1f);
            Spawn(-1f);
        }

        private void Spawn(float direction)
        {
            Vector2 position = _body.Position + Vector2.right * (direction * startOffset);
            GroundWave wave = PoolManager.Spawn(wavePrefab, position, Quaternion.identity);
            wave.Play(direction, _body.MoveArea, _body.GroundMask, _body.TargetMask);
        }
    }
}
