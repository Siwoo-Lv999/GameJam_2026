using UnityEngine;

namespace Members.PSW._01.Code.TitleSystem
{
    /// <summary>일정 시간마다 화면 왼쪽 밖에서 오른쪽 밖으로 걸어간다. 겉모습만 있고 조작이나 물리는 없다.</summary>
    public class TitleWalker : MonoBehaviour
    {
        [SerializeField] private float speed = 3f;
        [Tooltip("걷기 애니메이션 배속. 게임보다 천천히 걸으므로 발이 미끄러지지 않게 늦춘다")]
        [SerializeField] private float animationSpeed = 0.5f;
        [Tooltip("시작하고 처음 나타날 때까지의 시간")]
        [SerializeField] private float firstDelay = 1.5f;
        [Tooltip("오른쪽으로 사라진 뒤 다시 나타날 때까지의 시간")]
        [SerializeField] private float interval = 6f;
        [Tooltip("화면 밖으로 더 나가는 거리. 따라다니는 조명 반지름보다 커야 불빛이 갑자기 켜지지 않는다")]
        [SerializeField] private float margin = 4.5f;

        private Camera _camera;
        private float _waitTime;
        private bool _isWalking;

        // 화면 비율이 바뀌어도 항상 화면 밖에서 시작하고 끝난다
        private float EdgeDistance => _camera.orthographicSize * _camera.aspect + margin;

        private void Start()
        {
            _camera = Camera.main;
            _waitTime = firstDelay;
            GetComponentInChildren<Animator>().speed = animationSpeed;
            MoveTo(_camera.transform.position.x - EdgeDistance);
        }

        private void Update()
        {
            if (!_isWalking)
            {
                _waitTime -= Time.deltaTime;
                if (_waitTime > 0f) return;

                _isWalking = true;
                MoveTo(_camera.transform.position.x - EdgeDistance);
            }

            MoveTo(transform.position.x + speed * Time.deltaTime);
            if (transform.position.x < _camera.transform.position.x + EdgeDistance) return;

            _isWalking = false;
            _waitTime = interval;
        }

        private void MoveTo(float x)
        {
            Vector3 position = transform.position;
            position.x = x;
            transform.position = position;
        }
    }
}
