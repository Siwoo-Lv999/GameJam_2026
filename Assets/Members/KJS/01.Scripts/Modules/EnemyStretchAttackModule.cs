using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    // 준비할 때 방향을 고정하고 조준선을 보여준 뒤, 목을 뻗었다가 되감는다. 피해는 뻗는 동안에만 준다.
    public class EnemyStretchAttackModule : EnemyBodyAttackModule
    {
        private const float AimLineWidth = 0.06f;

        [SerializeField] private SpriteRenderer neck;
        [SerializeField] private SpriteRenderer stalk;
        [SerializeField] private SpriteRenderer bell;
        private Sprite _bellTop, _whole;
        private Vector3 _basePosition;
        private float _nextRing;
        private static readonly Color Lilac = new Color32(231,169,255,255);

        private readonly List<RaycastHit2D> _walls = new();
        private StretchAttackDataSo _data;
        private Vector2 _direction;
        private float _length;
        private bool _isRetracting;

        private LacrymariaNeck _rig;
        private Vector2 _anchor;
        private Vector2 Origin => _rig ? _anchor : (Vector2)_enemy.transform.position;
        private float Angle => Vector2.SignedAngle(Vector2.right, _direction);

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _data = GetData<StretchAttackDataSo>();
            _rig = GetComponent<LacrymariaNeck>();
            if (bell && stalk)
            {
                // The resting sprite already contains its foot. Only lift the upper bell.
                _whole = _enemy.Info.enemySprite;
                _basePosition = bell.transform.localPosition;
                Rect rect = _whole.rect;
                rect.yMin += rect.height * .405f;
                _bellTop = Sprite.Create(_whole.texture, rect, new Vector2(_whole.pivot.x / rect.width, 0f),
                    _whole.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            }
            neck.enabled = false;
        }

        public override void Begin(Vector2 target)
        {
            base.Begin(target);
            if (_rig) _anchor = _rig.Anchor;
            _direction = _data.useLocalUp ? _enemy.transform.up : (target - Origin).normalized;
            if (_direction == Vector2.zero) _direction = Vector2.right;
            _length = 0f;
            _isRetracting = false;
            Draw(GetReach(), AimLineWidth);
            if (_rig) _rig.Aim(Origin, _direction, _data.windup, _data.neckWidth);
        }

        public override void Execute()
        {
            EnemySfx.Play(EnemySfx.Cue.Stretch, Origin);
            if (_bellTop)
            {
                CombatParticles.Instance.Pulse(Origin,Lilac,1.38f);
                _nextRing = 0;
            }
            Tick();
        }

        public override void Tick()
        {
            bool hit = false;
            if (_isRetracting)
            {
                _length -= _data.retractSpeed * Time.deltaTime;
                if (_length <= 0f)
                {
                    if (_bellTop) CombatParticles.Instance.Pulse(Origin,Lilac,1.15f);
                    Finish();
                    RestoreParts();
                    neck.enabled = false;
                    return;
                }
            }
            else
            {
                float reach = GetReach();
                _length = Mathf.Min(_length + _data.extendSpeed * Time.deltaTime, reach);
                hit = TryHit();
                if (hit || _length >= reach)
                {
                    _isRetracting = true;
                    if (_bellTop)
                    {
                        Vector2 tip = Origin+_direction*_length;
                        CombatParticles.Instance.Pulse(tip,Lilac,hit ? 1.85f : 1.1f);
                        CombatParticles.Instance.Splash(tip,_direction,Lilac,hit ? 10 : 5);
                    }
                    CanBeParried = false;
                }
            }

            if (_rig) _rig.Strike(_length, _isRetracting, hit);
            else Draw(_length, _data.neckWidth);
        }

        public override void End()
        {
            base.End();
            RestoreParts();
            neck.enabled = false;
        }

        // 끝점만 보면 빠른 목이 플레이어를 건너뛸 수 있어서 몸부터 끝까지 전체를 검사한다.
        protected override bool FindHitTarget(out HealthModule target) =>
            _detection.TryGetTargetInBox(Origin + _direction * (_length * 0.5f), new Vector2(_length, _data.neckWidth), Angle, out target);

        // 벽이 있으면 벽까지만 닿는다.
        private float GetReach()
        {
            float radius = _data.neckWidth * 0.5f;
            int count = Physics2D.CircleCast(Origin, radius, _direction, _movement.SolidFilter, _walls, _data.reach - radius);
            return count > 0 ? _walls[0].distance + radius : _data.reach;
        }

        private void RestoreParts()
        {
            if (_rig) _rig.Hide();
            if (!_bellTop) return;
            stalk.enabled = false;
            if (bell.sprite == _bellTop) bell.sprite = _whole;
            bell.transform.localPosition = _basePosition;
        }

        private void OnDisable()
        {
            if (neck) neck.enabled = false;
            if (bell && stalk) RestoreParts();
        }

        private void OnDestroy()
        {
            if (_bellTop) Destroy(_bellTop);
        }

        private void Draw(float length, float width)
        {
            neck.enabled = true;
            if (_bellTop)
            {
                bool preview = width == AimLineWidth;
                float scale = Mathf.Abs(neck.transform.parent.lossyScale.x);
                if (!preview)
                {
                    stalk.enabled = true;
                    if (Time.time >= _nextRing)
                    {
                        _nextRing = Time.time+.054f;
                        CombatParticles.Instance.Trace(Origin+_direction*length,-_direction*.19f,Lilac,.34f,true);
                    }
                    width *= 1 + (_isRetracting ? .14f : .07f)*Mathf.Sin(length*5);
                    bell.sprite = _bellTop;
                    float bellHeight = _bellTop.bounds.size.y * Mathf.Abs(bell.transform.lossyScale.y);
                    length = Mathf.Max(.06f * scale, length - bellHeight);
                    bell.transform.position = Origin + _direction * length;
                }
                neck.sortingOrder = preview ? -1 : 0;
                neck.color = preview ? new Color(1, .8f, 1, .68f) : Color.white;
                neck.transform.SetPositionAndRotation(Origin + _direction * (length * .5f),
                    Quaternion.Euler(0, 0, Angle - 90f));
                neck.transform.localScale = new Vector3(width / scale, length / scale, 1f);
                return;
            }
            neck.transform.SetPositionAndRotation(Origin + _direction * (length * 0.5f), Quaternion.Euler(0f, 0f, Angle));
            neck.transform.localScale = new Vector3(length, width, 1f) / neck.transform.parent.lossyScale.x;
        }
    }
}
