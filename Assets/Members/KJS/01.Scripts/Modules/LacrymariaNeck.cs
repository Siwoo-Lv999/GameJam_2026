using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    // The collision sweep stays straight. Only the harmless anticipation and recovery curl up.
    public sealed class LacrymariaNeck : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private Sprite body, shaft, face;
        [SerializeField] private SpriteRenderer guide;
        private readonly SpriteRenderer[] _links = new SpriteRenderer[12];
        private SpriteRenderer _head;
        private Sprite _rest;
        private Vector2 _origin, _axis;
        private float _start, _windup, _width, _length, _maxLength, _nextDrop;
        private bool _active, _aiming, _returning;
        private static readonly Color Coral = new Color32(255, 103, 109, 255);

        public Vector2 Anchor => (Vector2)visual.transform.position + Vector2.up * 1.17f;

        private void Start()
        {
            for (int i = 0; i < _links.Length; i++)
                _links[i] = Part("Neck link", shaft, 1);
            _head = Part("Strike face", face, 2);
        }

        private SpriteRenderer Part(string label, Sprite sprite, int order)
        {
            var part = new GameObject(label).AddComponent<SpriteRenderer>();
            part.transform.SetParent(transform, false);
            part.sharedMaterial = visual.sharedMaterial;
            part.sortingLayerID = visual.sortingLayerID;
            part.sortingOrder = visual.sortingOrder + order;
            part.sprite = sprite;
            part.enabled = false;
            return part;
        }

        public void Aim(Vector2 origin, Vector2 axis, float windup, float width)
        {
            _origin = origin;
            _axis = axis;
            _windup = Mathf.Max(.001f, windup);
            _width = width;
            _start = Time.time;
            _active = _aiming = true;
            _returning = false;
            _length = _maxLength = 0;
            _rest = visual.sprite;
            visual.sprite = body;
        }

        public void Strike(float length, bool returning, bool hit)
        {
            var fx = CombatParticles.Instance;
            if (_aiming)
            {
                _aiming = false;
                guide.enabled = false;
                fx.Ripple(_origin, 1.05f);
                fx.Splash(_origin, -_axis, Coral, 5);
                _nextDrop = Time.time + .045f;
            }
            _length = length;
            _maxLength = Mathf.Max(length, _maxLength);
            Vector2 tip = _origin + _axis * length;
            if (returning && !_returning)
            {
                fx.Ripple(tip, hit ? 1.65f : .75f);
                fx.Splash(tip, hit ? _axis : -_axis, Coral, hit ? 9 : 4);
            }
            else if (!returning && Time.time >= _nextDrop)
            {
                fx.Splash(tip, -_axis, Coral, 2);
                _nextDrop = Time.time + .065f;
            }
            _returning = returning;
        }

        private void LateUpdate()
        {
            if (!_active) return;
            float charge = Mathf.Clamp01((Time.time - _start) / _windup);
            float side = visual.flipX ? 1 : -1;
            Vector2 up = Vector2.up;
            Vector2 forward = Vector2.right * side;
            Vector2 start = _origin;
            Vector2 tip = start + _axis * _length;
            Vector2 c1 = Vector2.Lerp(start, tip, .33f);
            Vector2 c2 = Vector2.Lerp(start, tip, .67f);
            float puff = 1;
            float curl = 0;
            if (_aiming)
            {
                float squeeze = Mathf.SmoothStep(0, 1, charge);
                float shake = Mathf.Sin(Mathf.Floor(Time.time * 18) * 2.4f) * .045f * charge;
                guide.color = new Color(1,.24f,.22f,.32f + charge * .4f + .18f * Mathf.Cos(19*charge));
                tip = start + forward * (1.18f - squeeze * .72f) + up * (.64f - squeeze * .36f + shake);
                c1 = start + up * (1.14f - squeeze * .32f) - forward * squeeze * .34f;
                c2 = tip + up * .4f - forward * .28f;
                puff += squeeze * .22f;
                curl = 1;
            }
            else if (_returning)
            {
                float t = 1 - _length / Mathf.Max(.001f, _maxLength);
                curl = Mathf.SmoothStep(0,1,Mathf.InverseLerp(0, Mathf.Min(2,_maxLength), Mathf.Min(2,_maxLength)-_length));
                Vector2 bend = Vector2.Perpendicular(_axis) * (Mathf.Sin(t*Mathf.PI) * .32f * side);
                tip = Vector2.Lerp(tip, start + forward*1.18f + up*.64f, curl);
                c1 = Vector2.Lerp(c1 + bend, start + up*1.14f, curl);
                c2 = Vector2.Lerp(c2 - bend, tip + up*.4f - forward*.28f, curl);
                puff += .14f * Mathf.Sin(t * Mathf.PI);
            }
            else
            {
                // Small wave inside the hit box, without displacing the attacking tip.
                Vector2 wave = Vector2.Perpendicular(_axis) * (.045f * Mathf.Sin(_length * 3));
                c1 += wave;
                c2 -= wave;
            }

            Vector2 prev = start;
            float width = _width * Mathf.Lerp(1, .72f, curl) * puff;
            for (int i = 0; i < _links.Length; i++)
            {
                float t = (i + 1f) / _links.Length;
                float u = 1 - t;
                Vector2 next = u*u*u*start + 3*u*u*t*c1 + 3*u*t*t*c2 + t*t*t*tip;
                Vector2 delta = next - prev;
                var link = _links[i];
                link.enabled = true;
                link.color = visual.color;
                float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
                link.transform.SetPositionAndRotation((prev + next)*.5f, Quaternion.Euler(0,0,angle));
                link.transform.localScale = new Vector3((delta.magnitude + .045f) / shaft.bounds.size.x,
                    width * 146f / 105f, 1);
                prev = next;
            }
            _head.enabled = true;
            _head.color = visual.color;
            Vector2 tangent = tip - c2;
            float tilt = Mathf.Atan2(tangent.y * side, tangent.x * side) * Mathf.Rad2Deg;
            _head.flipX = side < 0;
            _head.transform.SetPositionAndRotation(tip, Quaternion.Euler(0,0,Mathf.Clamp(tilt,-68,68)));
            _head.transform.localScale = Vector3.one * (width * 146f / 105f);
        }

        public void Hide()
        {
            if (!_active) return;
            _active = false;
            if (visual && visual.sprite == body) visual.sprite = _rest;
            if (guide) guide.enabled = false;
            if (_head) _head.enabled = false;
            foreach (var link in _links) if (link) link.enabled = false;
        }

        private void OnDisable() => Hide();
    }
}
