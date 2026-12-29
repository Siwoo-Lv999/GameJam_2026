using System.Collections.Generic;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    // Owned by CombatParticles so fragments can outlive the source enemy.
    internal sealed class CellFinisher
    {
        private sealed class Part
        {
            public Mesh mesh;
            public MeshRenderer renderer;
            public Material material;
            public Vector2 center, velocity;
            public float spin, start;
        }

        private sealed class Mark
        {
            public SpriteRenderer view;
            public Vector2 size;
            public float start, lifetime;
            public bool slash;
            public Color color;
        }

        private readonly Transform _root;
        private readonly Shader _shader;
        private readonly Sprite _spot, _blade;
        private readonly Texture2D _texture;
        private readonly Part[] _parts = new Part[24];
        private readonly Mark[] _marks = new Mark[64];
        private int _partIndex, _markIndex;
        private readonly List<Vector3> _points = new(128);
        private readonly List<Vector2> _uv = new(128);
        private readonly List<int> _indices = new(192);
        private readonly RaycastHit2D[] _hits = new RaycastHit2D[4];
        private readonly ContactFilter2D _terrain;

        internal CellFinisher(Transform root, Sprite spot)
        {
            _root = root;
            _spot = spot;
            _shader = Resources.Load<Shader>("CellRibbon");
            _terrain = new ContactFilter2D
            {
                useTriggers = false, useLayerMask = true,
                layerMask = ~LayerMask.GetMask("Player","Enemy","Ignore Raycast","UI")
            };
            const int w = 128, h = 16;
            _texture = new Texture2D(w,h,TextureFormat.RGBA32,false) { wrapMode = TextureWrapMode.Clamp };
            for (int x=0; x<w; x++)
            for (int y=0; y<h; y++)
            {
                float radius = 7f * (1f-Mathf.Abs((x+.5f)/64f-1f));
                float a = Mathf.Clamp01(radius-Mathf.Abs(y-7.5f)+.5f);
                _texture.SetPixel(x,y,new Color(1,1,1,a));
            }
            _texture.Apply(false,true);
            _blade = Sprite.Create(_texture,new Rect(0,0,w,h),Vector2.one*.5f,w,0,SpriteMeshType.FullRect);
        }

        private void MarkAt(Vector2 point, Vector2 axis, Vector2 size, Color color, int order, float life, bool slash)
        {
            var mark = _marks[_markIndex] ??= new Mark();
            _markIndex = (_markIndex+1)%_marks.Length;
            if (!mark.view)
            {
                mark.view = new GameObject("Cell accent").AddComponent<SpriteRenderer>();
                mark.view.transform.SetParent(_root,false);
            }
            mark.start = Time.time;
            mark.lifetime = life;
            mark.size = size;
            mark.color = color;
            mark.slash = slash;
            mark.view.enabled = true;
            mark.view.sortingOrder = order;
            mark.view.sprite = slash ? _blade : _spot;
            mark.view.transform.SetPositionAndRotation(point,Quaternion.Euler(0,0,Mathf.Atan2(axis.y,axis.x)*Mathf.Rad2Deg));
            DrawMark(mark,0);
        }

        private static void DrawMark(Mark mark, float t)
        {
            Color color = mark.color;
            Vector2 size = mark.size;
            if (mark.slash)
            {
                size.x *= 1+.32f*t;
                size.y *= 1-t;
                color.a *= 1-t*t;
            }
            else color.a *= Mathf.Clamp01((1-t)*2.3f);
            mark.view.transform.localScale = new Vector3(size.x,size.y,1);
            mark.view.color = color;
        }

        internal void Slash(SpriteRenderer source, Vector2 axis, Color tint, float power)
        {
            Vector2 center = source.bounds.center;
            float length = Mathf.Clamp(source.bounds.size.magnitude*1.25f,1.6f,4.6f) * (1+.15f*(power-1));
            MarkAt(center,axis,new Vector2(length,1.75f),tint,21,.115f,true);
            MarkAt(center,axis,new Vector2(length*.91f,.73f),Color.white,22,.095f,true);
        }

        internal void Stain(Vector2 center, Vector2 axis, Color tint)
        {
            Cast(Vector2.down,3.8f);
            if (Mathf.Abs(axis.x) > .55f) Cast(axis,2.4f);

            void Cast(Vector2 direction, float distance)
            {
                if (Physics2D.Raycast(center,direction,_terrain,_hits,distance) == 0) return;
                var surface = _hits[0];
                if (surface.fraction <= 0) return;
                Vector2 along = Vector2.Perpendicular(surface.normal);
                tint.a = .56f;
                for (int i=-1; i<=1; i++)
                {
                    Vector2 p = surface.point + along*(i*.48f) + surface.normal*.018f;
                    Vector2 size = i == 0 ? new Vector2(.89f,.145f) : new Vector2(.19f,.085f);
                    MarkAt(p,along,size,tint,2,1.5f,false);
                }
            }
        }

        internal void Cut(SpriteRenderer source, Vector2 axis, float power)
        {
            if (!_shader || !_shader.isSupported || !source.sprite) return;
            Sprite sprite = source.sprite;
            var vertices = sprite.vertices;
            var triangles = sprite.triangles;
            var uv = sprite.uv;
            Vector2 center = source.bounds.center;
            for (int i=0; i<vertices.Length; i++)
            {
                Vector2 p = vertices[i];
                if (source.flipX) p.x = -p.x;
                if (source.flipY) p.y = -p.y;
                vertices[i] = (Vector2)source.transform.TransformPoint(p)-center;
            }

            // Clip each triangle against both sides of the stroke, preserving atlas UVs.
            for (int side=-1; side<=1; side+=2)
            {
                Vector2 normal = Vector2.Perpendicular(axis)*side;
                _points.Clear();
                _uv.Clear();
                _indices.Clear();
                for (int i=0; i<triangles.Length; i+=3)
                {
                    int first = _points.Count;
                    int a = triangles[i+2];
                    for (int j=0; j<3; j++)
                    {
                        int b = triangles[i+j];
                        float da = Vector2.Dot(vertices[a],normal);
                        float db = Vector2.Dot(vertices[b],normal);
                        if ((da < 0) != (db < 0))
                        {
                            float f = da/(da-db);
                            _points.Add(Vector2.Lerp(vertices[a],vertices[b],f));
                            _uv.Add(Vector2.Lerp(uv[a],uv[b],f));
                        }
                        if (db >= 0)
                        {
                            _points.Add(vertices[b]);
                            _uv.Add(uv[b]);
                        }
                        a = b;
                    }
                    for (int j=first+2; j<_points.Count; j++)
                    {
                        _indices.Add(first);
                        _indices.Add(j-1);
                        _indices.Add(j);
                    }
                }
                if (_indices.Count == 0) continue;
                var part = _parts[_partIndex] ??= CreatePart();
                _partIndex = (_partIndex+1)%_parts.Length;
                part.mesh.Clear();
                part.mesh.SetVertices(_points);
                part.mesh.SetUVs(0,_uv);
                part.mesh.SetTriangles(_indices,0);
                part.material.mainTexture = sprite.texture;
                part.renderer.sortingLayerID = source.sortingLayerID;
                part.renderer.sortingOrder = source.sortingOrder+1;
                part.center = center;
                part.start = Time.time;
                part.velocity = axis*(1.55f*power) + normal*(2.4f+.55f*power) + Vector2.up*1.55f;
                part.spin = -side*(115+45*power);
                part.renderer.enabled = true;
                DrawPart(part,0);
            }
        }

        private Part CreatePart()
        {
            var obj = new GameObject("Cell fragment",typeof(MeshFilter),typeof(MeshRenderer));
            obj.transform.SetParent(_root,false);
            var part = new Part
            {
                mesh = new Mesh { name = "Cell slice" },
                renderer = obj.GetComponent<MeshRenderer>(),
                material = new Material(_shader)
            };
            obj.GetComponent<MeshFilter>().sharedMesh = part.mesh;
            part.renderer.sharedMaterial = part.material;
            return part;
        }

        private static void DrawPart(Part part, float age)
        {
            float fade = Mathf.SmoothStep(1,0,(age-.16f)/.29f);
            Vector2 pos = part.center + part.velocity*age + Vector2.down*(6.4f*age*age);
            var tr = part.renderer.transform;
            tr.SetPositionAndRotation(pos,Quaternion.Euler(0,0,part.spin*age));
            tr.localScale = Vector3.one*fade;
            part.material.color = new Color(1,1,1,fade);
        }

        internal void Tick()
        {
            foreach (var part in _parts)
            {
                if (part == null || !part.renderer.enabled) continue;
                float age = Time.time-part.start;
                if (age >= .45f) part.renderer.enabled = false;
                else DrawPart(part,age);
            }
            foreach (var mark in _marks)
            {
                if (mark == null || !mark.view.enabled) continue;
                float t = (Time.time-mark.start)/mark.lifetime;
                if (t >= 1) mark.view.enabled = false;
                else DrawMark(mark,t);
            }
        }

        internal void Dispose()
        {
            foreach (var part in _parts)
            {
                if (part == null) continue;
                Object.Destroy(part.material);
                Object.Destroy(part.mesh);
            }
            Object.Destroy(_blade);
            Object.Destroy(_texture);
        }
    }
}
