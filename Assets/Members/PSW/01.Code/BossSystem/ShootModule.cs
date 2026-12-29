using _LumenLib.ModuleSystem;
using _LumenLib.PoolingSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>입에서 방울을 부채꼴이나 사방으로 쏘거나 포물선으로 던진다.</summary>
    public class ShootModule : MonoModule
    {
        [SerializeField] private AcidProjectile projectilePrefab;
        [Tooltip("오른쪽(+X)이 방울이 나가는 방향")]
        [SerializeField] private Transform mouth;

        public void Shoot(int count, float spreadAngle, float speed, int damage)
        {
            for (int i = 0; i < count; i++)
            {
                float offset = count > 1 ? Mathf.Lerp(-0.5f, 0.5f, (float)i / (count - 1)) * spreadAngle : 0f;
                Quaternion rotation = Quaternion.Euler(0f, 0f, mouth.eulerAngles.z + offset);

                AcidProjectile projectile = PoolManager.Spawn(projectilePrefab, mouth.position, rotation);
                projectile.Shoot(rotation * Vector3.right * speed, damage, isAcid: true);
            }
        }

        /// <summary>입이 아닌 position에서 산성 방울 하나를 쏜다.</summary>
        public void ShootFrom(Vector2 position, Vector2 velocity, int damage)
        {
            Quaternion rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg);

            AcidProjectile projectile = PoolManager.Spawn(projectilePrefab, position, rotation);
            projectile.Shoot(velocity, damage, isAcid: true);
        }

        /// <summary>사방으로 고르게 쏜다.</summary>
        public void ShootAround(int count, float speed, int damage)
        {
            for (int i = 0; i < count; i++)
            {
                Quaternion rotation = Quaternion.Euler(0f, 0f, 360f * i / count);

                AcidProjectile projectile = PoolManager.Spawn(projectilePrefab, mouth.position, rotation);
                projectile.Shoot(rotation * Vector3.right * speed, damage);
            }
        }

        // 포물선으로 던진 방울이 나뉘는 때. 0.5면 날아가는 시간의 절반
        private const float SplitMoment = 0.5f;

        /// <summary>목표를 가운데로 두고 옆으로 나란히 떨어지게 던진다. splitCount가 2 이상이면 날아가는 도중에 나뉜다.</summary>
        public void Lob(Vector2 target, int count, float spacing, float flightTime, float gravity, int damage,
            int splitCount = 1, float splitSpacing = 0f)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 point = target + Vector2.right * ((i - (count - 1) * 0.5f) * spacing);

                AcidProjectile projectile = PoolManager.Spawn(projectilePrefab, mouth.position, Quaternion.identity);
                projectile.Shoot(GetLobVelocity(mouth.position, point, flightTime, gravity), damage, gravity);

                if (splitCount > 1)
                {
                    float splitSpeed = splitSpacing / (flightTime * (1f - SplitMoment));
                    projectile.SplitAfter(flightTime * SplitMoment, splitCount, splitSpeed, projectilePrefab);
                }
            }
        }

        /// <summary>flightTime 뒤에 end에 닿는 처음 속도</summary>
        public static Vector2 GetLobVelocity(Vector2 start, Vector2 end, float flightTime, float gravity) =>
            (end - start) / flightTime + Vector2.up * (gravity * flightTime * 0.5f);
    }
}
