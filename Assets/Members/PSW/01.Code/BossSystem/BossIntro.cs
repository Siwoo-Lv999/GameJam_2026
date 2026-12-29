using System.Collections.Generic;
using System.Linq;
using Members.PSW._01.Code.CombatSystem;
using Members.PSW._01.Code.PlayerSystem;
using Members.PSW._01.Code.PlayerSystem.Modules;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UIElements;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>
    /// 보스 등장 연출. 보스를 비추고 이름을 보여 준 뒤 플레이어에게 돌아온다. 순서와 시간은 타임라인에서 고친다.
    /// 연출 동안 플레이어는 움직이지 못하고 다치지 않으며, 보스는 싸우지 않고 기다린다.
    /// </summary>
    // 카메라가 움직이기 전에 비출 자리를 정한다
    [DefaultExecutionOrder(-10)]
    [RequireComponent(typeof(PlayableDirector))]
    public class BossIntro : MonoBehaviour
    {
        [SerializeField] private CinemachineCamera closeUpCamera;
        [Tooltip("보스의 몸 한가운데를 따라다닌다. 클로즈업 카메라가 이것을 비춘다")]
        [SerializeField] private Transform focus;
        [SerializeField] private TMP_Text nameText;

        [Header("Close up")]
        [Tooltip("보스 몸이 화면에 차는 여유. 1이면 화면에 꽉 찬다")]
        [SerializeField, Min(1f)] private float padding = 1.6f;
        [Tooltip("클로즈업 카메라 크기의 범위. 평소 카메라는 6")]
        [SerializeField] private Vector2 sizeRange = new(3f, 5f);
        [SerializeField, Min(0f)] private float zoomTime = 0.3f;

        [Header("Appear")]
        [Tooltip("보스가 나타날 때 화면이 흔들리는 세기와 시간")]
        [SerializeField] private float shakePower = 0.35f;
        [SerializeField] private float shakeTime = 0.5f;

        private readonly List<Renderer> _hidden = new();
        private PlayableDirector _director;
        private Boss _boss;
        private PlayerController _player;
        private PlayerHealthModule _playerHealth;
        private float _zoomVelocity;
        private bool _isPlaying;

        private void Awake() => _director = GetComponent<PlayableDirector>();

        /// <summary>막 만든 보스의 등장을 보여 준다. 보스를 만든 프레임에 불러야 한다.</summary>
        public void Play(Boss boss)
        {
            _boss = boss;
            _boss.Wait();
            nameText.text = boss.GetModule<IBossName>()?.BossName ?? string.Empty;

            HideBoss();
            LockPlayer();

            float z = _player != null ? _player.transform.position.z : 0f;
            focus.position = new Vector3(boss.transform.position.x, boss.transform.position.y, z);

            BindBrain();
            _isPlaying = true;
            _director.stopped += HandleStopped;
            _director.Play();
        }

        // 게임 카메라의 브레인은 씬에 있어서 프리팹에 미리 연결할 수 없다
        private void BindBrain()
        {
            Camera main = Camera.main;
            if (main == null || !main.TryGetComponent(out CinemachineBrain brain))
            {
                Debug.LogWarning("메인 카메라에 CinemachineBrain이 없어 보스를 클로즈업하지 못한다.", this);
                return;
            }

            foreach (TrackAsset track in ((TimelineAsset)_director.playableAsset).GetOutputTracks().OfType<CinemachineTrack>())
                _director.SetGenericBinding(track, brain);
        }

        private void LockPlayer()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null || !player.TryGetComponent(out _player)) return;

            _playerHealth = player.GetComponent<PlayerHealthModule>();
            _player.Input.SetDisable();
        }

        // 보스마다 그림을 켜고 끄는 방법이 달라서 enabled는 건드리지 않는다
        private void HideBoss()
        {
            foreach (Renderer body in _boss.GetComponentsInChildren<Renderer>(true))
            {
                if (body.forceRenderingOff) continue;
                body.forceRenderingOff = true;
                _hidden.Add(body);
            }
            ShowHealth(false);
        }

        private void ShowBoss()
        {
            foreach (Renderer body in _hidden)
                if (body != null) body.forceRenderingOff = false;
            _hidden.Clear();
        }

        private void ShowHealth(bool isShown)
        {
            foreach (UIDocument document in _boss.GetComponentsInChildren<UIDocument>(true))
                if (document.rootVisualElement != null)
                    document.rootVisualElement.style.display = isShown ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>타임라인의 BossAppear 신호가 부른다.</summary>
        public void Appear()
        {
            if (!_isPlaying) return;

            ShowBoss();
            if (_player != null) _player.GetModule<CameraShake>()?.Shake(Vector2.up, shakePower, shakeTime);
        }

        private void Update()
        {
            if (!_isPlaying || _boss == null) return;

            if (_playerHealth != null) _playerHealth.StartInvincible(0.1f);
            FollowBoss();
        }

        // 보스마다 몸집이 다르고 바닥으로 떨어지거나 헤엄쳐 가기도 해서 계속 맞춘다
        private void FollowBoss()
        {
            if (!TryGetBody(out Bounds body)) return;

            focus.position = new Vector3(body.center.x, body.center.y, focus.position.z);

            // 시간이 멈춘 프레임에 SmoothDamp를 부르면 값이 깨진다
            if (Time.deltaTime <= 0f) return;

            float aspect = Camera.main != null ? Camera.main.aspect : 16f / 9f;
            float size = Mathf.Max(body.extents.y, body.extents.x / aspect) * padding;
            LensSettings lens = closeUpCamera.Lens;
            lens.OrthographicSize = Mathf.SmoothDamp(lens.OrthographicSize, Mathf.Clamp(size, sizeRange.x, sizeRange.y),
                ref _zoomVelocity, zoomTime);
            closeUpCamera.Lens = lens;
        }

        private bool TryGetBody(out Bounds body)
        {
            body = default;
            bool isFound = false;

            foreach (Collider2D part in _boss.GetComponentsInChildren<Collider2D>())
            {
                // 모양이 아직 만들어지지 않은 콜라이더는 크기가 0이다
                if (!part.enabled || part.bounds.size == Vector3.zero) continue;

                if (isFound) body.Encapsulate(part.bounds);
                else body = part.bounds;
                isFound = true;
            }

            return isFound;
        }

        private void HandleStopped(PlayableDirector director)
        {
            Finish();
            Destroy(gameObject);
        }

        private void Finish()
        {
            if (!_isPlaying) return;
            _isPlaying = false;
            _director.stopped -= HandleStopped;
            // 연출 도중에 씬이 닫히는 중이면 되돌릴 것이 없다
            if (!gameObject.scene.isLoaded) return;

            // 죽은 뒤에는 입력을 켜지 않는다
            if (_player != null && _player.isActiveAndEnabled && (_playerHealth == null || !_playerHealth.IsDead)) _player.Input.SetEnable();
            if (_boss == null) return;

            ShowBoss();
            ShowHealth(true);
            _boss.StartFight();
        }

        private void OnDestroy() => _director.stopped -= HandleStopped;
    }
}
