using _LumenLib.ModuleSystem;
using UnityEngine;
using Style = Members.KJS._01.Scripts.Modules.SwarmAttackDataSo.Style;

namespace Members.KJS._01.Scripts.Modules
{
    public sealed class EnemySwarmAttackModule : EnemyBodyAttackModule
    {
        SwarmAttackDataSo _data;
        Vector2 _aim;
        float _next, _cue, _fired = -10, _started, _phase;
        int _wave;
        bool _dashing, _charging;
        Vector2 Origin => _enemy.transform.position;
        bool Drill => _data.style == Style.Drill;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _data = GetData<SwarmAttackDataSo>();
            _phase = (GetInstanceID()%37)*.21f;
        }

        public override void MoveInRange(Vector2 target)
        {
            _movement.LookAt(target);
            Vector2 offset = target - Origin;
            Vector2 forward = offset.normalized;
            float radial = Mathf.Clamp((offset.magnitude-_data.distance)*.72f,-1,1);
            float weave = Mathf.Sin(Time.time*(Drill ? 4 : 2)+_phase);
            Vector2 drift = forward*radial + Vector2.Perpendicular(forward)*weave;
            if (_movement.IsBlocked(drift.normalized)) drift = forward*radial;
            _movement.SetVelocity(Vector2.ClampMagnitude(drift,1)*_enemy.Info.enemySpeed);
        }

        public override void Begin(Vector2 target)
        {
            base.Begin(target);
            _wave = 0;
            Aim(target);
        }

        void Aim(Vector2 target)
        {
            _movement.LookAt(target);
            _aim = (target-Origin).normalized;
            if (_aim == Vector2.zero) _aim = Vector2.left;
            _started = Time.time;
            _charging = true;
            _cue = 0;
        }

        Vector2 Ray(int i)
        {
            float angle = (i-(_data.rays-1)*.5f)*_data.spacing + _data.step*_wave;
            if (_data.style == Style.Spiral) angle += (_data.rays-1)*.5f*_data.spacing;
            return Quaternion.Euler(0,0,angle)*_aim;
        }

        public override void Execute()
        {
            _charging = false;
            _fired = Time.time;
            CombatParticles.Instance.Pulse(Origin,_data.tint,1.85f);
            if (Drill)
            {
                _dashing = true;
                _next = Time.time+_data.dashDuration;
                _movement.SetVelocity(_aim*_data.speed);
                CombatParticles.Instance.Splash(Origin,-_aim,_data.tint,8);
            }
            else
            {
                for (int i=0; i<_data.rays; i++)
                {
                    Vector2 dir = Ray(i);
                    var shot = Instantiate(_data.shot,Origin,Quaternion.identity);
                    shot.transform.right = dir;
                    shot.SetSwarmTint(_data.tint);
                    float speed = _data.speed;
                    if (_data.style == Style.Bloom && _wave == 0) speed *= .53f;
                    shot.Launch(dir*speed,_enemy.Info.damage,_data.lifetime);
                }
                _next = Time.time+_data.interval;
            }
            _wave++;
            if (!Drill && _wave >= _data.waves) Finish();
        }

        public override void Tick()
        {
            if (_dashing)
            {
                if (!TryHit() && !_movement.IsBlocked(_aim) && Time.time < _next) return;
                _movement.Stop();
                _dashing = false;
                CombatParticles.Instance.Splash(Origin,_aim,_data.tint,6);
                if (_wave >= _data.waves || !_detection.HasTarget) { Finish(); return; }
                ResetHit();
                Aim(_detection.TargetPosition);
                _next = Time.time+_data.interval;
            }
            else if (Time.time >= _next) Execute();
        }

        public override void End()
        {
            _charging = _dashing = false;
            base.End();
        }

        // Called after common windup. EnemyFeedbackModule restores the original pose next frame.
        internal void Animate(Transform body)
        {
            float t = Time.time;
            float beat = Mathf.Sin(t*6+_phase);
            float kick = Mathf.Max(0,1-(t-_fired)/.21f);
            float curl = _charging ? Mathf.Clamp01((t-_started)/(_wave==0 ? _data.windup : _data.interval)) : 0;
            float stretch = .046f*beat - .12f*curl;
            float tilt = 4*beat;
            Vector2 shift = Vector2.up*(.07f*beat);
            switch (_data.style)
            {
                case Style.Drill:
                    stretch += _dashing ? .31f : 0;
                    if (_dashing || _charging)
                        tilt = Mathf.Atan2(_aim.y*Mathf.Sign(_aim.x),Mathf.Abs(_aim.x))*Mathf.Rad2Deg;
                    break;
                case Style.Fan:
                    shift -= _aim*kick*.22f;
                    stretch -= .21f*kick;
                    break;
                case Style.Bloom:
                    stretch += .28f*kick;
                    shift.y -= kick*.15f;
                    break;
                case Style.Spiral:
                    tilt += 17*kick*Mathf.Sin(_wave*1.65f);
                    stretch += .17f*kick;
                    break;
            }
            body.position += (Vector3)shift;
            body.localScale = Vector3.Scale(body.localScale,new Vector3(1+stretch,1-stretch*.83f,1));
            body.localRotation *= Quaternion.Euler(0,0,tilt);
            if (t < _cue) return;
            if (_dashing)
            {
                _cue = t+.038f;
                CombatParticles.Instance.Trace(Origin-_aim*.72f,-_aim*.65f,_data.tint,.27f,true);
            }
            else if (_charging)
            {
                _cue = t+.085f;
                for (int i=0; i<(Drill ? 5 : _data.rays); i++)
                {
                    Vector2 dir = Drill ? _aim : Ray(i);
                    CombatParticles.Instance.Trace(Origin+dir*(1+i*(Drill ? .8f : 0)),dir*.38f,_data.tint,.14f);
                }
            }
        }
    }
}
