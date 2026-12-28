using UnityEngine;
using UnityEngine.Audio;

namespace Members.PSW._01.Code.SettingSystem
{
    /// <summary>오디오 믹서의 음량을 0~1로 조절하고 저장한다. 채널 이름은 믹서 그룹 이름과 같다.</summary>
    public class VolumeSettings
    {
        public static readonly string[] Channels = { "Master", "BGM", "SFX", "UI" };

        private const float MuteDecibel = -80f;

        private readonly AudioMixer _mixer;

        public VolumeSettings(AudioMixer mixer) => _mixer = mixer;

        public float Get(string channel) => PlayerPrefs.GetFloat(Key(channel), 1f);

        public void Set(string channel, float volume)
        {
            PlayerPrefs.SetFloat(Key(channel), volume);
            Apply(channel);
        }

        public void ApplyAll()
        {
            foreach (string channel in Channels) Apply(channel);
        }

        private void Apply(string channel)
        {
            // 귀에는 음량이 로그로 들리므로 데시벨로 바꿔 넣는다
            float volume = Get(channel);
            float decibel = volume > 0.0001f ? Mathf.Log10(volume) * 20f : MuteDecibel;
            if (!_mixer.SetFloat(Key(channel), decibel))
                Debug.LogError($"오디오 믹서에 노출된 '{Key(channel)}' 파라미터가 없습니다.", _mixer);
        }

        private static string Key(string channel) => channel + "Volume";
    }
}
