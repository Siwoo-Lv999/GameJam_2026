using System;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tardigrade
{
    /// <summary>평소에는 피해를 받지 않고 맞은 횟수만 센다. 횟수가 차면 뒤집히고, 뒤집힌 동안에만 피해를 받는다.</summary>
    public class TardigradeHealthModule : HealthModule
    {
        [Tooltip("이만큼 맞으면 뒤집힌다")]
        [SerializeField, Min(1)] private int hitsToFlip = 16;
        [Tooltip("몸을 끝까지 부풀렸을 때 받는 피해 배율")]
        [SerializeField, Range(0f, 1f)] private float inflatedDamageRate = 0.3f;

        /// <summary>피해 없이 막아 냈을 때. 뒤집히기까지 얼마나 찼는지를 0~1로 넘긴다</summary>
        public event Action<float> OnBlocked;

        /// <summary>뒤집혀서 피해를 받는 상태인지</summary>
        public bool IsOpen { get; private set; }
        /// <summary>몸이 부푼 정도 (0~1). 클수록 피해를 덜 받는다</summary>
        public float Inflation { get; set; }

        private int _hitCount;

        public override void CastDamage(int value)
        {
            if (IsDead) return;

            if (!IsOpen)
            {
                Block();
                return;
            }

            float rate = Mathf.Lerp(1f, inflatedDamageRate, Inflation);
            base.CastDamage(Mathf.Max(Mathf.RoundToInt(value * rate), 1));
        }

        public void Open()
        {
            IsOpen = true;
            Inflation = 0f;
        }

        public void Close()
        {
            IsOpen = false;
            Inflation = 0f;
            _hitCount = 0;
        }

        private void Block()
        {
            _hitCount++;
            BossSfx.Play(BossSound.TdArmor);
            OnBlocked?.Invoke(Mathf.Clamp01((float)_hitCount / hitsToFlip));

            if (_hitCount >= hitsToFlip)
                GetComponent<Boss>().ChangeState(BossStateType.Flip);
        }
    }
}
