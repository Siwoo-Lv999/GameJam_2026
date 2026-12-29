using _LumenLib.PoolingSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>보스가 죽으며 튀는 살점들. 보스가 사라진 뒤에도 남아서 다 튀고 나면 풀로 돌아간다.</summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class BossBurst : PoolingObject
    {
        private ParticleSystem _particles;
        private float _endTime;

        private void Awake() => _particles = GetComponent<ParticleSystem>();

        public override void Init()
        {
            _endTime = float.PositiveInfinity;
            _particles.Clear();
            _particles.Play();
        }

        /// <summary>크기와 수명은 파티클 시스템의 값을 따른다.</summary>
        public void Emit(Vector2 position, Vector2 velocity, Color color)
        {
            ParticleSystem.EmitParams emit = new() { position = position, velocity = velocity, startColor = color };
            _particles.Emit(emit, 1);
        }

        /// <summary>더 튀길 것이 없다. 이미 튄 살점이 사라지면 돌아간다.</summary>
        public void Finish() => _endTime = Time.time + _particles.main.startLifetime.constantMax;

        private void Update()
        {
            if (Time.time >= _endTime) ReturnToPool();
        }
    }
}
