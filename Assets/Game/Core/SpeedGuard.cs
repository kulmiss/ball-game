using System;
using System.Collections.Generic;

namespace BallGame.Core
{
    /// <summary>
    /// Keeps the game smooth. It watches how long the pictures take, and picks the detail and how many pictures a second to show.
    /// Detail 5 is the most beautiful, 0 the fastest. Smoothness comes first: a fast screen gives up detail before it gives up speed.
    /// One slow moment changes nothing, and what was lowered is tried again at a later level.
    /// </summary>
    public sealed class SpeedGuard
    {
        public const int Most = 5; const float Window = 1.2f; const int FastFloor = 3, Tries = 2;
        public int Detail { get; private set; }
        /// <summary>How many pictures a second to ask for.</summary>
        public int Target { get; private set; } = 60;
        /// <summary>True once the full speed of a fast screen was given up in this session.</summary>
        public bool GaveUpSpeed => _rateFails > 0 && Target < _fast;
        readonly int _fast, _first; readonly bool _fixed; readonly int[] _fails = new int[Most + 1];
        float _sum, _rest, _before; int _n, _bad, _good, _useless, _from, _rateFails, _levels; bool _limited;

        /// <summary>detail: where to begin. screen: the most the screen can show. keep: the player chose the detail, so only the speed may change.</summary>
        public SpeedGuard(int detail, float screen = 60, bool keep = false) { Detail = _from = _first = Math.Min(Most, Math.Max(0, detail)); _fast = RateFor(screen); Target = _fast; _fixed = keep; Rest(); }
        /// <summary>The best even speed for a screen. A 144 screen shows 72, because 144 is too much and 120 would be uneven.</summary>
        public static int RateFor(float screen) => screen < 80 ? 60 : screen <= 121 ? (int)(screen + .5f) : screen % 60 < 1 ? 120 : screen / 2 >= 60 ? (int)(screen / 2 + .5f) : 60;

        /// <summary>The screen speed to ask the phone for. Many phones ignore a speed that is not on their list, so a 144 screen that shows 72 pictures must be asked for 144.</summary>
        public static float RateToAsk(int target, IEnumerable<float> listed)
        {
            float best = 0; foreach (float r in listed) { float times = r / target; int n = (int)Math.Round(times); if (n >= 1 && Math.Abs(times - n) < .02f && (best == 0 || r < best)) best = r; } return best > 0 ? best : target;
        }

        /// <summary>The first moments after a change are always a little slow and do not count.</summary>
        public void Rest() { _rest = 1.5f; _sum = 0; _n = 0; _bad = 0; }

        /// <summary>Call when a level starts. After a smooth level it may try one step more. Returns true when something has changed.</summary>
        public bool NextLevel()
        {
            bool smooth = _good >= 4 && _bad == 0; _good = 0; Rest(); if (!smooth) return false; _levels++;
            if (Target < _fast && _rateFails < Tries && _levels >= 3) { _levels = 0; Target = _fast; _before = 0; _limited = false; return true; }
            if (_fixed || _limited || Detail >= Math.Min(Most, _first + 1) || _fails[Detail + 1] >= Tries || _levels < 2) return false; _levels = 0; _from = ++Detail; _before = 0; return true;
        }

        /// <summary>Takes the time of one picture in seconds. Returns true when the detail or the speed has changed.</summary>
        public bool Frame(float dt)
        {
            if (dt <= 0 || dt > .25f) return false; if (_rest > 0) { _rest -= dt; return false; }
            _sum += dt; _n++; if (_sum < Window) return false; float mean = _sum / _n, slow = Target > 60 ? 1.12f / Target : .0205f; _sum = 0; _n = 0;
            if (mean <= slow) { _bad = 0; _good++; _before = 0; _useless = 0; _from = Detail; return false; }
            if (++_bad < 3) return false; _bad = 0; _good = 0; _levels = 0;   // three slow stretches in a row, so it was not one hiccup
            if (_limited) return false;
            if (_before > 0) { if (mean > _before * .92f) _useless++; else { _useless = 0; _from = Detail; } }
            // Less detail did not help twice: the phone itself holds the speed down, for example to save its battery. Then beauty costs nothing.
            if (_useless >= 2) { _useless = 0; _before = 0; Detail = _from; if (Target > 60) SlowDown(); else _limited = true; Rest(); return true; }
            if (Target > 60 && (_fixed || Detail <= Math.Min(FastFloor, _first))) { Detail = _fixed ? Detail : Math.Max(Detail, _first); SlowDown(); Rest(); return true; }
            if (_fixed || Detail == 0) { _before = 0; return false; }
            _before = mean; _fails[Detail]++; Detail--; Rest(); return true;
        }
        void SlowDown() { Target = 60; _rateFails++; _before = 0; _from = Detail; Array.Clear(_fails, 0, _fails.Length); }
    }

