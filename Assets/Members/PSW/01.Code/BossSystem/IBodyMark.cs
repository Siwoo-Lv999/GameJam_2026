using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>적에 딸려 있지만 몸이 아닌 그림(조준선, 착지 표시 등)을 알려 준다. 갈고리가 여기에는 걸리지 않는다.</summary>
    public interface IBodyMark
    {
        Renderer Mark { get; }
    }
}
