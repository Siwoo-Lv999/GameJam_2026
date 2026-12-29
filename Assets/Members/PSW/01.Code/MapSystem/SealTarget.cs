using System;
using UnityEngine;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>보스 문의 봉인을 푸는 목표 하나. 구역마다 이 클래스를 상속해 다른 기믹을 만든다.</summary>
    public abstract class SealTarget : MonoBehaviour
    {
        public event Action OnBroken;

        public bool IsBroken { get; private set; }

        /// <summary>물이 있는 방에 먼저 놓을지</summary>
        public virtual bool PrefersPool => false;

        /// <summary>맵을 만들 때 놓인 방(room)에 있는 것과 연결한다.</summary>
        public virtual void Connect(Transform map, Rect room) { }

        /// <summary>저장에서 불러왔을 때 이미 해낸 모습으로 만든다. 알리지 않는다.</summary>
        public void RestoreBroken()
        {
            IsBroken = true;
            ShowBroken(true);
        }

        protected void Break()
        {
            if (IsBroken) return;
            IsBroken = true;
            ShowBroken(false);
            OnBroken?.Invoke();
        }

        /// <summary>Awake보다 먼저 불릴 수 있다.</summary>
        protected abstract void ShowBroken(bool isInstant);
    }
}
