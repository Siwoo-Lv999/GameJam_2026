using System;
using _LumenLib.ServiceLocatorSystem;
using _LumenLib.SoundSystem.Runtime;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>보스전 소리를 모아 둔다. SoundManager와 같은 오브젝트에 붙인다.</summary>
    [DisallowMultipleComponent]
    public class BossSfx : MonoBehaviour
    {
        [Serializable]
        private struct Entry
        {
            public BossSound sound;
            [Tooltip("여러 개면 그중 하나를 골라 낸다")]
            public SoundClipSO[] clips;
        }

        [SerializeField] private Entry[] entries;
        [Tooltip("플레이어가 맞을 때 나는 소리. 전용 적중음이 나면 이 소리는 끈다")]
        [SerializeField] private SoundClipSO playerHurt;

        // 여러 개가 한꺼번에 나가거나 터질 때 같은 소리가 겹쳐 커지지 않게 한다
        private const float MinInterval = 0.06f;

        private float[] _nextTimes;

        private void Awake() => _nextTimes = new float[Enum.GetValues(typeof(BossSound)).Length];

        public static void Play(BossSound sound)
        {
            if (!TryGet(sound, out SoundManager manager, out BossSfx bank, out SoundClipSO[] clips)) return;
            if (Time.unscaledTime < bank._nextTimes[(int)sound]) return;

            bank._nextTimes[(int)sound] = Time.unscaledTime + MinInterval;
            manager.Play(clips[Random.Range(0, clips.Length)]);
        }

        /// <summary>플레이어가 실제로 다친 바로 뒤에 부른다. 방금 난 일반 피격음 대신 전용 적중음을 낸다.</summary>
        public static void PlayHit(BossSound sound)
        {
            if (!TryGet(sound, out SoundManager manager, out BossSfx bank, out _)) return;

            manager.Stop(bank.playerHurt);
            Play(sound);
        }

        /// <summary>때리고, 체력이 줄었으면 전용 적중음을 낸다. 무적이면 소리가 나지 않는다.</summary>
        public static void Hit(HealthModule target, int damage, BossSound sound)
        {
            int before = target.Health;
            target.CastDamage(damage);
            if (target.Health < before) PlayHit(sound);
        }

        public static void Stop(BossSound sound, float fadeTime = 0.12f)
        {
            if (!TryGet(sound, out SoundManager manager, out _, out SoundClipSO[] clips)) return;

            foreach (SoundClipSO clip in clips)
                manager.Stop(clip, fadeTime);
        }

        private static bool TryGet(BossSound sound, out SoundManager manager, out BossSfx bank, out SoundClipSO[] clips)
        {
            bank = null;
            clips = null;
            if (!ServiceLocator.TryGet(out manager) || manager == null || !manager.TryGetComponent(out bank)) return false;

            foreach (Entry entry in bank.entries)
                if (entry.sound == sound) clips = entry.clips;
            return clips != null && clips.Length > 0;
        }
    }
}
