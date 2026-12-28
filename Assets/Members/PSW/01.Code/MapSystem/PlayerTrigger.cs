using System;
using UnityEngine;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>플레이어가 들어오면 알린다.</summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class PlayerTrigger : MonoBehaviour
    {
        public event Action<GameObject> OnEntered;

        public static PlayerTrigger Create(string objectName, Transform parent, Rect area)
        {
            GameObject instance = new(objectName) { layer = LayerMask.NameToLayer("Ignore Raycast") };
            instance.transform.SetParent(parent);
            instance.transform.position = area.center;

            BoxCollider2D box = instance.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = area.size;
            return instance.AddComponent<PlayerTrigger>();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
                OnEntered?.Invoke(other.gameObject);
        }
    }
}
