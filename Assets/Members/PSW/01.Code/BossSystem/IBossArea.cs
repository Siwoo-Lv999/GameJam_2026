using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>정해진 방 안에서만 움직이는 보스. 보스방이 방 크기를 넣어 준다.</summary>
    public interface IBossArea
    {
        Rect MoveArea { get; set; }
    }
}
