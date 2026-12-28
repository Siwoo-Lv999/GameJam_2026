using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    public class EnemySpinAttackModule : EnemyBodyAttackModule
    {
        [SerializeField] private SpriteRenderer area;

        private SpinAttackDataSo _data;
        private Transform _visual;
        private Quaternion _visualRotation;
        private float _endTime;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _data = GetData<SpinAttackDataSo>();
            _visual = owner.GetComponentInChildren<SpriteRenderer>().transform;
            _visualRotation = _visual.localRotation;
            area.enabled = false;
        }

        public override void Execute()
        {
            _endTime = Time.time + _data.spinDuration;
            // 도는 사각형의 모서리가 판정 원을 그리도록 크기를 맞춘다.
            float size = _data.radius * Mathf.Sqrt(2f) / area.transform.parent.lossyScale.x;
            area.transform.localScale = new Vector3(size, size, 1f);
            area.enabled = true;
            Tick();
        }

        public override void Tick()
        {
            TryHit();

            if (Time.time >= _endTime)
            {
                Finish();
                ResetVisual();
                return;
            }

            float angle = _data.spinSpeed * Time.deltaTime;
            _visual.Rotate(0f, 0f, angle);
            area.transform.Rotate(0f, 0f, angle);
        }

        public override void End()
        {
            base.End();
            ResetVisual();
        }

        protected override bool FindHitTarget(out HealthModule target) =>
            _detection.TryGetTargetInCircle(_enemy.transform.position, _data.radius, out target);

        private void ResetVisual()
        {
            _visual.localRotation = _visualRotation;
            area.enabled = false;
        }
    }
}
