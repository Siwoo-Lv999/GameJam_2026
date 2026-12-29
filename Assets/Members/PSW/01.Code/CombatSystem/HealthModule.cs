using System;
using UnityEngine;

namespace Members.PSW._01.Code.CombatSystem
{
    public class HealthModule : MonoBehaviour
    {
        public event Action OnDead;
        public event Action OnDamage;
        public event Action OnHeal;
        public event Action OnMaxHealthChanged;
        
        [field:SerializeField] public int MaxHealth { get; private set; }
        [field:SerializeField]public int Health { get; private set; }
        public bool IsDead { get; private set; }

        private void Awake()
        {
            Health = MaxHealth;
        }

        public virtual void CastDamage(int value)
        {
            if(IsDead) return;
            
            Health = Mathf.Clamp(Health - value, 0, MaxHealth);
            OnDamage?.Invoke();
            
            if(Health <= 0)
            {
                IsDead = true;
                OnDead?.Invoke();
                Dead();
            }
        }

        public virtual void Heal(int value)
        {
            if(IsDead) return;
            
            Health = Mathf.Clamp(Health + value, 0, MaxHealth);
            OnHeal?.Invoke();
        }

        /// <summary>최대 체력을 늘리고, 늘어난 만큼 체력도 채운다.</summary>
        public void IncreaseMaxHealth(int amount)
        {
            if(IsDead || amount <= 0) return;

            MaxHealth += amount;
            Health += amount;
            OnMaxHealthChanged?.Invoke();
        }

        /// <summary>최대 체력을 value로 바꾸고 체력을 가득 채운다. 막 나온 적과 보스에 쓴다.</summary>
        public void SetMaxHealth(int value)
        {
            MaxHealth = Mathf.Max(value, 1);
            Health = MaxHealth;
            OnMaxHealthChanged?.Invoke();
        }

        /// <summary>풀에서 다시 꺼낼 때 처음 상태로 되돌린다. 이벤트는 부르지 않는다.</summary>
        public void Revive()
        {
            IsDead = false;
            Health = MaxHealth;
        }

        public virtual void Dead()
        {
            //사망 처리
        }
    }
}
