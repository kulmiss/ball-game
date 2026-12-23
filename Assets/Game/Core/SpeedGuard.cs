namespace BallGame.Core
{
    /// <summary>
    /// Watches how long the pictures take and lowers the detail when a phone cannot keep up.
    /// Detail 4 is the most beautiful, 0 the fastest.
    /// </summary>
    public sealed class SpeedGuard
    {
        public const int Most = 4, Start = 3; const float Slow = 0.0205f, Window = 2f; // slower than about 49 pictures a second
        public int Detail { get; private set; }
        float _sum, _rest, _before; int _n, _useless, _from;
        bool _done;
        public SpeedGuard(int detail) { Detail = _from = detail < 0 ? 0 : detail > Most ? Most : detail; Rest(); }
        /// <summary>Call when a level starts: the first moments are always a little slow and do not count.</summary>
        public void Rest() { _rest = 1.5f; _sum = 0; _n = 0; }
        /// <summary>Takes the time of one picture in seconds. Returns true when the detail has changed.</summary>
        public bool Frame(float dt)
        {
            if (_done || dt <= 0 || dt > .25f) return false; if (_rest > 0) { _rest -= dt; return false; }
            _sum += dt; _n++; if (_sum < Window) return false; float mean = _sum / _n; _sum = 0; _n = 0;
            if (_before > 0)
            {
                // Less detail did not help twice: the phone is limited to a lower speed, for example to save its battery. Then beauty costs nothing.
                if (mean > _before * .92f) { if (++_useless >= 2 && mean > Slow) { _done = true; bool back = Detail != _from; Detail = _from; return back; } } else { _useless = 0; _from = Detail; }
            }
            if (mean <= Slow || Detail == 0) { _before = 0; return false; }
            _before = mean; Detail--; _rest = .5f; return true;
        }
    }

    /// <summary>
    /// Picks how many pictures a second to show. Screens of 90 or 120 get all of them while the phone keeps up, because 60 looks uneven there.
    /// </summary>
    public sealed class RateGuard
    {
        public int Target { get; private set; } = 60; float _rest = 1.5f, _sum; int _n;
        public RateGuard(float screen, bool allowed) { if (allowed && screen >= 80) Target = (int)(screen > 120 ? screen % 60 < 1 ? 120 : screen / 2 >= 60 ? screen / 2 : 60 : screen + .5f); }
        public void Rest() { _rest = 1.5f; _sum = 0; _n = 0; }
        /// <summary>Takes the time of one picture. Returns true once, when the phone turns out to be too slow and 60 is the better choice.</summary>
        public bool Frame(float dt)
        {
            if (Target <= 60 || dt <= 0 || dt > .25f) return false; if (_rest > 0) { _rest -= dt; return false; }
            _sum += dt; _n++; if (_sum < 2) return false; float mean = _sum / _n; _sum = 0; _n = 0; if (mean < 1.15f / Target) return false; Target = 60; return true;
        }
    }
}
