using System.Collections;
using System.IO;
using BallGame.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BallGame.PlayTests
{
    /// <summary>Runs the real game in Unity: opens the menu, lets the robot player finish levels, and saves pictures in Builds/Shots.</summary>
    public sealed class PlayThrough
    {
        static IEnumerator Shot(string n) { Directory.CreateDirectory("Builds/Shots"); yield return null; yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes("Builds/Shots/" + n + ".png", t.EncodeToPNG()); Object.Destroy(t); }
        static void Open(string screen, params object[] with) { foreach (var x in Resources.FindObjectsOfTypeAll<Screens>()) typeof(Screens).GetMethod(screen, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public).Invoke(x, with); }
        static long Triangles()
        {
#if UNITY_EDITOR
            return UnityEditor.UnityStats.triangles;
#else
            return 0;
#endif
        }
        static Game Find() { foreach (var g in Resources.FindObjectsOfTypeAll<Game>()) return g; return null; }

        [UnityTest, Timeout(7200000)]
        public IEnumerator RobotFinishesALevelInEveryWorld()
        {
            // Pictures need a real window: without one Unity never reaches the end of a frame and the test would wait forever.
            if (Application.isBatchMode) Assert.Ignore("Run this test without -batchmode");
            Application.runInBackground = true;
#if UNITY_EDITOR
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1080, 2340, "Phone"); UnityEditor.EditorUtility.audioMasterMute = true;
#endif
            string save = Path.Combine(Application.persistentDataPath, "save.json"), keep = save + ".test-keep"; if (File.Exists(save)) File.Copy(save, keep, true);
            string ghosts = Path.Combine(Application.persistentDataPath, "ghosts"), keepGhosts = ghosts + ".test-keep"; if (Directory.Exists(ghosts) && !Directory.Exists(keepGhosts)) Directory.Move(ghosts, keepGhosts);
            try
            {
#if UNITY_EDITOR
                UnityEditor.ShaderUtil.allowAsyncCompilation = false;   // else the first pictures show a plain blue-green while Unity builds the shader
#endif
                yield return new WaitForSeconds(.1f); yield return Shot("splash"); var g = Find(); Assert.IsNotNull(g, "The game did not start"); for (float w = 0; g.Now != Game.Mode.Menu; w += Time.unscaledDeltaTime) { Assert.Less(w, 60, "The menu did not come"); yield return null; } yield return new WaitForSeconds(.5f); yield return Shot("menu"); g.Data.Unlocked = 100; g.Data.SeenIntro = true;
                Open("Map"); yield return new WaitForSeconds(.6f); yield return Shot("map-top"); Open("Shop", 0); yield return new WaitForSeconds(1.2f); yield return Shot("shop-balls"); System.Action none = () => { }; Open("Levels", 0); yield return new WaitForSeconds(.4f); yield return Shot("levels"); Open("Settings", none); yield return new WaitForSeconds(.5f); yield return Shot("settings"); Open("Missions"); yield return new WaitForSeconds(.5f); yield return Shot("missions"); Open("AskReminder"); yield return new WaitForSeconds(.5f); yield return Shot("reminder"); Open("Intro", none); yield return new WaitForSeconds(1.6f); yield return Shot("intro"); Open("Rate", none); yield return new WaitForSeconds(.5f); yield return Shot("rate"); g.ShowMenu(); while (g.Now != Game.Mode.Menu) yield return null; yield return new WaitForSeconds(.6f);
                var table = new System.Text.StringBuilder("level,ms per frame at the start (this PC, no limit),triangles at the start,most triangles,most draw calls,new memory per picture (bytes),longest picture while playing (ms)\n");
                // With BALLGAME_ALL=1 on the computer it plays all 100 levels, which takes about an hour.
                var play = new System.Collections.Generic.List<int>(); if (System.Environment.GetEnvironmentVariable("BALLGAME_ALL") == "1") for (int i = 1; i <= LevelBuilder.LevelCount; i++) play.Add(i); else play.AddRange(new[] { 1, 2, 4, 5, 7, 9, 10, 12, 14, 15, 16, 20, 25, 45, 47, 65, 85 });
                foreach (int n in play)
                {
                    g.Play(n); float t = 0; yield return null; while (g.Busy || g.View.Sim.Level.Number != n || g.Now == Game.Mode.Menu) { yield return null; if ((t += Time.unscaledDeltaTime) > 20) Assert.Fail("Level " + n + " did not load"); } yield return null; yield return null; if (g.Now != Game.Mode.Playing) g.Begin();
                    var sim = g.View.Sim; var bot = new AutoPilot(sim, LevelBuilder.Build(n)); float start = Time.time; bool shot = false;
                    bool full = n == 1 || n % 20 == 5, bonus = sim.Level.Kind == LevelKind.Bonus;
                    if (full) { yield return new WaitForSeconds(.4f); yield return Shot("start" + n + "-fly"); yield return new WaitForSeconds(.7f); yield return Shot("start" + n + "-fly2"); yield return new WaitForSeconds(1.1f); yield return Shot("start" + n); }
                    // The same place as a weak, a middle and a strong phone show it.
                    if (full) { foreach (int d in new[] { 0, 2, 3, 5 }) { g.ShowDetail(d); yield return new WaitForSeconds(.3f); yield return Shot("detail" + d + "-" + n); } }
                    // How long one picture takes when nothing holds the game back, and how much memory it asks for.
                    var fresh = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame", 90);
                    Application.targetFrameRate = -1; for (int i = 0; i < 10; i++) yield return null; float t0 = Time.realtimeSinceStartup; for (int i = 0; i < 90; i++) yield return null; float ms = (Time.realtimeSinceStartup - t0) / 90 * 1000; long bytes = 0; for (int i = 0; i < fresh.Count; i++) bytes += fresh.GetSample(i).Value; bytes /= System.Math.Max(1, fresh.Count); fresh.Dispose(); Application.targetFrameRate = 60; long first = Triangles(), most = first, calls = 0; start = Time.time;
                    g.Robot = bot.Next; bool hammer = false, jump = false, pads = false; float longest = 0, slow = 0, wonAt = 0, simFrom = 0, realFrom = 0;
                    while (g.Now == Game.Mode.Playing) { yield return null; if (Time.time - start > 1) longest = Mathf.Max(longest, Time.unscaledDeltaTime); most = System.Math.Max(most, Triangles());
#if UNITY_EDITOR
                        calls = System.Math.Max(calls, UnityEditor.UnityStats.drawCalls);
#endif
                        if (!shot && sim.Progress > 0.35f) { shot = true; yield return Shot("level" + n); }
                        if (n < 9 && !hammer) foreach (var o in sim.Level.Obstacles) if (o.Kind == ObstacleKind.Hammer && o.S - sim.Ball.S > 3 && o.S - sim.Ball.S < 9) { hammer = true; yield return Shot("hammer" + n); break; }
                        if (full && !jump && sim.State == SimState.Jumping) { jump = true; yield return Shot("jump" + n); yield return new WaitForSeconds(.35f); yield return Shot("confetti" + n); }
                        if (sim.State == SimState.Won)
                        {
                            // From here the game runs without the robot, so its own slow motion counts.
                            g.Robot = null; if (wonAt == 0) wonAt = Time.time; if (full && !pads && Time.time - wonAt > 1.2f) { pads = true; yield return Shot("pads" + n); }
                            if (Time.time - wonAt > 1.6f) { if (realFrom == 0) { simFrom = sim.Time; realFrom = Time.time; } else slow = (sim.Time - simFrom) / (Time.time - realFrom); }
                        } if (Time.time - start > 90) Assert.Fail("Level " + n + " took too long"); }
                    g.Robot = null; yield return new WaitForSeconds(2.2f); yield return Shot("end" + n); table.Append(n).Append(",").Append(ms.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)).Append(",").Append(first).Append(",").Append(most).Append(",").Append(calls).Append(",").Append(bytes).Append(",").Append((longest * 1000).ToString("0", System.Globalization.CultureInfo.InvariantCulture)).Append("\n"); File.WriteAllText("Builds/Shots/measure.csv", table.ToString()); if (!bonus) Assert.That(slow, Is.InRange(.85f, 1.15f), "Level " + n + ": speed after the finish"); Assert.Less(Mathf.Abs(Mathf.DeltaAngle(0, g.View.Cam.transform.eulerAngles.z)), 1f, "Level " + n + ": camera is tilted"); Assert.IsTrue(sim.State == SimState.Won || sim.Level.Kind == LevelKind.Bonus, "Level " + n + " ended as " + sim.State);
                }
            }
            finally
            {
#if UNITY_EDITOR
                UnityEditor.EditorUtility.audioMasterMute = false;
#endif
                if (Find() is Game left) Object.DestroyImmediate(left.gameObject); // otherwise it saves the test progress when Unity stops
                if (File.Exists(keep)) { File.Copy(keep, save, true); File.Delete(keep); } else { File.Delete(save); File.Delete(save + ".bak"); }
                if (Directory.Exists(ghosts)) Directory.Delete(ghosts, true); if (Directory.Exists(keepGhosts)) Directory.Move(keepGhosts, ghosts);
            }
        }
    }
}
