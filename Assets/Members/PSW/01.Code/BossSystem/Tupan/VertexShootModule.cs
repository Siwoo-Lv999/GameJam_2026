using _LumenLib.ModuleSystem;
using _LumenLib.PoolingSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tupan
{
    /// <summary>머리의 꼭짓점에서 투사체를 하나씩 모아 쏜다.</summary>
    public class VertexShootModule : MonoModule
    {
        [SerializeField] private AcidProjectile projectilePrefab;
        [Tooltip("꼭짓점마다 하나씩. 모으는 동안 커지는 그림이고, 이 자리에서 나간다")]
        [SerializeField] private Transform[] charges;

        public int VertexCount => charges.Length;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            ClearCharge();
        }

        /// <summary>0이면 보이지 않고 1이면 다 모인 것</summary>
        public void SetCharge(int index, float progress) => charges[index].localScale = Vector3.one * Mathf.Clamp01(progress);

        public void ClearCharge()
        {
            for (int i = 0; i < charges.Length; i++)
                SetCharge(i, 0f);
        }

        public void Fire(int index, Vector2 target, float speed, int damage)
        {
            Vector2 origin = charges[index].position;
            Vector2 direction = (target - origin).normalized;

            AcidProjectile projectile = PoolManager.Spawn(projectilePrefab, origin, Quaternion.identity);
            projectile.Shoot(direction * speed, damage);
            BossSfx.Play(BossSound.ViShot);
            SetCharge(index, 0f);
        }
    }
}
