using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    // Layer the pose on the current animator/curl pose, never on the physics root.
    internal sealed class CellMotion
    {
        readonly Enemy _enemy;
        readonly EnemyMovementModule _move;
        readonly SpriteRenderer _view;
        readonly Transform _body;
        readonly string _kind;
        readonly Color _tint;
        readonly CellRibbon _ribbon;
        readonly SpriteRenderer[] _echo;
        readonly Vector3[] _points;
        readonly float[] _times;
        int _index;
        Vector3 _scale, _position;
        Quaternion _rotation;
        Vector2 _dir;
        bool _posed, _flight, _dash, _splitDone;
        float _at = -10, _trailAt, _turn, _splitDuration;

        internal static CellMotion Create(Enemy enemy, SpriteRenderer view, EnemyMovementModule move, Color tint)
        {
            return enemy.Info.name switch
            {
                "Euglena" => new CellMotion(enemy, view, move, new Color32(124,255,91,255)),
                "Diatom" or "Chlorella" or "Radiolarian" or "Tardigrade" or "Foraminifera" or
                "Ameba" or "Volvox" or "Nematode" or "Paramecium" or "Planarian" or
                "PlanarianHalf" or "Didinium" => new CellMotion(enemy, view, move, tint),
                _ => null
            };
        }

        CellMotion(Enemy enemy, SpriteRenderer view, EnemyMovementModule move, Color tint)
        {
            _enemy = enemy;
            _kind = enemy.Info.name;
            _view = view;
            _body = view.transform;
            _move = move;
            _tint = tint;
            if (_kind is "Nematode" or "Planarian" or "PlanarianHalf" or "Paramecium")
                _ribbon = new CellRibbon(view);
            if (_kind is "Euglena" or "Didinium")
            {
                _echo = new SpriteRenderer[3];
                _points = new Vector3[3];
                _times = new float[3];
                for (int i = 0; i < _echo.Length; i++)
                {
                    var ghost = new GameObject("Dash echo").AddComponent<SpriteRenderer>();
                    ghost.transform.SetParent(_body.parent, false);
                    ghost.sharedMaterial = view.sharedMaterial;
                    ghost.sortingLayerID = view.sortingLayerID;
                    ghost.sortingOrder = view.sortingOrder - 1;
                    ghost.enabled = false;
                    _echo[i] = ghost;
                    _times[i] = -10;
                }
            }
        }

        Vector2 Center => _view.bounds.center;
        Vector2 Foot => new Vector2(Center.x, _view.bounds.min.y);

        public void Restore()
        {
            if (!_view) return;
            if (_echo != null) foreach (var g in _echo) if (g) g.enabled = false;
            _ribbon?.Hide();
            if (!_posed) return;
            _body.localScale = _scale;
            _body.localPosition = _position;
            _body.localRotation = _rotation;
            _posed = false;
        }

        void Pose(float x, float y, float tilt, Vector2 offset)
        {
            _scale = _body.localScale;
            _position = _body.localPosition;
            _rotation = _body.localRotation;
            _posed = true;
            _body.localScale = Vector3.Scale(_scale, new Vector3(x,y,1));
            _body.localRotation *= Quaternion.Euler(0,0,tilt);
            _body.position += (Vector3)offset;
        }

        public void Leap(Vector2 direction)
        {
            _dir = direction;
            _flight = true;
            _at = Time.time;
            CombatParticles.Instance.Splash(Foot, -direction, _tint, 6);
        }

        public void Contact(Vector2 target)
        {
            _dir = (target - Center).normalized;
            _at = Time.time;
            Vector2 p = Center + _dir * _view.bounds.extents.x * .8f;
            CombatParticles.Instance.Splash(p, _dir, _tint, 6);
            if (_kind == "Paramecium") CombatParticles.Instance.Ripple(p, 1.6f);
        }

        public void Spit(float facing)
        {
            _dir = Vector2.right*facing;
            _at = Time.time;
        }

        public void Strike(Vector2 foot)
        {
            _at = Time.time;
            _dir = Vector2.zero;
            CombatParticles.Instance.Splash(foot,Vector2.up,_tint,_kind == "Tardigrade" ? 14 : 8);
        }

        public void Fire(Vector2 direction)
        {
            _dir = direction;
            _at = Time.time;
            if (_kind == "Radiolarian")
            {
                CombatParticles.Instance.Pulse(Center,_tint,2.3f);
                CombatParticles.Instance.Splash(Center,Vector2.zero,_tint,10);
                return;
            }
            Vector2 muzzle = Center + direction * _view.bounds.extents.x;
            CombatParticles.Instance.Splash(muzzle, direction, _tint, 8);
            CombatParticles.Instance.Ripple(muzzle, .95f);
        }

        public void Dash(Vector2 direction)
        {
            _dash = true;
            _dir = direction;
            _turn = _trailAt = 0;
            CombatParticles.Instance.Splash(Center, -direction, _tint, 7);
        }

        public void Aim(Vector2 direction) => _dir = direction;

        public void Brake(bool last, float interval)
        {
            _dash = false;
            _turn = last ? 0 : interval;
            _at = Time.time;
            if (_kind == "Diatom") CombatParticles.Instance.Pulse(Center+_dir*.5f,_tint,1.65f);
            bool slam = last && _kind == "Didinium";
            CombatParticles.Instance.Splash(Center, _dir, _tint, slam ? 14 : 5);
            if (slam) CombatParticles.Instance.Ripple(Center, 2.7f);
        }

        void Echoes()
        {
            if (_echo == null) return;
            if (_dash && Time.time >= _trailAt)
            {
                _trailAt = Time.time + .041f;
                var g = _echo[_index];
                g.sprite = _view.sprite;
                g.flipX = _view.flipX;
                g.transform.localRotation = _body.localRotation;
                g.transform.localScale = _body.localScale;
                _points[_index] = _body.position;
                _times[_index] = Time.time;
                _index = (_index + 1) % _echo.Length;
            }
            for (int i = 0; i < _echo.Length; i++)
            {
                float fade = 1 - (Time.time - _times[i]) / .125f;
                if (fade <= 0) continue;
                var g = _echo[i];
                g.enabled = true;
                g.transform.position = _points[i];
                g.color = new Color(_tint.r,_tint.g,_tint.b,.53f * fade);
            }
        }

        public void Animate()
        {
            if (_enemy.CurrentState != EnemyStateType.Attack) _dash = false;
            if (_enemy.CurrentState == EnemyStateType.Stun) { _turn = 0; return; }
            float t = Time.time + _enemy.GetInstanceID() % 71 * .11f;
            float age = Time.time - _at;
            float kick = Mathf.Max(0,1-age/.26f) * Mathf.Cos(age*23);
            float hop = Mathf.Sin(Mathf.Clamp01(age/.23f)*Mathf.PI);
            switch (_kind)
            {
                case "Ameba":
                    if (_flight && (_move.HasLanded || age > 2))
                    {
                        _flight = false;
                        _at = Time.time;
                        kick = 1;
                        if (_move.HasLanded)
                        {
                            CombatParticles.Instance.Splash(Foot, Vector2.up, _tint, 13);
                            CombatParticles.Instance.Ripple(Foot, 2.2f);
                        }
                    }
                    float jelly = _flight ? -.18f : .045f*Mathf.Sin(t*7) + .29f*kick;
                    Pose(1+jelly,1-jelly,_flight ? -12*_dir.x : 3*Mathf.Sin(t*5),
                        Vector2.down * (_view.bounds.extents.y * jelly));
                    break;
                case "Tardigrade":
                    if (_dir.x != 0)
                        Pose(1-.17f*kick,1+.08f*kick,9*_dir.x*kick,-_dir*(.14f*kick));
                    else
                        Pose(1+.31f*kick,1-.32f*kick,0,Vector2.down*(_view.bounds.extents.y*.32f*kick));
                    break;
                case "Foraminifera":
                    Pose(1+.18f*kick,1-.16f*kick,18*kick,Vector2.down*(.09f*kick));
                    break;
                case "Diatom":
                    float lean = _dash ? .16f : -.19f*kick;
                    Pose(1+lean,1-lean,-_dir.x*lean*46,Vector2.zero);
                    if (_dash && Time.time >= _trailAt)
                    {
                        _trailAt = Time.time + .041f;
                        CombatParticles.Instance.Trace(Foot,-_dir*.57f+Vector2.up*.46f,_tint,.18f);
                    }
                    break;
                case "Radiolarian":
                    Pose(1-.24f*kick,1-.24f*kick,22*kick,Vector2.zero);
                    break;
                case "Chlorella":
                    Pose(1+.19f*kick,1-.23f*kick,12*_dir.x*kick,-_dir*(.16f*kick));
                    break;
                case "Volvox":
                    Pose(1-.21f*kick,1+.13f*kick, -13*_dir.x*kick, -_dir*(.19f*kick));
                    break;
                case "Planarian":
                case "PlanarianHalf":
                case "Paramecium":
                    bool half = _kind == "PlanarianHalf";
                    bool cilia = _kind == "Paramecium";
                    Pose(1-.24f*kick,1+.19f*kick, (half ? 22 : 9)*kick*_dir.x,
                        -_dir*(.14f*kick) + Vector2.up*(hop*(half ? .24f : .08f)));
                    _ribbon.Draw(t*(cilia ? 42 : half ? 19 : 10),cilia ? 31 : 8,
                        cilia ? .026f : half ? .102f : .061f, cilia: cilia);
                    break;
                default:
                    bool worm = _kind == "Nematode";
                    float turn = age < _turn ? Mathf.Sin(Mathf.PI * age / _turn) : 0;
                    float stretch = _dash ? (worm ? .39f : .28f) : -.23f*kick - .21f*turn;
                    float aim = Mathf.Atan2(_dir.y*Mathf.Sign(_dir.x),Mathf.Abs(_dir.x))*Mathf.Rad2Deg;
                    float angle = _dash ? aim : 0;
                    if (age < _turn)
                        angle = aim*Mathf.SmoothStep(0,1,age/_turn) + 32*turn*Mathf.Sign(_dir.x);
                    Pose(1+stretch,1-.66f*stretch,angle,Vector2.zero);
                    if (worm)
                    {
                        _ribbon.Draw(t*14, 8, _dash ? .035f : .135f);
                        if (_dash && Time.time >= _trailAt)
                        {
                            _trailAt = Time.time + .057f;
                            CombatParticles.Instance.MintTrail(Foot);
                        }
                    }
                    Echoes();
                    break;
            }
        }

        public void BeginSplit(float delay) => _splitDuration = Mathf.Max(.001f,delay);

        public bool AnimateSplit(float age)
        {
            if (_splitDuration <= 0) return false;
            if (_splitDone) return true;
            float p = Mathf.Clamp01(age/_splitDuration);
            Pose(1+.31f*p,1-.23f*p,0,Vector2.zero);
            _ribbon.Draw(0,0,0,p);
            return true;
        }

        public void FinishSplit()
        {
            _splitDone = true;
            CombatParticles.Instance.Splash(Center,Vector2.up,_tint,16);
            CombatParticles.Instance.Ripple(Center,1.8f);
            _view.enabled = false;
            _ribbon.Hide();
        }

        public void Respawn()
        {
            _flight = _dash = _splitDone = false;
            _splitDuration = _turn = _trailAt = 0;
            _at = -10;
            if (_times != null) System.Array.Fill(_times, -10);
        }

        public void Dispose() => _ribbon?.Dispose();
    }
}
