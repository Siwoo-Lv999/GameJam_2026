using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Members.PSW._01.Code.PlayerSystem;
using Members.PSW._01.Code.PlayerSystem.States;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UIElements;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>
    /// 포탈을 쓰면 맵 화면을 열고, 들른 적 있는 다른 포탈을 마우스로 클릭하면 그 포탈로 플레이어를 옮긴다.
    /// 고르는 동안 플레이어는 포탈 속에 들어가 있어서 보이지 않고 맞지도 않는다.
    /// 그냥 맵을 볼 때도 들른 적 있는 포탈을 표시한다.
    /// </summary>
    [RequireComponent(typeof(MapScreen))]
    public class PortalScreen : MonoBehaviour
    {
        private const string HiddenClass = "hidden";
        private const string HereClass = "portal--here";

        [SerializeField] private MapGenerator generator;
        [Tooltip("빛에 휩싸이는 시간과 빛이 걷히는 시간 (초)")]
        [SerializeField] private float fadeInTime = 0.35f;
        [SerializeField] private float fadeOutTime = 0.6f;

        private readonly Dictionary<QuantumPortal, VisualElement> _icons = new();
        private MapScreen _map;
        private VisualElement _layer;
        private VisualElement _playerIcon;
        private VisualElement _guide;
        private VisualElement _empty;
        private VisualElement _flash;
        private PlayerController _player;
        private QuantumPortal _from;
        private float _footOffset;
        private bool _isTraveling;

        private bool IsChoosing => _from != null && !_isTraveling;

        private void Start()
        {
            _map = GetComponent<MapScreen>();
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            _layer = root.Q("portals");
            _playerIcon = root.Q("player");
            _guide = root.Q("portal-guide");
            _empty = root.Q("portal-empty");
            _flash = root.Q("flash");

            foreach (QuantumPortal portal in generator.Portals)
            {
                _icons[portal] = CreateIcon(portal);
                portal.OnUsed += Begin;
            }
            ShowChoosing(false);
            _map.OnClosed += HandleMapClosed;
        }

        private VisualElement CreateIcon(QuantumPortal portal)
        {
            VisualElement icon = new() { pickingMode = PickingMode.Ignore };
            icon.AddToClassList("portal");
            VisualElement body = new() { pickingMode = PickingMode.Ignore };
            body.AddToClassList("portal__body");
            body.style.unityBackgroundImageTintColor = Color.Lerp(portal.Color, Color.white, 0.25f);
            icon.Add(body);
            icon.RegisterCallback<ClickEvent>(_ => HandleClicked(portal));
            _layer.Add(icon);
            return icon;
        }

        private void Begin(QuantumPortal portal, PlayerController player)
        {
            if (_from != null) return;

            _from = portal;
            _player = player;
            // 포탈에 들어가면 콜라이더가 물리에서 빠져 발 높이를 잴 수 없다
            _footOffset = player.transform.position.y - player.GetComponent<Collider2D>().bounds.min.y;
            _player.ChangeState(PlayerState.Rest);
            _player.Input.OnInteract += Leave;

            ShowChoosing(true);
            _map.Open();
        }

        // 맵을 켠 채 포탈방에 처음 들어가도 바로 나타난다
        private void LateUpdate()
        {
            if (!MapScreen.IsOpen) return;

            foreach (KeyValuePair<QuantumPortal, VisualElement> pair in _icons)
            {
                pair.Value.EnableInClassList(HiddenClass, !pair.Key.IsVisited);
                _map.Place(pair.Value, pair.Key.transform.position);
            }
        }

        private bool IsTarget(QuantumPortal portal) => portal.IsVisited && portal != _from;

        private void HandleClicked(QuantumPortal portal)
        {
            if (IsChoosing && IsTarget(portal)) StartCoroutine(Travel(portal));
        }

        // 옮기지 않고 포탈에서 나온다
        private void Leave()
        {
            if (IsChoosing) _map.Close();
        }

        private void HandleMapClosed()
        {
            // 씬이 닫힐 때는 플레이어가 먼저 사라졌을 수 있다
            if (IsChoosing && _player != null) Finish();
            ShowChoosing(false);
        }

        private IEnumerator Travel(QuantumPortal target)
        {
            _isTraveling = true;
            _map.Close();
            _flash.style.backgroundColor = Color.Lerp(target.Color, Color.white, 0.6f);
            yield return Fade(0f, 1f, fadeInTime);

            Vector3 before = _player.transform.position;
            Vector2 floor = target.transform.position;
            Vector3 position = new(floor.x, floor.y + _footOffset, before.z);
            _player.transform.position = position;
            // 카메라가 맵을 가로질러 날아가지 않고 바로 따라오게 한다
            CinemachineCore.OnTargetObjectWarped(_player.transform, position - before);
            yield return null;

            Finish();
            yield return Fade(1f, 0f, fadeOutTime);
        }

        private void Finish()
        {
            _player.Input.OnInteract -= Leave;
            _player.ChangeState(PlayerState.Idle);
            _player = null;
            _from = null;
            _isTraveling = false;
        }

        private IEnumerator Fade(float from, float to, float duration)
        {
            _flash.RemoveFromClassList(HiddenClass);
            for (float time = 0f; time < duration; time += Time.unscaledDeltaTime)
            {
                _flash.style.opacity = Mathf.Lerp(from, to, time / duration);
                yield return null;
            }
            _flash.style.opacity = to;
            _flash.EnableInClassList(HiddenClass, to <= 0f);
        }

        // 갈 곳을 고를 때는 플레이어 대신 지금 있는 포탈과 안내를 보여 준다
        private void ShowChoosing(bool value)
        {
            _playerIcon.EnableInClassList(HiddenClass, value);
            bool hasTarget = generator.Portals.Any(IsTarget);
            _guide.EnableInClassList(HiddenClass, !value || !hasTarget);
            _empty.EnableInClassList(HiddenClass, !value || hasTarget);
            foreach (KeyValuePair<QuantumPortal, VisualElement> pair in _icons)
            {
                pair.Value.EnableInClassList(HereClass, value && pair.Key == _from);
                // 갈 수 있는 포탈만 마우스에 반응한다
                pair.Value.pickingMode = value && IsTarget(pair.Key) ? PickingMode.Position : PickingMode.Ignore;
            }
        }

        private void OnDestroy()
        {
            if (_player != null) _player.Input.OnInteract -= Leave;
        }
    }
}
