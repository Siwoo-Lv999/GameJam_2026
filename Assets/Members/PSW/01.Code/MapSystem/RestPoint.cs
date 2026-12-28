using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>플레이어가 닿으면 체력을 모두 채운다.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class RestPoint : MonoBehaviour
    {
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player") && other.TryGetComponent(out HealthModule health))
                health.Heal(health.MaxHealth);
        }
    }
}
