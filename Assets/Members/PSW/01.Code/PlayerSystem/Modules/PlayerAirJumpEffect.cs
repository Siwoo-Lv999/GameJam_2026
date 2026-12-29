using _LumenLib.ModuleSystem;
using UnityEngine;

namespace Members.PSW._01.Code.PlayerSystem.Modules
{
    /// <summary>이단 점프한 자리의 발밑에 물결 고리와 물방울이 터지는 그림을 남긴다.</summary>
    public class PlayerAirJumpEffect : MonoModule
    {
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float frameTime = 0.05f;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Material unlitMaterial;
        [Tooltip("몸 중심에서 발밑까지의 높이")]
        [SerializeField] private float footOffset = -0.55f;

        private PlayerMover _mover;
        private SpriteRenderer _renderer;
        private float _age;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            // 플레이어를 따라 움직이지 않도록 밖에 만든다
            _renderer = new GameObject("AirJumpEffect").AddComponent<SpriteRenderer>();
            _renderer.sharedMaterial = unlitMaterial;
            _renderer.sortingLayerID = body.sortingLayerID;
            _renderer.sortingOrder = body.sortingOrder - 1;
            _renderer.enabled = false;

            _mover = owner.GetModule<PlayerMover>();
            _mover.OnAirJumped += Show;
        }

        private void OnDestroy()
        {
            if (_mover != null) _mover.OnAirJumped -= Show;
            if (_renderer != null) Destroy(_renderer.gameObject);
        }

        private void Show()
        {
            _renderer.transform.position = Owner.transform.position + Vector3.up * footOffset;
            _renderer.sprite = frames[0];
            _renderer.enabled = true;
            _age = 0f;
        }

        private void LateUpdate()
        {
            if (!_renderer.enabled) return;

            int frame = (int)(_age / frameTime);
            _age += Time.deltaTime;

            if (frame < frames.Length)
                _renderer.sprite = frames[frame];
            else
                _renderer.enabled = false;
        }
    }
}
