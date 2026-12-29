using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tardigrade
{
    /// <summary>평소에는 피해를 받지 않고 막아 낸다. 막은 횟수는 StaggerModule이 세고, 뒤집힌 동안에만 피해를 받는다.</summary>
    public class TardigradeHealthModule : HealthModule
    {
        [Tooltip("몸을 끝까지 부풀렸을 때 받는 피해 배율")]
        [SerializeField, Range(0f, 1f)] private float inflatedDamageRate = 0.3f;

        /// <summary>뒤집혀서 피해를 받는 상태인지</summary>
        public bool IsOpen { get; private set; }
        /// <summary>몸이 부푼 정도 (0~1). 클수록 피해를 덜 받는다</summary>
        public float Inflation { get; set; }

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
        }

        private void Block()
        {
            BossSfx.Play(BossSound.TdArmor);
            GetComponent<StaggerModule>().AddHit();
        }
    }
}
