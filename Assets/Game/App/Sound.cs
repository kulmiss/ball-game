using System.Collections.Generic;
using BallGame.Core;
using UnityEngine;

namespace BallGame
{
    /// <summary>Plays music and effects from Resources/Audio. Missing clips are skipped quietly.</summary>
    public sealed class Sound : MonoBehaviour
    {
        readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>(); AudioSource[] _fx; AudioSource _music, _roll; int _next; float _coinT; int _coinN; string _tune; float _musicVol;
        public SaveData Data;
        void Awake()
        {
            _fx = new AudioSource[8]; for (int i = 0; i < _fx.Length; i++) { _fx[i] = gameObject.AddComponent<AudioSource>(); _fx[i].playOnAwake = false; }
            _music = gameObject.AddComponent<AudioSource>(); _music.loop = true; _music.volume = 0; _roll = gameObject.AddComponent<AudioSource>(); _roll.loop = true; _roll.volume = 0;
        }
        AudioClip Clip(string n) { if (!_clips.TryGetValue(n, out var c)) _clips[n] = c = Resources.Load<AudioClip>("Audio/" + n); return c; }
        public void Play(string n, float vol = 1, float pitch = 1) { if (!Data.Sound) return; var c = Clip(n); if (c == null) return; var s = _fx[_next++ % _fx.Length]; s.pitch = pitch; s.PlayOneShot(c, vol); }
        /// <summary>Coins picked up quickly climb in pitch.</summary>
        public void Coin() { _coinN = Time.time - _coinT < 0.6f ? Mathf.Min(_coinN + 1, 12) : 0; _coinT = Time.time; Play("coin", 0.55f, Mathf.Pow(2, _coinN / 12f)); }
        public void Tune(string n) { if (_tune == n) return; _tune = n; var c = Clip(n); _music.clip = c; _musicVol = 0; if (c != null) _music.Play(); }
        public void Roll(float speed, bool ground)
        {
            if (_roll.clip == null) { _roll.clip = Clip("roll"); if (_roll.clip != null) _roll.Play(); }
            float want = Data.Sound && ground ? Mathf.Clamp01(speed / 16f) * 0.35f : 0; _roll.volume = Mathf.MoveTowards(_roll.volume, want, Time.unscaledDeltaTime * 3); _roll.pitch = 0.6f + speed * 0.05f;
        }
        void Update() { _musicVol = Mathf.MoveTowards(_musicVol, Data != null && Data.Music ? 0.5f : 0, Time.unscaledDeltaTime * 0.8f); _music.volume = _musicVol; }
    }
}
