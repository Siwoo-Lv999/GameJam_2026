using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;
using UnityEngine.UIElements;

namespace Members.PSW._01.Code.PlayerSystem.Modules
{
    /// <summary>최대 체력만큼 알약을 꼬리에 꿰고, 잃은 체력은 오른쪽부터 빈 알약으로 보여 준다.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class PlayerHealthUI : MonoModule
    {
        private const string TailClass = "tail";
        private const string PillClass = "pill";
        private const string EmptyClass = "pill--empty";

        private HealthModule _health;
        private VisualElement _tail;
        private readonly List<VisualElement> _pills = new();

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _health = owner.GetComponent<HealthModule>();
            _health.OnDamage += Refresh;
            _health.OnHeal += Refresh;
            _health.OnMaxHealthChanged += Refresh;
        }

        private void OnDestroy()
        {
            if (_health == null) return;

            _health.OnDamage -= Refresh;
            _health.OnHeal -= Refresh;
            _health.OnMaxHealthChanged -= Refresh;
        }

        private void Start()
        {
            _tail = GetComponent<UIDocument>().rootVisualElement.Q("health");
            Refresh();
        }

        private void Refresh()
        {
            if (_tail == null) return;

            while (_pills.Count < _health.MaxHealth)
            {
                VisualElement pill = new() { pickingMode = PickingMode.Ignore };
                pill.AddToClassList(PillClass);

                VisualElement segment = new() { pickingMode = PickingMode.Ignore };
                segment.AddToClassList(TailClass);
                segment.Add(pill);

                // 꼬리 끝 장식이 늘 맨 뒤에 오도록 그 앞에 넣는다
                _tail.Insert(_pills.Count, segment);
                _pills.Add(pill);
            }

            for (int i = 0; i < _pills.Count; i++)
                _pills[i].EnableInClassList(EmptyClass, i >= _health.Health);
        }
    }
}
