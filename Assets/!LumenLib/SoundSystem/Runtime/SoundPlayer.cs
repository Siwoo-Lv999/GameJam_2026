using System;
using _LumenLib.PoolingSystem.Runtime;
using UnityEngine;
using UnityEngine.Audio;

namespace _LumenLib.SoundSystem.Runtime
{
    [RequireComponent(typeof(AudioSource))]
    public class SoundPlayer : PoolingObject
    {
        private AudioSource _source;
        private float _startTime;
        private float _endTime;
        private bool _loop;
        private float _fadeSpeed;

        public SoundClipSO Data { get; private set; }

        internal float PlaybackTime
        {
            get => _source.time;
            set => _source.time = Mathf.Clamp(value, _startTime, _endTime);
        }

        private static event Action StopAllRequested;
        private static event Action<SoundClipSO, float> StopRequested;

        public static void StopAll() => StopAllRequested?.Invoke();

        public static void Stop(SoundClipSO data, float fadeTime = 0f) => StopRequested?.Invoke(data, fadeTime);

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.playOnAwake = false;
        }

        private void OnEnable()
        {
            StopAllRequested += ReturnToPool;
            StopRequested += HandleStop;
        }

        private void OnDisable()
        {
            StopAllRequested -= ReturnToPool;
            StopRequested -= HandleStop;
        }

        private void HandleStop(SoundClipSO data, float fadeTime)
        {
            if (Data == data) FadeOut(fadeTime);
        }

        public override void Init() { }

        public void Play(SoundClipSO data, AudioMixerGroup group)
        {
            Data = data;
            AudioClip clip = data.Clip;

            _source.clip = clip;
            _source.volume = data.Volume;
            _fadeSpeed = 0f;
            _source.outputAudioMixerGroup = group;
            _loop = data.Type == SoundType.BGM || data.Loop;
            _source.loop = _loop;
            _source.pitch = data.GetPitch();
            _startTime = Mathf.Clamp(data.StartTime, 0f, clip.length);
            _endTime = data.EndTime > _startTime ? Mathf.Min(data.EndTime, clip.length) : clip.length;
            _source.time = _startTime;
            _source.Play();
        }

        /// <summary>duration초에 걸쳐 소리를 줄인 뒤 멈춘다. 게임이 멈춰 있어도 줄어든다.</summary>
        public void FadeOut(float duration)
        {
            if (duration <= 0f) ReturnToPool();
            else _fadeSpeed = _source.volume / duration;
        }

        private void Update()
        {
            if (_fadeSpeed > 0f)
            {
                _source.volume -= _fadeSpeed * Time.unscaledDeltaTime;
                if (_source.volume <= 0f)
                {
                    ReturnToPool();
                    return;
                }
            }

            if (_loop)
            {
                if (_source.time >= _endTime || _source.time < _startTime)
                    _source.time = _startTime;

                return;
            }

            if (!_source.isPlaying || _source.time >= _endTime)
                ReturnToPool();
        }

        public override void OnPush()
        {
            _source.Stop();
            _source.clip = null;
            Data = null;
        }
    }
}
