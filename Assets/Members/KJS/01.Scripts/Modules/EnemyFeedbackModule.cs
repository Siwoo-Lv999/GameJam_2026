using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    // Only the Visual child deforms. The physics root and its colliders keep their shape.
    [DefaultExecutionOrder(-90)]
    public sealed class EnemyFeedbackModule : MonoBehaviour, IRespawnable
    {
        private Enemy _enemy;
        private EnemyMovementModule _move;
        private EnemyAttackModule _attack;
        private EnemyDetectionModule _target;
        private SpriteRenderer _view;
        private SpriteRenderer[] _parts;
        private Transform _visual;
        private Vector3 _scale, _position;
        private Quaternion _restRotation;
        private Color _baseColor, _tint;
        private Material _normal;
        private float _hitAt = -10, _windupAt, _bubbleAt;
        private bool _charging, _popped, _deformed;
        private Vector2 _direction;
        private float _power;

        internal CellMotion Bind(Enemy enemy)
        {
            _enemy = enemy;
            _move = enemy.GetModule<EnemyMovementModule>();
            _attack = enemy.GetModule<EnemyAttackModule>();
            _target = enemy.GetModule<EnemyDetectionModule>();
            _visual = transform.Find("Visual") ?? transform.Find("Pivot/Visual");
            if (!_visual || !_visual.TryGetComponent(out _view))
            {
                enabled = false;
                return null;
            }
            // 죽을 때 모두 끄므로 원래 보이던 것만 기억해 둔다.
            _parts = System.Array.FindAll(enemy.GetComponentsInChildren<SpriteRenderer>(), part => part.enabled);
            _restRotation = _visual.localRotation;
            _scale = _visual.localScale;
            _position = _visual.localPosition;
            _baseColor = _view.color;
            _normal = _view.sharedMaterial;
            _tint = enemy.Info.name switch
            {
                "Chlorella" or "Volvox" or "Hydra" => new Color32(160,249,92,255),
                "Lacrymaria" => new Color32(255,103,109,255),
                "Tardigrade" or "Bladderwort" => new Color32(183,133,255,255),
                "Planarian" or "PlanarianHalf" or "Radiolarian" => new Color32(255,117,174,255),
                "Kinorhynch" or "Diatom" or "Foraminifera" => new Color32(255,184,80,255),
                _ => new Color32(79,229,225,255)
            };
            if (_attack && _attack.Data is SwarmAttackDataSo swarm) _tint = swarm.tint;
            enemy.OnEnemyDead += Died;
            return CellMotion.Create(enemy, _view, _move, _tint);
        }

        private void Died(Enemy enemy) => _hitAt = Time.time;

        public void Respawn()
        {
            if (!_view) return;
            Restore();
            _hitAt = -10;
            _popped = _charging = false;
            foreach (SpriteRenderer part in _parts) part.enabled = true;
            _enemy.Motion?.Respawn();
        }

        public void Impact(Vector2 point, Vector2 direction, float power)
        {
            if (!_view) return;
            _hitAt = Time.time;
            _direction = direction;
            _power = power;
            CombatParticles.Instance.Splash(point, direction, _tint, power > 1 ? 10 : 7);
            if (!_enemy.IsDead) _move.Knockback(direction, .3f + (power - 1) * .2f);
        }

        private void Restore()
        {
            _enemy?.Motion?.Restore();
            if (!_deformed || !_view) return;
            _visual.localPosition = _position;
            _visual.localScale = _scale;
            if (_attack is EnemySwarmAttackModule) _visual.localRotation = _restRotation;
            _view.color = _baseColor;
            _view.sharedMaterial = _normal;
            _deformed = false;
        }

        // Restore before EnemyCurlModule.Update, then layer the anticipation over its current pose.
        private void Update()
        {
            Restore();
            bool attacking = _enemy.CurrentState == EnemyStateType.Attack;
            if (attacking && !_charging) _windupAt = Time.time;
            _charging = attacking;
        }

        private void LateUpdate()
        {
            if (_popped || !_view) return;
            float age = Time.time - _hitAt;
            if (_enemy.IsDead && _enemy.Motion?.AnimateSplit(age) == true) return;
            if (_enemy.IsDead && age >= .1f)
            {
                _popped = true;
                Vector2 center = _view.bounds.center;
                foreach (var part in _enemy.GetComponentsInChildren<SpriteRenderer>())
                    part.enabled = false;
                CombatParticles.Instance.Splash(center, Vector2.zero, _tint, 19);
                CombatParticles.Instance.Ripple(center, 2.3f);
                return;
            }

            if (age < .15f || _enemy.IsDead)
            {
                _deformed = true;
                if (age < .07f && CombatParticles.Instance.Flash)
                    _view.sharedMaterial = CombatParticles.Instance.Flash;
                if (_enemy.IsDead)
                {
                    _visual.localScale = _scale * Mathf.Lerp(1,1.25f,age / .1f);
                    return;
                }
                float t = Mathf.Clamp01(age / .15f);
                float squash = (.21f + .05f * (_power - 1)) * Mathf.Cos(6.28f*t) * (1-t);
                if (Mathf.Abs(_direction.y) > .5f) squash = -squash;
                _visual.localScale = Vector3.Scale(_scale, new Vector3(1-squash,1+squash,1));
                _visual.position += (Vector3)_direction * (.065f * Mathf.Cos(t * 17) * (1-t));
                return;
            }

            Anticipate();
            _enemy.Motion?.Animate();
            if (_attack is EnemySwarmAttackModule swarm && _enemy.CurrentState != EnemyStateType.Stun)
            {
                _deformed = true;
                swarm.Animate(_visual);
            }
        }

        private void Anticipate()
        {
            if (!_charging || !_attack || !_attack.Data) return;
            float windup = _attack.Data.windup;
            float elapsed = Time.time - _windupAt;
            if (elapsed >= windup) return;
            float progress = elapsed / windup;
            float side = _target.HasTarget && _target.TargetPosition.x < transform.position.x ? -1 : 1;
            _deformed = true;
            float pulse = .5f + .5f * Mathf.Cos(progress * 4 * Mathf.PI);
            _view.color = Color.Lerp(_baseColor, new Color(1,.14f,.2f), progress * (.38f + .54f*pulse));
            Vector2 shape = Vector2.one;
            switch (_attack)
            {
                case EnemyDashAttackModule:
                    _visual.position -= Vector3.right * (side * progress * .22f);
                    shape += new Vector2(-.2f,.13f) * progress;
                    break;
                case EnemyLeapAttackModule or EnemyJumpAttackModule:
                    _visual.position -= Vector3.up * (_view.bounds.extents.y * .27f * progress);
                    shape += new Vector2(.19f,-.27f) * progress;
                    break;
                case EnemyProjectileAttackModule or EnemyBubbleAttackModule or EnemyNetAttackModule:
                    shape *= 1 + .24f * progress;
                    if (_attack is EnemyProjectileAttackModule && _target.HasTarget && _enemy.Info.name == "Radiolarian" && Time.time >= _bubbleAt)
                    {
                        _bubbleAt = Time.time + .075f;
                        Vector2 center = _enemy.transform.position;
                        Vector2 direction = (_target.TargetPosition-center).normalized;
                        int count = ((ProjectileAttackDataSo)_attack.Data).projectileCount;
                        for (int i=0; i<count; i++)
                        {
                            Vector2 ray = Quaternion.Euler(0,0,360f/count*i)*direction;
                            if (ray == Vector2.zero) break;
                            CombatParticles.Instance.Trace(center+ray*(_view.bounds.extents.x+.08f),ray*.42f,_tint,.105f);
                        }
                    }
                    break;
                case EnemyStompAttackModule:
                    float lift = Mathf.Sin(progress*2.2f);
                    _visual.position += Vector3.up * (.32f*lift);
                    shape += new Vector2(-.13f,.22f)*lift;
                    break;
                case EnemySpinAttackModule:
                    _visual.position += Vector3.right * (Mathf.Sin(progress*progress*60) * .09f * progress);
                    break;
                case EnemySuckAttackModule:
                    if (Time.time >= _bubbleAt)
                    {
                        _bubbleAt = Time.time + .052f;
                        CombatParticles.Instance.Inhale((Vector2)_view.bounds.center +
                            Vector2.right * (side * _view.bounds.extents.x), side);
                    }
                    break;
                default:
                    shape += new Vector2(-.1f,.1f) * progress;
                    break;
            }
            _visual.localScale = Vector3.Scale(_visual.localScale, new Vector3(shape.x,shape.y,1));
        }

        private void OnDisable() => Restore();
        private void OnDestroy()
        {
            _enemy?.Motion?.Dispose();
            if (_enemy) _enemy.OnEnemyDead -= Died;
        }
    }
}
