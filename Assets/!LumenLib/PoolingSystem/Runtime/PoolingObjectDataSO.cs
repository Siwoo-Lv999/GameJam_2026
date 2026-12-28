using UnityEngine;

namespace _LumenLib.PoolingSystem.Runtime
{
    [CreateAssetMenu(fileName = "PoolingObjectData", menuName = "Lib/Pooling/PoolingObject Data")]
    public class PoolingObjectDataSO : ScriptableObject
    {
        [field: SerializeField] public PoolingObject Prefab { get; private set; }
        [field: SerializeField] public int InitialCount { get; private set; } = 10;
        [field: SerializeField] public int ID { get; private set; }

        private void OnValidate()
        {
            if (Prefab != null)
                ID = Animator.StringToHash(Prefab.name);
        }
    }
}
