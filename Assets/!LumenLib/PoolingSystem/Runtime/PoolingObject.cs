using UnityEngine;

namespace _LumenLib.PoolingSystem.Runtime
{
    public abstract class PoolingObject : MonoBehaviour
    {
        public int Id { get; private set; }
        public bool IsInPool { get; internal set; }

        private PoolManager _owner;

        public void Init(PoolManager owner, int id)
        {
            _owner = owner;
            Id = id;
        }

        // 풀에서 나오지 않은 오브젝트는 돌아갈 곳이 없으므로 그냥 없앤다.
        public void ReturnToPool()
        {
            if (_owner != null) _owner.Push(this);
            else Destroy(gameObject);
        }

        public abstract void Init();

        public virtual void OnPush() { }
    }
}
