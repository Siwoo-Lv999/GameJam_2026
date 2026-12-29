using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    // Scene-owned pool. Drops can outlive the enemy that emitted them.
    public sealed class CombatParticles : MonoBehaviour
    {
        private static CombatParticles _instance;
        public static CombatParticles Instance
        {
            get
            {
                if (!_instance) _instance = new GameObject("Cell impacts").AddComponent<CombatParticles>();
                return _instance;
            }
        }

        private struct Drop
        {
            public SpriteRenderer view;
            public Vector2 origin, travel;
            public float start, life, size;
            public bool ring, inward, straight;
        }

        private readonly Drop[] _pool = new Drop[144];
        private int _next;
        private CellFinisher _finisher;
        internal CellFinisher Finisher => _finisher ??= new CellFinisher(transform, _dot);
        private Sprite _dot, _ring;
        internal Sprite DotSprite => _dot;
        public Sprite RingSprite => _ring;

        public void MintTrail(Vector2 point) =>
            Emit(point, Vector2.up * .08f, new Color32(85,255,213,255), .112f, .15f, true);
        private Texture2D _texture;
        public Material Flash { get; private set; }

        private void Awake()
        {
            Shader shader = Resources.Load<Shader>("CellFlash");
            if (shader && shader.isSupported) Flash = new Material(shader);
            const int side = 64;
            _texture = new Texture2D(side * 2, side, TextureFormat.RGBA32, false);
            for (int y = 0; y < side; y++)
            for (int x = 0; x < side; x++)
            {
                Vector2 p = new Vector2(x - 31.5f, y - 31.5f);
                float a = Mathf.Atan2(p.y, p.x);
                float r = p.magnitude + 0.65f * Mathf.Sin(5*a) + 0.4f * Mathf.Cos(9*a);
                Color c = r > 25 ? new Color(.23f,.18f,.32f) : Color.white;
                c.a = Mathf.Clamp01(29 - r);
                _texture.SetPixel(x, y, c);
                _texture.SetPixel(x + side, y, new Color(1,1,1,Mathf.Clamp01(2.4f - Mathf.Abs(r - 27))));
            }
            _texture.Apply(false, true);
            _dot = Make(0);
            _ring = Make(side);
            Sprite Make(int left) => Sprite.Create(_texture, new Rect(left,0,side,side),
                Vector2.one * .5f, side, 0, SpriteMeshType.FullRect);
        }

        private void Emit(Vector2 origin, Vector2 travel, Color color, float size, float life,
            bool ring = false, bool inward = false, bool straight = false)
        {
            ref Drop d = ref _pool[_next];
            _next = (_next + 1) % _pool.Length;
            if (!d.view)
            {
                d.view = new GameObject("Drop").AddComponent<SpriteRenderer>();
                d.view.transform.SetParent(transform, false);
                d.view.sortingOrder = 18;
            }
            d.view.sprite = ring ? _ring : _dot;
            d.view.color = color;
            d.view.enabled = true;
            d.view.transform.rotation = Quaternion.Euler(0,0,Mathf.Atan2(travel.y,travel.x)*Mathf.Rad2Deg);
            d.origin = origin;
            d.travel = travel;
            d.start = Time.time;
            d.life = life;
            d.size = size;
            d.ring = ring;
            d.inward = inward;
            d.straight = straight;
            Draw(ref d, 0);
        }

        public void Splash(Vector2 point, Vector2 direction, Color tint, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = (i * 2.4f) + Time.time * 23f;
                Vector2 ray = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 travel = (direction * .66f + ray) * (.55f + i % 5 * .17f);
                Emit(point, travel, i % 4 == 0 ? Color.white : tint,
                    .09f + i % 4 * .044f, .22f + i % 5 * .035f, i % 5 == 0);
            }
        }

        public void Trace(Vector2 point, Vector2 travel, Color color, float size, bool ring = false) =>
            Emit(point, travel, color, size, .18f, ring, straight: true);

        public void Pulse(Vector2 point, Color color, float size) =>
            Emit(point, Vector2.zero, color, size, .22f, true);

        public void Ripple(Vector2 point, float size) =>
            Emit(point, Vector2.zero, new Color(.83f,1f,1f), size, .17f, true);

        public void Inhale(Vector2 mouth, float facing)
        {
            Vector2 offset = new Vector2(1.6f * facing, Mathf.Sin(Time.time * 43f) * .6f);
            Emit(mouth + offset, -offset, Color.cyan, .19f, .22f, true, true);
        }

        private void Update()
        {
            _finisher?.Tick();
            for (int i = 0; i < _pool.Length; i++)
            {
                ref Drop d = ref _pool[i];
                if (!d.view || !d.view.enabled) continue;
                float t = (Time.time - d.start) / d.life;
                if (t >= 1) d.view.enabled = false;
                else Draw(ref d, Mathf.Max(0,t));
            }
        }

        private static void Draw(ref Drop d, float t)
        {
            bool wave = d.travel == Vector2.zero;
            float ease = t * (2 - t);
            Vector2 pos = d.origin + d.travel * (d.inward ? t*t : ease);
            if (!wave && !d.inward && !d.straight) pos.y -= .52f * t*t;
            float width = d.size * (wave ? .15f + ease : 1f - t*t);
            d.view.transform.position = pos;
            d.view.transform.localScale = new Vector3(width * (d.ring ? 1 : 1.7f - ease*.7f),width,1);
            Color c = d.view.color;
            c.a = wave ? 1 - ease : Mathf.Clamp01((1 - t)*3);
            d.view.color = c;
        }

        private void OnDestroy()
        {
            _finisher?.Dispose();
            Destroy(_dot);
            Destroy(_ring);
            Destroy(_texture);
            if (Flash) Destroy(Flash);
        }
    }
}
