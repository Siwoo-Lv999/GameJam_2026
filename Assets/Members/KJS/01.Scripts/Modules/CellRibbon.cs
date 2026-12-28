using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    // Two independent halves share the middle UV, so a split can open without stretching pixels across the gap.
    internal sealed class CellRibbon
    {
        const int Segments = 32;
        const int Count = (Segments + 2) * 2;
        readonly SpriteRenderer _source;
        readonly MeshRenderer _renderer;
        readonly Mesh _mesh;
        readonly Material _material;
        readonly Vector3[] _vertices = new Vector3[Count];
        readonly Vector2[] _uv = new Vector2[Count];
        Sprite _sprite;
        bool _flip, _shown;

        public CellRibbon(SpriteRenderer source)
        {
            _source = source;
            var shader = Resources.Load<Shader>("CellRibbon");
            if (!shader || !shader.isSupported) return;
            var child = new GameObject("Cell surface",typeof(MeshFilter),typeof(MeshRenderer));
            child.layer = source.gameObject.layer;
            child.transform.SetParent(source.transform,false);
            _renderer = child.GetComponent<MeshRenderer>();
            _renderer.enabled = false;
            _renderer.sortingLayerID = source.sortingLayerID;
            _renderer.sortingOrder = source.sortingOrder;
            _material = new Material(shader);
            _renderer.sharedMaterial = _material;
            _mesh = new Mesh { name = "Cell surface" };
            _mesh.MarkDynamic();
            _mesh.vertices = _vertices;
            var indices = new int[Segments*6];
            for (int i=0; i<Segments; i++)
            {
                int v = 2*(i + (i >= Segments/2 ? 1 : 0));
                int j = i*6;
                indices[j] = v; indices[j+1] = v+1; indices[j+2] = v+2;
                indices[j+3] = v+2; indices[j+4] = v+1; indices[j+5] = v+3;
            }
            _mesh.triangles = indices;
            child.GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        public void Draw(float phase, float frequency, float amplitude, float split = 0, bool cilia = false)
        {
            Sprite sprite = _source.sprite;
            if (!_renderer || !_source.enabled || !sprite || sprite.packed || _source.forceRenderingOff) return;
            bool flip = _source.flipX;
            bool refresh = sprite != _sprite || flip != _flip;
            Rect rect = sprite.rect;
            Vector2 pivot = sprite.pivot;
            float unit = 1f/sprite.pixelsPerUnit;
            var texture = sprite.texture;
            for (int i=0; i<Count/2; i++)
            {
                bool right = i > Segments/2;
                float u = (right ? i-1 : i)/(float)Segments;
                float s = flip ? 1-u : u;
                int j = i*2;
                if (refresh)
                {
                    float tx = (rect.x + Mathf.Lerp(.5f,rect.width-.5f,s))/texture.width;
                    _uv[j] = new Vector2(tx,(rect.yMin+.5f)/texture.height);
                    _uv[j+1] = new Vector2(tx,(rect.yMax-.5f)/texture.height);
                }
                float x = (rect.width*s-pivot.x)*(flip ? -1 : 1);
                float wave = Mathf.Sin(frequency*s-phase)*amplitude;
                float pinch = Mathf.Max(0,1-Mathf.Abs(u-.5f)*5)*split*.48f;
                x += (right ? 1 : -1)*rect.width*.105f*Mathf.SmoothStep(0,1,(split-.65f)/.35f);
                // Opposite edge motion keeps the face still during a ciliary beat.
                float bottom = rect.height*(wave+pinch)-pivot.y;
                float span = 1-2*pinch-(cilia ? 2*wave : 0);
                _vertices[j] = new Vector3(x,bottom,0)*unit;
                _vertices[j+1] = new Vector3(x,bottom + rect.height*span,0)*unit;
            }
            if (refresh)
            {
                _mesh.uv = _uv;
                _material.mainTexture = texture;
                _sprite = sprite;
                _flip = flip;
            }
            _mesh.vertices = _vertices;
            _mesh.RecalculateBounds();
            _material.color = _source.color;
            _source.forceRenderingOff = true;
            _shown = _renderer.enabled = true;
        }

        public void Hide()
        {
            if (!_shown) return;
            _shown = false;
            _source.forceRenderingOff = false;
            if (_renderer) _renderer.enabled = false;
        }

        public void Dispose()
        {
            if (_mesh) Object.Destroy(_mesh);
            if (_material) Object.Destroy(_material);
        }
    }
}
