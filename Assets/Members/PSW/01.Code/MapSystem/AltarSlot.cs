using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>재단 위의 받침 하나. 보스 하나를 잡으면 구슬이 올라온다.</summary>
    public class AltarSlot : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer orb;
        [SerializeField] private Light2D glow;
        [Tooltip("구슬이 이만큼 아래에서 떠오른다")]
        [SerializeField] private float riseDistance = 1.2f;
        [SerializeField] private float floatAmount = 0.06f;
        [SerializeField] private float floatSpeed = 2f;

        /// <summary>구슬이 끝까지 올라와 있는지</summary>
        public bool HasOrb { get; private set; }

        private Vector3 _restPosition;
        private float _glowIntensity;
        private float _floatOffset;

        public void Setup(Color color)
        {
            _restPosition = orb.transform.localPosition;
            _glowIntensity = glow.intensity;
            _floatOffset = transform.localPosition.x;
            orb.color = color;
            glow.color = color;
            Hide();
        }

        /// <summary>progress가 1이 되면 자리를 잡는다.</summary>
        public void Rise(float progress)
        {
            float eased = Mathf.SmoothStep(0f, 1f, progress);
            orb.gameObject.SetActive(true);
            orb.transform.localPosition = _restPosition + Vector3.down * (riseDistance * (1f - eased));
            orb.transform.localScale = Vector3.one * eased;
            glow.intensity = _glowIntensity * eased;
            HasOrb = progress >= 1f;
        }

        /// <summary>구슬이 받침을 떠나 point로 휘돌며 모인다.</summary>
        public void Gather(Vector2 point, float progress)
        {
            HasOrb = false;
            float eased = progress * progress;
            Vector2 start = transform.TransformPoint(_restPosition);
            Vector2 swirl = new Vector2(Mathf.Cos(progress * 9f + _floatOffset), Mathf.Sin(progress * 9f + _floatOffset));
            Vector2 position = Vector2.Lerp(start, point, eased) + swirl * (Mathf.Sin(progress * Mathf.PI) * 1.2f);
            orb.transform.position = new Vector3(position.x, position.y, transform.position.z);
        }

        public void Hide()
        {
            HasOrb = false;
            orb.gameObject.SetActive(false);
            orb.transform.localPosition = _restPosition;
        }

        private void Update()
        {
            if (HasOrb)
                orb.transform.localPosition = _restPosition
                    + Vector3.up * (Mathf.Sin(Time.time * floatSpeed + _floatOffset) * floatAmount);
        }
    }
}
