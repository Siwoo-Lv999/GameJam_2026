using Members.PSW._01.Code.PlayerSystem;
using UnityEngine;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>상호작용 키를 누르면 불씨를 내준다. 몇 번이고 다시 받을 수 있다.</summary>
    [RequireComponent(typeof(InteractArea))]
    public class EmberSource : MonoBehaviour
    {
        [SerializeField] private Ember emberPrefab;
        [Tooltip("불씨가 떠오르는 자리")]
        [SerializeField] private Transform flame;

        private void Awake() => GetComponent<InteractArea>().OnInteracted += Give;

        private void Give(PlayerController player)
        {
            Ember ember = player.GetComponentInChildren<Ember>();
            if (ember == null) ember = Instantiate(emberPrefab, flame.position, Quaternion.identity, player.transform);
            ember.Light(player);
        }
    }
}
