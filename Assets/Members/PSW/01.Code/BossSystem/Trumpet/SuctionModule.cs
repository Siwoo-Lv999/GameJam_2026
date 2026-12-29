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
        [Tooltip("시작하는 소리가 잦아들어 반복되는 소리로 넘어가는 때")]
        [SerializeField] private float holdSoundDelay = 1.55f;

        /// <summary>입에 닿은 대상. 없으면 null</summary>
        public HealthModule Bitten { get; private set; }

        private readonly List<HealthModule> _targets = new();
        private PullMove _pull;
        private bool _isPlaying;
        private float _holdSoundTime;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            _pull = new PullMove(whatIsGround);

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
            _holdSoundTime = Time.time + holdSoundDelay;
            BossSfx.Play(BossSound.StSuction);
        }

        public void Stop()
        {
            StopSound();
            _isPlaying = false;
            bubbles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private void OnDisable() => StopSound();

        // 분열한 짝이 내는 소리는 끄지 않는다
        private void StopSound()
        {
            if (!_isPlaying) return;

            BossSfx.Stop(BossSound.StSuction);
            BossSfx.Stop(BossSound.StSuctionHold);
        }

        private void FixedUpdate()
        {
            if (!_isPlaying) return;

            if (Time.time >= _holdSoundTime)
            {
                _holdSoundTime = float.PositiveInfinity;
                BossSfx.Play(BossSound.StSuctionHold);
            }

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

            float speed = Mathf.Lerp(nearSpeed, farSpeed, distance / length);
            _pull.Pull(rigid, mouth.position, speed);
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
