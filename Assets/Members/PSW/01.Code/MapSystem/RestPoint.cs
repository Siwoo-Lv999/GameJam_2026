using System;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>플레이어가 닿으면 체력을 모두 채우고 알린다.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class RestPoint : MonoBehaviour
    {
        public event Action OnRested;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player") || !other.TryGetComponent(out HealthModule health) || health.IsDead) return;

            health.Heal(health.MaxHealth);
            OnRested?.Invoke();
        }
    }
}
