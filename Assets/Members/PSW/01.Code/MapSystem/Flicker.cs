using UnityEngine;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>불꽃처럼 밑동을 두고 일렁이게 한다.</summary>
    public class Flicker : MonoBehaviour
    {
        [SerializeField] private float speed = 9f;
        [SerializeField] private float amount = 0.08f;

        private Vector3 _scale;
        private float _phase;

        private void Awake()
        {
            _scale = transform.localScale;
            _phase = transform.position.x;
        }

        private void Update()
        {
            float time = Time.time * speed + _phase;
            float wave = (Mathf.Sin(time) + Mathf.Sin(time * 1.7f) * 0.5f) * amount;
            transform.localScale = new Vector3(_scale.x * (1f - wave * 0.5f), _scale.y * (1f + wave), _scale.z);
        }
    }
}
