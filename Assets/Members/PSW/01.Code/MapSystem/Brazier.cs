using Members.KJS._01.Scripts.Modules;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>불씨를 들고 다가가면 불이 붙는 화로. 불씨는 옆방에서 나온다.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class Brazier : SealTarget
    {
        [Tooltip("불이 붙으면 켜는 불꽃과 빛")]
        [SerializeField] private GameObject fire;
        [SerializeField] private Color burstColor = new(1f, 0.6f, 0.2f);

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (IsBroken || !other.CompareTag("Player")) return;

            Ember ember = other.GetComponentInChildren<Ember>();
            if (ember == null) return;

            ember.Use();
            Break();
        }

        protected override void ShowBroken(bool isInstant)
        {
            fire.SetActive(true);
            if (isInstant) return;

            CombatParticles.Instance.Splash(fire.transform.position, Vector2.up, burstColor, 24);
            CombatParticles.Instance.Pulse(fire.transform.position, burstColor, 3f);
        }
    }
}
