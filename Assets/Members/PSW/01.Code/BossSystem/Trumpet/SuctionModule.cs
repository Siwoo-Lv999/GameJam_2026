using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Trumpet
{
    /// <summary>입 앞 부채꼴에 있는 대상을 입 쪽으로 끌어당긴다.</summary>
    // 플레이어가 이번 스텝에 어디로 갈지 정한 뒤에 끌어당긴다
    [DefaultExecutionOrder(20)]
    public class SuctionModule : MonoModule
    {
        [Tooltip("오른쪽(+X)이 빨아들이는 방향")]
        [SerializeField] private Transform mouth;
        [SerializeField] private ParticleSystem bubbles;
        [SerializeField] private LayerMask whatIsTarget;
        [SerializeField] private LayerMask whatIsGround;
        [SerializeField] private float length = 13f;
        [SerializeField, Range(1f, 180f)] private float angle = 100f;
        [Tooltip("가장 멀 때 끌려가는 속도. 플레이어 달리기는 8.5")]
        [SerializeField] private float farSpeed = 3f;
        [Tooltip("입 바로 앞에서 끌려가는 속도")]
        [SerializeField] private float nearSpeed = 7f;
        [SerializeField] private float biteRange = 1.3f;
        [SerializeField] private float bubbleSpeed = 14f;

        /// <summary>입에 닿은 대상. 없으면 null</summary>
        public HealthModule Bitten { get; private set; }

        private readonly List<HealthModule> _targets = new();
        private readonly List<RaycastHit2D> _hits = new();
        private ContactFilter2D _filter;
        private bool _isPlaying;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            _filter.SetLayerMask(whatIsGround);
            _filter.useTriggers = false;

            // 부채꼴 끝에서 생긴 거품이 입에 닿을 때 사라진다
            ParticleSystem.MainModule main = bubbles.main;
            main.startSpeed = -bubbleSpeed;
            main.startLifetime = length / bubbleSpeed;

            ParticleSystem.ShapeModule shape = bubbles.shape;
            shape.radius = length;
            shape.arc = angle;
            shape.rotation = new Vector3(0f, 0f, -angle * 0.5f);
        }

        public void Play()
        {
            Bitten = null;
            _isPlaying = true;
            bubbles.Play();
        }

        public void Stop()
        {
            _isPlaying = false;
            bubbles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private void FixedUpdate()
        {
            if (!_isPlaying) return;

            ConeArea.FindTargets(mouth.position, mouth.right, length, angle, whatIsTarget, _targets);

            foreach (HealthModule target in _targets)
            {
                if (target.TryGetComponent(out Rigidbody2D rigid))
                    Pull(target, rigid);
            }
        }

        private void Pull(HealthModule target, Rigidbody2D rigid)
        {
            Vector2 toMouth = (Vector2)mouth.position - rigid.position;
            float distance = toMouth.magnitude;

            if (distance <= biteRange)
            {
                Bitten = target;
                return;
            }

            // 플레이어가 매 스텝 속도를 다시 정하므로, 속도 대신 위치를 직접 옮긴다
            float speed = Mathf.Lerp(nearSpeed, farSpeed, distance / length);
            Vector2 move = toMouth / distance * (speed * Time.fixedDeltaTime);

            rigid.position += GetFreeMove(rigid, new Vector2(move.x, 0f)) + GetFreeMove(rigid, new Vector2(0f, move.y));
        }

        // 벽이나 바닥에 막히는 만큼 줄인다
        private Vector2 GetFreeMove(Rigidbody2D rigid, Vector2 move)
        {
            float distance = move.magnitude;
            if (distance < 0.0001f) return Vector2.zero;

            Vector2 direction = move / distance;
            rigid.Cast(direction, _filter, _hits, distance + Physics2D.defaultContactOffset);

            foreach (RaycastHit2D hit in _hits)
            {
                // 옆으로 끌릴 때 밟고 있는 바닥은 막는 것이 아니다
                if (Vector2.Dot(hit.normal, direction) > -0.1f) continue;
                distance = Mathf.Min(distance, Mathf.Max(hit.distance - Physics2D.defaultContactOffset, 0f));
            }

            return direction * distance;
        }

        private void OnDrawGizmosSelected()
        {
            if (mouth == null) return;

            Gizmos.color = Color.cyan;
            ConeArea.DrawGizmo(mouth, length, angle);
            Gizmos.DrawWireSphere(mouth.position, biteRange);
        }
    }
}
