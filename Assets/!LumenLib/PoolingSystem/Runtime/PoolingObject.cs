using UnityEngine;

namespace _LumenLib.PoolingSystem.Runtime
{
    public abstract class PoolingObject : MonoBehaviour
    {
        public int Id { get; private set; }

        private PoolManager _owner;

        public void Init(PoolManager owner, int id)
        {
            _owner = owner;
            Id = id;
        }

        public void ReturnToPool() => _owner.Push(this);

        public abstract void Init();

        public virtual void OnPush() { }
    }
}
