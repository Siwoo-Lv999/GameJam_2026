using _LumenLib.ModuleSystem;
using UnityEngine;

namespace Members.PSW._01.Code.PlayerSystem.Modules
{
    /// <summary>죽으면 발을 축으로 뒤로 넘어가 바닥에 한 번 튕기고 색이 바랜다. Body에 붙인다.</summary>
    [RequireComponent(typeof(SpriteRenderer), typeof(Animator))]
    public class PlayerDeathEffect : MonoModule
    {
        [Tooltip("바닥에 누울 때까지의 시간")]
        [SerializeField] private float fallTime = 0.4f;
        [SerializeField] private float bounceTime = 0.2f;
        [Tooltip("바닥에 부딪힌 뒤 다시 들리는 각도")]
        [SerializeField] private float bounceAngle = 10f;
        [SerializeField] private Color deadColor = new(0.5f, 0.46f, 0.55f);

        private const float LyingAngle = 90f;

        private SpriteRenderer _renderer;
        private Vector3 _pivot;
        private Vector3 _startPosition;
        private Color _startColor;
        private float _age;
        private bool _isPlaying;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _renderer = GetComponent<SpriteRenderer>();

            // 뒤쪽 아래 모서리로 넘어져야 누운 몸이 바닥에 묻히지 않는다
            BoxCollider2D body = owner.GetComponent<BoxCollider2D>();
            Vector2 halfSize = body.size * 0.5f + Vector2.one * body.edgeRadius;
            _pivot = body.offset - halfSize;
        }

        public void Play()
        {
            // 넘어지는 동안 다른 동작이 재생되지 않게 지금 그림에서 멈춘다
            GetComponent<Animator>().enabled = false;
            _startPosition = transform.localPosition;
            _startColor = _renderer.color;
            _age = 0f;
            _isPlaying = true;
        }

        private void Update()
        {
            if (!_isPlaying) return;

            _age += Time.deltaTime;

            // 왼쪽을 볼 때는 부모가 뒤집혀 있어서 어느 쪽을 보든 뒤로 넘어간다
            Quaternion rotation = Quaternion.Euler(0f, 0f, GetAngle());
            transform.localRotation = rotation;
            transform.localPosition = _pivot + rotation * (_startPosition - _pivot);
            _renderer.color = Color.Lerp(_startColor, deadColor, _age / fallTime);

            _isPlaying = _age < fallTime + bounceTime;
        }

        private float GetAngle()
        {
            if (_age < fallTime)
            {
                float fall = _age / fallTime;
                return LyingAngle * fall * fall;
            }

            float bounce = Mathf.Clamp01((_age - fallTime) / bounceTime);
            return LyingAngle - bounceAngle * 4f * bounce * (1f - bounce);
        }
    }
}
