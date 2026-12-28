using UnityEngine;

namespace Members.PSW._01.Code.PlayerSystem
{
    /// <summary>공중 고리. 갈고리가 콜라이더에 스치기만 해도 이 오브젝트의 중심에 걸린다.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class GrapplePoint : MonoBehaviour { }
}
