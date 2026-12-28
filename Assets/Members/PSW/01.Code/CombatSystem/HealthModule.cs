using System;
using UnityEngine;

namespace Members.PSW._01.Code.CombatSystem
{
    public class HealthModule : MonoBehaviour
    {
        public event Action OnDead;
        public event Action OnDamage;
        public event Action OnHeal;
        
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

        public virtual void Dead()
        {
            //사망 처리
        }
    }
}
