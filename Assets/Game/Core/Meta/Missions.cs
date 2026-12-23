using System;
using System.Collections.Generic;

namespace BallGame.Core
{
    public enum MissionKind { Coins, Levels, Stars, NoFall, Near, Powers, Jump }

    /// <summary>What happened in one run since it was last counted.</summary>
    public struct RunCount { public int Coins, Near, Powers, Stars, Mult, Falls; public bool Won; }

    /// <summary>Three small goals a day. They are the same all day and need no internet.</summary>
    public sealed class Missions
    {
        public static readonly int[] Pay = { 25, 35, 50 }; public const int AllBonus = 40, Count = 3;
        readonly Progress _p; SaveData D => _p.Data; public Missions(Progress p) { _p = p; }

        /// <summary>Easy, middle and hard amount of each kind, and the level from which it can come.</summary>
        static readonly (int[] Need, int From)[] Table = { (new[] { 60, 100, 160 }, 1), (new[] { 2, 3, 5 }, 1), (new[] { 4, 6, 9 }, 1), (new[] { 1, 2, 3 }, 1), (new[] { 2, 4, 6 }, 6), (new[] { 1, 2, 4 }, 9), (new[] { 1, 2, 3 }, 1) };

        /// <summary>Makes new goals on a new day. A finished goal that was not collected is paid first.</summary>
        public void Refresh(int today)
        {
            if (D.MissionDay != 0 && today <= D.MissionDay && D.MissionDay <= today + 1) return;
            if (D.MissionDay != 0) for (int i = 0; i < Count; i++) Collect(i);
            var r = new Rng((uint)today * 97u + 13u); var left = new List<int>(); for (int k = 0; k < Table.Length; k++) if (D.Unlocked >= Table[k].From) left.Add(k);
            for (int i = 0; i < Count; i++) { int k = r.Range(0, left.Count); D.MissionKind[i] = left[k]; D.MissionNeed[i] = Table[left[k]].Need[i]; D.MissionHave[i] = 0; D.MissionPaid[i] = false; left.RemoveAt(k); }
            D.MissionDay = today; D.MissionBonus = false;
        }
        public string Text(int i)
        {
            int n = D.MissionNeed[i]; switch ((MissionKind)D.MissionKind[i])
            {
                case MissionKind.Coins: return $"Collect {n} coins on the track";
                case MissionKind.Levels: return $"Finish {n} levels";
                case MissionKind.Stars: return $"Earn {n} stars";
                case MissionKind.NoFall: return n == 1 ? "Finish a level without falling" : $"Finish {n} levels without falling";
                case MissionKind.Near: return $"Get {n} near misses";
                case MissionKind.Powers: return n == 1 ? "Pick up a power-up" : $"Pick up {n} power-ups";
                default: return n == 1 ? "Land on x3 or better" : $"Land on x3 or better {n} times";
            }
        }
        public int Have(int i) => Math.Min(D.MissionHave[i], D.MissionNeed[i]);
        public bool Done(int i) => D.MissionHave[i] >= D.MissionNeed[i];
        public bool CanCollect(int i) => D.MissionDay != 0 && Done(i) && !D.MissionPaid[i];
        public bool AnyToCollect => CanCollect(0) || CanCollect(1) || CanCollect(2);

        /// <summary>Counts a run. Returns the goals that were reached by it.</summary>
        public List<int> Add(int today, in RunCount c)
        {
            Refresh(today); var done = new List<int>();
            for (int i = 0; i < Count; i++)
            {
                bool was = Done(i); int add = 0; switch ((MissionKind)D.MissionKind[i])
                {
                    case MissionKind.Coins: add = c.Coins; break; case MissionKind.Near: add = c.Near; break; case MissionKind.Powers: add = c.Powers; break;
                    case MissionKind.Levels: add = c.Won ? 1 : 0; break; case MissionKind.Stars: add = c.Won ? c.Stars : 0; break; case MissionKind.NoFall: add = c.Won && c.Falls == 0 ? 1 : 0; break; default: add = c.Won && c.Mult >= 3 ? 1 : 0; break;
                }
                D.MissionHave[i] = Math.Min(D.MissionNeed[i], D.MissionHave[i] + add); if (!was && Done(i)) done.Add(i);
            }
            return done;
        }
        /// <summary>Pays a reached goal once. The last of the three also pays the bonus. Returns the coins.</summary>
        public int Collect(int i)
        {
            if (!CanCollect(i)) return 0; int c = Pay[i]; D.MissionPaid[i] = true; if (!D.MissionBonus && D.MissionPaid[0] && D.MissionPaid[1] && D.MissionPaid[2]) { D.MissionBonus = true; c += AllBonus; } _p.AddCoins(c); return c;
        }
    }

    /// <summary>Remembers what of a run was already counted, because a run goes on after a continue.</summary>
    public sealed class RunCounter
    {
        int _coins, _near, _powers; public void Clear() => _coins = _near = _powers = 0;
        public RunCount Take(Sim s, bool won)
        {
            var c = new RunCount { Coins = s.CoinsTaken - _coins, Near = s.NearMisses - _near, Powers = s.PowersTaken - _powers, Won = won, Stars = s.Stars, Falls = s.Falls, Mult = s.Mult }; _coins = s.CoinsTaken; _near = s.NearMisses; _powers = s.PowersTaken; return c;
        }
    }
}
