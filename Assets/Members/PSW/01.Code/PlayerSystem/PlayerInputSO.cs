using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Members.PSW._01.Code.PlayerSystem
{
    [CreateAssetMenu(fileName = "Player input", menuName = "SO/Player/Input", order = 0)]
    public class PlayerInputSO : ScriptableObject
    {
        public event Action<Vector2> OnMove;
        public event Action OnJump;
        public event Action OnAttack;
        public event Action OnDash;
        public event Action OnInteract;
        /// <summary>누르면 true, 떼면 false</summary>
        public event Action<bool> OnGrapple;

        [SerializeField] private InputActionAsset inputActions;
        [Tooltip("원본 에셋은 그대로 두고 여기서만 갈고리 키를 바꾼다. 비우면 원본 키를 쓴다")]
        [SerializeField] private string grappleBinding = "<Mouse>/rightButton";
        [Tooltip("휴식 지점에서 쉬고 나오는 키")]
        [SerializeField] private string interactBinding = "<Keyboard>/f";

        public Vector2 MoveInput { get; private set; }
        public Vector2 PointerPosition => Pointer.current != null ? Pointer.current.position.ReadValue() : Vector2.zero;
        public bool IsEnabled => _playerMap != null && _playerMap.enabled;

        private InputActionAsset _runtimeActions;
        private InputActionMap _playerMap;

        public void SetEnable()
        {
            if (_runtimeActions == null) Initialize();
            _playerMap?.Enable();
        }

        // 누르고 있던 입력은 비활성화될 때 canceled가 호출되어 이동 0, 그래플 해제로 정리된다
        public void SetDisable()
        {
            _playerMap?.Disable();
        }

        private void Initialize()
        {
            if (inputActions == null)
            {
                Debug.LogError($"{name}: Input Actions가 비어 있습니다.", this);
                return;
            }

            // 원본을 같이 쓰는 PlayerInput 컴포넌트까지 켜지고 꺼지지 않도록 복제해서 쓴다
            _runtimeActions = Instantiate(inputActions);
            _playerMap = _runtimeActions.FindActionMap("Player", true);

            InputAction move = _playerMap.FindAction("Move", true);
            move.performed += HandleMove;
            move.canceled += HandleMove;

            _playerMap.FindAction("Jump", true).performed += HandleJump;
            _playerMap.FindAction("Attack", true).performed += HandleAttack;
            // 왼쪽 Shift. 원본 에셋에는 Sprint라는 이름으로 들어 있다
            _playerMap.FindAction("Sprint", true).performed += HandleDash;

            InputAction grapple = _playerMap.FindAction("Grapple", true);
            if (!string.IsNullOrEmpty(grappleBinding))
                grapple.ApplyBindingOverride(0, grappleBinding);
            grapple.performed += HandleGrapple;
            grapple.canceled += HandleGrapple;

            // 원본의 Interact는 길게 눌러야 해서 쓰지 않는다
            _playerMap.AddAction("Rest", InputActionType.Button, interactBinding).performed += HandleInteract;
        }

        private void OnDisable()
        {
            SetDisable();
            _playerMap = null;

            if (_runtimeActions == null) return;
            if (Application.isPlaying) Destroy(_runtimeActions);
            else DestroyImmediate(_runtimeActions);
            _runtimeActions = null;
        }

        private void HandleMove(InputAction.CallbackContext context)
        {
            MoveInput = context.ReadValue<Vector2>();
            OnMove?.Invoke(MoveInput);
        }

        private void HandleJump(InputAction.CallbackContext context) => OnJump?.Invoke();

        private void HandleAttack(InputAction.CallbackContext context) => OnAttack?.Invoke();

        private void HandleDash(InputAction.CallbackContext context) => OnDash?.Invoke();

        private void HandleInteract(InputAction.CallbackContext context) => OnInteract?.Invoke();

        private void HandleGrapple(InputAction.CallbackContext context) => OnGrapple?.Invoke(context.performed);
    }
}