    /// <summary>
    /// Makes the time between two pictures even. A screen shows every picture for a whole number of beats, but the clock of a phone
    /// reports them a little early or late, and that makes a fast ball tremble. Over time nothing is lost or added.
    /// </summary>
    public sealed class EvenClock
    {
        float _owed, _beat, _screen;
        public float Next(float dt, float screen)
        {
            if (dt <= 0 || screen < 20) return dt; if (screen != _screen) { _screen = screen; _beat = 1 / screen; _owed = 0; }
            // The real beat of a screen is often a little off, so it is measured slowly.
            int own = (int)Math.Round(dt / _beat); bool fits = own >= 1 && own <= 4 && Math.Abs(dt - own * _beat) < _beat * .35f; if (fits) _beat = M.Clamp(_beat + (dt / own - _beat) * .003f, .8f / screen, 1.25f / screen);
            float all = dt + _owed; int n = (int)Math.Round(all / _beat);
            if (n < 1 || n > 4 || Math.Abs(all - n * _beat) > _beat * .35f)
            {
                if (all <= 0) { _owed = all; return 0; } _owed = 0; return fits ? own * _beat : all;   // too much is owed: a few thousandths of a second are dropped, because paying them at once would be seen
            }
            float even = n * _beat; _owed = all - even; float pay = M.Clamp(_owed * .06f, -_beat * .04f, _beat * .04f); _owed -= pay; return even + pay;
        }
    }

    /// <summary>Guesses from the name of the graphics chip and the memory how much detail a phone can show at the first start.</summary>
    public static class PhoneClass
    {
        public static int Detail(string gpu, int memoryMb)
        {
            string g = (gpu ?? "").ToLowerInvariant(); int n = Number(g), d = memoryMb >= 7000 ? 4 : memoryMb >= 5000 ? 3 : memoryMb >= 3500 ? 2 : 1;
            if (g.Contains("adreno")) d = n >= 830 ? 5 : n >= 800 ? 4 : n >= 730 ? 5 : n >= 720 ? 4 : n >= 700 ? 3 : n >= 650 ? 4 : n >= 640 ? 3 : n >= 615 ? 2 : 1;
            else if (g.Contains("immortalis")) d = 5;
            else if (g.Contains("mali-g")) d = n >= 900 ? 5 : n >= 710 ? 4 : n >= 610 ? 3 : n >= 500 ? 2 : n >= 300 ? 1 : n >= 77 ? 3 : n >= 68 ? 2 : 1;
            else if (g.Contains("mali")) d = 1;
            else if (g.Contains("xclipse")) d = n >= 940 ? 5 : n >= 900 ? 4 : 3;
            else if (g.Contains("powervr")) d = g.Contains("d-series") || g.Contains("dxt") ? 4 : 1;
            // A strong chip with little memory is still a small phone.
            return memoryMb > 0 && memoryMb < 3500 ? Math.Min(d, 1) : memoryMb > 0 && memoryMb < 5000 ? Math.Min(d, 3) : d;
        }
        /// <summary>The first number in the name.</summary>
        static int Number(string s) { int i = 0; while (i < s.Length && !char.IsDigit(s[i])) i++; int n = 0; while (i < s.Length && char.IsDigit(s[i]) && n < 100000) n = n * 10 + s[i++] - '0'; return n; }
    }
}
