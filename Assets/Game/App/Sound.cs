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
        AudioClip Clip(string n) { if (!_clips.TryGetValue(n, out var c)) { _clips[n] = c = Resources.Load<AudioClip>("Audio/" + n); if (c != null && c.loadType != AudioClipLoadType.Streaming && c.loadState == AudioDataLoadState.Unloaded) c.LoadAudioData(); } return c; }   // without its data a sound would load when it is first heard, and that stops the picture
        /// <summary>Loads the short sounds one by one, so that none of them stops the picture when it is first heard.</summary>
        public System.Collections.IEnumerator Ready() { foreach (var n in new[] { "click", "coin", "hit", "bump", "land", "fall", "jump", "crack", "checkpoint", "power", "shield", "win", "lantern", "caught", "coins", "roll", "grow", "shrink", "smash", "fire", "zebra", "zebra2", "zebra3", "rhino", "elephant", "giraffe", "camel", "monkey", "gorilla", "flamingo" }) { Clip(n); yield return null; } }
        public void Play(string n, float vol = 1, float pitch = 1) { if (!Data.Sound) return; var c = Clip(n); if (c == null) return; var s = Free(); s.pitch = pitch; s.PlayOneShot(c, vol); }
        /// <summary>A source that is silent, or the one used longest ago. A new pitch would bend a sound that still plays, such as the lantern under a row of coins.</summary>
        AudioSource Free() { for (int i = 0; i < _fx.Length; i++) { var s = _fx[_next++ % _fx.Length]; if (!s.isPlaying) return s; } return _fx[_next++ % _fx.Length]; }
        /// <summary>An animal says what it thinks of the ball. It never sounds quite the same twice.</summary>
        public void Cry(Beast b) { string n = b.ToString().ToLowerInvariant(); if (b == Beast.Zebra) { int k = Random.Range(1, 4); if (k > 1) n += k; } Play(n, .6f, Random.Range(.92f, 1.12f));   // the voices are fuller than the other sounds }
        /// <summary>Coins picked up quickly climb in pitch.</summary>
        public void Coin() { _coinN = Time.time - _coinT < 0.6f ? Mathf.Min(_coinN + 1, 12) : 0; _coinT = Time.time; Play("coin", 0.55f, Mathf.Pow(2, _coinN / 12f)); }
        public void Tune(string n) { if (_tune == n) return; _tune = n; var c = Clip(n); _music.clip = c; _musicVol = 0; if (c != null) _music.Play(); }
        public void Roll(float speed, bool ground)
        {
            if (_roll.clip == null) { _roll.clip = Clip("roll"); if (_roll.clip != null) _roll.Play(); }
            float want = Data.Sound && ground ? Mathf.Clamp01(speed / 20f) * 0.35f : 0; _roll.volume = Mathf.MoveTowards(_roll.volume, want, Time.unscaledDeltaTime * 3); _roll.pitch = 0.6f + speed * 0.04f;
        }
        void Update() { _musicVol = Mathf.MoveTowards(_musicVol, Data != null && Data.Music ? 0.5f : 0, Time.unscaledDeltaTime * 0.8f); _music.volume = _musicVol; Care(); }
        float _careT;
        /// <summary>When headphones come or go, or a call ends, the phone can stop the sounds that should never end. Then they start again.</summary>
        void Care()
        {
            if ((_careT += Time.unscaledDeltaTime) < 1) return; _careT = 0; if (AudioListener.pause) return;
            for (int i = 0; i < 2; i++) { var s = i == 0 ? _music : _roll; if (s.clip != null && !s.isPlaying && s.clip.loadState != AudioDataLoadState.Loading) s.Play(); }
        }
    }
}
