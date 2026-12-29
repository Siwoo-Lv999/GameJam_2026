using UnityEngine;

namespace Members.PSW._01.Code.PlayerSystem.Modules
{
    /// <summary>대시한 자리에 남는 물살 그림. 대시하는 동안 출발한 곳부터 몸까지 늘어나고, 끝나면 그 자리에서 흩어진다.</summary>
    public class PlayerDashTrail : MonoBehaviour
    {
        [Tooltip("앞쪽 growFrames장은 대시 중에, 나머지는 끝난 뒤에 쓴다. 피벗은 물살의 앞 끝이다")]
        [SerializeField] private Sprite[] frames;
        [SerializeField] private int growFrames = 3;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Material unlitMaterial;
        [Tooltip("그림이 원래 길이로 보이는 대시 거리")]
        [SerializeField] private float fullLength = 4.4f;
        [Tooltip("물살 앞 끝이 몸 중심에서 뒤로 떨어진 거리")]
        [SerializeField] private float backOffset = 0.25f;
        [Tooltip("대시 그림은 몸이 낮게 깔려서 물살도 그만큼 내린다")]
        [SerializeField] private float heightOffset = -0.28f;
        [Tooltip("출발한 곳보다 뒤로 더 늘어나는 길이")]
        [SerializeField] private float tailLength = 0.4f;
        [SerializeField] private float fadeFrameTime = 0.05f;

        private SpriteRenderer _renderer;
        private Vector2 _start;
        private float _direction;
        private float _dashTime;
        private float _age;
        private bool _isGrowing;

        // 플레이어를 따라 움직이지 않도록 밖에 만든다
        private void Awake()
        {
            _renderer = new GameObject("DashTrail").AddComponent<SpriteRenderer>();
            _renderer.sharedMaterial = unlitMaterial;
            _renderer.sortingLayerID = body.sortingLayerID;
            _renderer.sortingOrder = body.sortingOrder - 2;
            _renderer.enabled = false;
        }

        private void OnDestroy()
        {
            if (_renderer != null) Destroy(_renderer.gameObject);
        }

        public void Begin(float direction, float dashTime)
        {
            _start = transform.position;
            _direction = direction;
            _dashTime = dashTime;
            _age = 0f;
            _isGrowing = true;
            _renderer.enabled = false;
        }

        public void End()
        {
            if (!_isGrowing) return;

            _isGrowing = false;
            _age = 0f;
        }

        private void LateUpdate()
        {
            if (_isGrowing)
                Grow();
            else if (_renderer.enabled)
                Fade();
        }

        private void Grow()
        {
            _age += Time.deltaTime;
            Vector2 position = transform.position;
            float distance = (position.x - _start.x) * _direction;

            // 벽에 막혀 거의 못 갔으면 그리지 않는다
            _renderer.enabled = distance > 0.3f;
            if (!_renderer.enabled) return;

            float length = distance - backOffset + tailLength;
            _renderer.transform.position = position + new Vector2(-_direction * backOffset, heightOffset);
            _renderer.transform.localScale = new Vector3(_direction * length / fullLength, 1f, 1f);
            _renderer.sprite = frames[Mathf.Min((int)(_age / _dashTime * growFrames), growFrames - 1)];
        }

        private void Fade()
        {
            int frame = growFrames + (int)(_age / fadeFrameTime);
            _age += Time.deltaTime;

            if (frame < frames.Length)
                _renderer.sprite = frames[frame];
            else
                _renderer.enabled = false;
        }
    }
}
