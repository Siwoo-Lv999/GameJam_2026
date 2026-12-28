using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>
    /// 원본 파티클을 그대로 따라 그리되 크기와 색만 바꾼다.
    /// 원본보다 뒤에 크게 그리면 합쳐진 외곽선, 앞에 작게 그리면 속불이 된다.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class ParticleLayer : MonoBehaviour
    {
        [SerializeField] private ParticleSystem source;
        [SerializeField] private Color color = Color.black;
        [SerializeField] private float sizeScale = 1f;
        [Tooltip("크기에 더하는 값. 외곽선 두께의 2배")]
        [SerializeField] private float sizeOffset = 0.3f;
        [Tooltip("켜면 수명이 줄수록 작아진다")]
        [SerializeField] private bool shrinkWithAge;

        private ParticleSystem _layer;
        private ParticleSystem.Particle[] _particles;

        private void Awake()
        {
            _layer = GetComponent<ParticleSystem>();
            _particles = new ParticleSystem.Particle[source.main.maxParticles];
        }

        private void LateUpdate()
        {
            int count = source.GetParticles(_particles);

            for (int i = 0; i < count; i++)
            {
                float size = _particles[i].GetCurrentSize(source);

                // 거의 사라진 불꽃에 외곽선만 점처럼 남지 않게 한다
                float offset = Mathf.Min(sizeOffset, size);
                float age = shrinkWithAge ? _particles[i].remainingLifetime / _particles[i].startLifetime : 1f;

                _particles[i].startSize = (size * sizeScale + offset) * age;
                _particles[i].startColor = color;
            }

            _layer.SetParticles(_particles, count);
        }
    }
}
