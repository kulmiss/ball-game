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
        static Game Find() { foreach (var g in Resources.FindObjectsOfTypeAll<Game>()) return g; return null; }

        [UnityTest, Timeout(600000)]
        public IEnumerator RobotFinishesALevelInEveryWorld()
        {
            // Pictures need a real window: without one Unity never reaches the end of a frame and the test would wait forever.
            if (Application.isBatchMode) Assert.Ignore("Run this test without -batchmode");
            Application.runInBackground = true;
#if UNITY_EDITOR
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1080, 2340, "Phone"); UnityEditor.EditorUtility.audioMasterMute = true;
#endif
            string save = Path.Combine(Application.persistentDataPath, "save.json"), keep = save + ".test-keep"; if (File.Exists(save)) File.Copy(save, keep, true);
            try
            {
                yield return new WaitForSeconds(1); var g = Find(); Assert.IsNotNull(g, "The game did not start"); Assert.AreEqual(Game.Mode.Menu, g.Now); yield return Shot("menu"); g.Data.Unlocked = 100;
                foreach (int n in new[] { 1, 4, 8, 9, 20, 25, 47, 67, 87 })
                {
                    g.Play(n); float t = 0; while (g.View.Sim.Level.Number != n || g.Now == Game.Mode.Menu) { yield return null; if ((t += Time.unscaledDeltaTime) > 20) Assert.Fail("Level " + n + " did not load"); } yield return null; yield return null; if (g.Now != Game.Mode.Playing) g.Begin();
                    var sim = g.View.Sim; var bot = new AutoPilot(sim, LevelBuilder.Build(n)); float start = Time.time; bool shot = false;
                    if (n == 1) { yield return new WaitForSeconds(.3f); yield return Shot("start-a"); yield return new WaitForSeconds(.5f); yield return Shot("start-b"); yield return new WaitForSeconds(1.2f); yield return Shot("start-c"); }
                    g.Robot = bot.Next; int tour = 1; bool hammer = false, jump = false, pads = false; float slow = 0, wonAt = 0, simFrom = 0, realFrom = 0;
                    while (g.Now == Game.Mode.Playing) { yield return null; if (!shot && sim.Progress > 0.35f) { shot = true; yield return Shot("level" + n); }
                        if (n < 9 && tour < 10 && sim.Progress > tour * .1f) yield return Shot("tour" + n + "-" + tour++);
                        if (n < 9 && !hammer) foreach (var o in sim.Level.Obstacles) if (o.Kind == ObstacleKind.Hammer && o.S - sim.Ball.S > 3 && o.S - sim.Ball.S < 9) { hammer = true; yield return Shot("hammer" + n); break; }
                        if (n < 9 && !jump && sim.State == SimState.Jumping) { jump = true; yield return Shot("jump" + n); }
                        if (sim.State == SimState.Won)
                        {
                            // From here the game runs without the robot, so its own slow motion counts.
                            g.Robot = null; if (wonAt == 0) wonAt = Time.time; if (n < 9 && !pads && Time.time - wonAt > 1.2f) { pads = true; yield return Shot("pads" + n); }
                            if (Time.time - wonAt > 1.6f) { if (realFrom == 0) { simFrom = sim.Time; realFrom = Time.time; } else slow = (sim.Time - simFrom) / (Time.time - realFrom); }
                        } if (Time.time - start > 90) Assert.Fail("Level " + n + " took too long"); }
                    g.Robot = null; yield return new WaitForSeconds(.5f); yield return Shot("end" + n); if (n < 9) Assert.That(slow, Is.InRange(.85f, 1.15f), "Level " + n + ": speed after the finish"); Assert.Less(Mathf.Abs(Mathf.DeltaAngle(0, g.View.Cam.transform.eulerAngles.z)), 1f, "Level " + n + ": camera is tilted"); Assert.IsTrue(sim.State == SimState.Won || sim.Level.Kind == LevelKind.Bonus, "Level " + n + " ended as " + sim.State);
                }
            }
            finally
            {
#if UNITY_EDITOR
                UnityEditor.EditorUtility.audioMasterMute = false;
#endif
                if (Find() is Game left) Object.DestroyImmediate(left.gameObject); // otherwise it saves the test progress when Unity stops
                if (File.Exists(keep)) { File.Copy(keep, save, true); File.Delete(keep); } else { File.Delete(save); File.Delete(save + ".bak"); }
            }
        }
    }
}
