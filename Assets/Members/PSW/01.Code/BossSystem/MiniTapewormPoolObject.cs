using _LumenLib.PoolingSystem.Runtime;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>미니 촌충을 PoolManager에 연결한다.</summary>
    public class MiniTapewormPoolObject : PoolingObject
    {
        private MiniTapeworm _mini;

        public MiniTapeworm Mini => _mini != null ? _mini : _mini = GetComponent<MiniTapeworm>();

        public override void Init() => Mini.Respawn();
    }
}
