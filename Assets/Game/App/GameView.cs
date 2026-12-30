using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using BallGame.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BallGame
{
    /// <summary>Draws one level: track, scenery, obstacles, coins and the ball.</summary>
    public sealed class GameView : MonoBehaviour
    {
        public Camera Cam; public Light Sun; public Transform Ball { get; private set; }
        public Sim Sim { get; private set; } public readonly CameraRig Rig = new CameraRig();
        Material _world, _worldNear, _glow, _sky, _ball, _fx, _shield; Transform _level, _pool, _skyT, _blob, _bubble; MeshRenderer _ballR; MeshFilter _extra; Mesh _coin; readonly Mesh[] _power = new Mesh[3]; Mesh _lanternM;
        readonly List<Mesh> _levelMeshes = new List<Mesh>(); readonly List<Transform> _coins = new List<Transform>(), _powers = new List<Transform>(); Transform _lantern; readonly List<Part> _parts = new List<Part>();
        sealed class Group { public Mesh Mesh; public readonly List<Transform> Items = new List<Transform>(); public readonly List<MeshRenderer> Looks = new List<MeshRenderer>(); public int Used; }
        readonly Dictionary<int, Group> _groups = new Dictionary<int, Group>(); readonly Dictionary<string, Mesh> _backs = new Dictionary<string, Mesh>(); Theme _theme; ParticleSystem _rain; Texture2D _paint; int _ballId = -1; ParticleSystem _spark, _trail, _confetti, _dust, _air; WorldMesh _scene; TrailRenderer _streak; readonly List<Renderer> _chunks = new List<Renderer>(); float _haze, _fireT, _dustT, _airT, _partyT, _rainT, _flyT; Color32 _dustC; TrailDef _trailDef;

        /// <summary>Loads everything that all levels share. It works in small steps, so that the splash screen keeps moving.</summary>
        public IEnumerator Setup()
        {
            var models = Resources.LoadAsync<TextAsset>("Models/models"); var pattern = Resources.LoadAsync<Texture2DArray>("Art/surfaces"); yield return models;
            if (!ModelBank.Loaded) { var file = models.asset as TextAsset; if (file == null) Debug.LogError("The models are missing"); else { var bytes = file.bytes; var job = Task.Run(() => ModelBank.Load(bytes)); while (!job.IsCompleted) yield return null; if (job.IsFaulted) throw job.Exception; } }
            yield return pattern; var surfaces = pattern.asset as Texture2DArray; if (surfaces != null) Shader.SetGlobalTexture("_LookSurfaces", surfaces); else Debug.LogError("Run Ball Game > Set up project: the surface patterns are not imported");
            Material Mat(string n) => new Material(Resources.Load<Shader>("Shaders/" + n)) { enableInstancing = n == "World" };
            _world = Mat("World"); _worldNear = Mat("World"); _worldNear.EnableKeyword("NEAR_FADE"); _glow = Mat("World"); _glow.SetFloat("_Glow", 0.35f); _sky = Mat("Sky"); _ball = Mat("Ball"); _fx = Mat("Fx"); _fx.mainTexture = UnityBridge.Dot; _shield = Mat("Fx"); _shield.color = new Color(0.45f, 0.75f, 1f, 0.3f);
            _coin = UnityBridge.ToMesh(Props.CoinMesh(), "Coin"); for (int i = 0; i < 3; i++) _power[i] = UnityBridge.ToMesh(Props.PowerMesh((PowerKind)i), "Power"); _lanternM = UnityBridge.ToMesh(Props.LanternPiece(), "Lantern");
            yield return null;
            _pool = New("Obstacles", transform); _skyT = Make("Sky", null, _sky, transform, false).transform;
            Ball = Make("Ball", UnityBridge.BallMesh(64, 40, 0.5f), _ball, transform, true).transform; _ballR = Ball.GetComponent<MeshRenderer>(); _extra = Make("Extra", null, _world, Ball, true).GetComponent<MeshFilter>(); _extra.transform.localScale = Vector3.one * 0.5f;
            var q = new Mesh(); q.SetVertices(new List<Vector3> { new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f) }); q.SetUVs(0, new List<Vector2> { Vector2.zero, Vector2.up, Vector2.one, Vector2.right }); q.SetColors(new List<Color32> { new Color32(42, 12, 20, 90), new Color32(42, 12, 20, 90), new Color32(42, 12, 20, 90), new Color32(42, 12, 20, 90) }); q.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0); q.RecalculateBounds();
            _blob = Make("Shadow", q, _fx, transform, false).transform; var bm = UnityBridge.BallMesh(20, 12, 0.72f); var cs = new Color32[bm.vertexCount]; for (int i = 0; i < cs.Length; i++) cs[i] = Color.white; bm.colors32 = cs; _bubble = Make("Shield", bm, _shield, transform, false).transform;
            _spark = Particles("Sparks", 0.45f, 0.6f, 5f, 0.6f); _dust = Particles("Dust", 0.5f, 0.8f, 0.9f, -0.05f); _air = Particles("Air", 0.16f, 3.2f, 0.35f, -0.01f); var star = new Material(_fx) { mainTexture = UnityBridge.Star }; _spark.GetComponent<ParticleSystemRenderer>().sharedMaterial = star; { var z = _dust.sizeOverLifetime; z.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .6f, 1, 1.6f)); var c = _dust.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) }); c.color = g; } _confetti = Particles("Confetti", 0.22f, 2.2f, 9f, 0.9f); { var m = _confetti.main; m.maxParticles = 300; m.gravityModifier = .8f; m.startRotation3D = true; var l = _confetti.limitVelocityOverLifetime; l.enabled = true; l.dampen = .06f; l.limit = 3.2f; var rt = _confetti.rotationOverLifetime; rt.enabled = true; rt.separateAxes = true; var z = _confetti.sizeOverLifetime; z.enabled = false; _confetti.GetComponent<ParticleSystemRenderer>().sharedMaterial = new Material(_fx) { mainTexture = Texture2D.whiteTexture }; } _trail = Particles("Trail", 0.35f, 0.7f, 0.4f, -0.05f);
            _fire = new Material(_fx) { mainTexture = UnityBridge.Ring }; _fire.SetFloat("_Dst", 1); _fire.SetFloat("_Pull", 2.5f); _flame = Particles("Flame", .8f, .4f, 0, 0); { var m = _flame.main; m.maxParticles = 90; var z = _flame.sizeOverLifetime; z.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, .7f), new Keyframe(.25f, 1), new Keyframe(1, .35f))); var r = _flame.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = new Material(_fx) { mainTexture = UnityBridge.Tongue }; r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = 1.8f; r.velocityScale = .02f; r.maxParticleSize = .3f; }
            { var c = _flame.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(new Color(1, .88f, .28f), 0), new GradientColorKey(new Color(1, .47f, .04f), .4f), new GradientColorKey(new Color(.9f, .28f, .02f), 1) }, new[] { new GradientAlphaKey(.95f, 0), new GradientAlphaKey(.7f, .4f), new GradientAlphaKey(0, 1) }); c.color = g; }
            var hm = new Mesh(); hm.SetVertices(new List<Vector3> { new Vector3(-.5f, -.5f, 0), new Vector3(-.5f, .5f, 0), new Vector3(.5f, .5f, 0), new Vector3(.5f, -.5f, 0) }); hm.SetUVs(0, new List<Vector2> { Vector2.zero, Vector2.up, Vector2.one, Vector2.right }); var hc = new Color32(255, 120, 30, 100); hm.SetColors(new List<Color32> { hc, hc, hc, hc }); hm.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0); hm.RecalculateBounds(); _halo = Make("Fire light", hm, _fire, transform, false).transform; _halo.gameObject.SetActive(false);
            _rain = Particles("Rain", .05f, .75f, 0, 0); { var m = _rain.main; m.maxParticles = 260; var z = _rain.sizeOverLifetime; z.enabled = false; var r = _rain.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .045f; r.lengthScale = 1; }
            _streak = New("Streak", transform).gameObject.AddComponent<TrailRenderer>(); _streak.sharedMaterial = new Material(_fx) { mainTexture = UnityBridge.Band }; _streak.alignment = LineAlignment.TransformZ; _streak.time = .34f; _streak.widthCurve = new AnimationCurve(new Keyframe(0, .8f), new Keyframe(1, .15f)); _streak.minVertexDistance = .15f; _streak.numCapVertices = 0; _streak.shadowCastingMode = ShadowCastingMode.Off; _streak.receiveShadows = false; _streak.emitting = false;
        }
        static Transform New(string n, Transform p) { var t = new GameObject(n).transform; t.SetParent(p, false); return t; }
        static GameObject Make(string n, Mesh m, Material mat, Transform p, bool shadow)
        { var g = New(n, p).gameObject; g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; return g; }
        ParticleSystem Particles(string n, float size, float life, float speed, float gravity)
        {
            var g = New(n, transform).gameObject; var p = g.AddComponent<ParticleSystem>(); p.Stop(); var m = p.main; m.playOnAwake = false; m.loop = false; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startSize = new ParticleSystem.MinMaxCurve(size * .6f, size); m.startLifetime = new ParticleSystem.MinMaxCurve(life * .6f, life); m.startSpeed = new ParticleSystem.MinMaxCurve(speed * .4f, speed); m.gravityModifier = gravity; m.maxParticles = 160;
            var e = p.emission; e.enabled = false; var s = p.shape; s.shapeType = ParticleSystemShapeType.Sphere; s.radius = 0.2f; var z = p.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 0)); var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = _fx; r.maxParticleSize = .06f; r.shadowCastingMode = ShadowCastingMode.Off; return p;
        }
        public void Burst(Vector3 p, int color, int n) { _spark.transform.position = p; var e = new ParticleSystem.EmitParams { startColor = UnityBridge.Rgb(color), applyShapeToPosition = true }; _spark.Emit(e, n); }
        /// <summary>Paper squares fly up on both sides of the ball and rain down.</summary>
        public void Cheer(Vector3 p)
        {
            int[] c = { 0xFFC421, 0xD8303A, 0x1F9A50, 0x1766C2, 0xF0458A, 0xFFFFFF }; var v = Sim.Ball.V.U(); v.y = 0; var fwd = v.sqrMagnitude > .1f ? v.normalized : Vector3.forward; var side = Vector3.Cross(Vector3.up, fwd);
            for (int i = 0; i < 120; i++)
            {
                float s = i % 2 == 0 ? 1 : -1; var e = new ParticleSystem.EmitParams { startColor = UnityBridge.Rgb(c[i % 6]), startSize = Random.Range(.13f, .27f), startLifetime = Random.Range(1.6f, 3f), applyShapeToPosition = false, rotation3D = new Vector3(Random.Range(0, 360), Random.Range(0, 360), Random.Range(0, 360)), angularVelocity3D = new Vector3(Random.Range(-400, 400), Random.Range(-400, 400), Random.Range(-200, 200)) };
                e.position = p + side * (s * Random.Range(2.6f, 3.4f)) + fwd * Random.Range(2f, 6f) + Vector3.down * .3f; e.velocity = Vector3.up * Random.Range(5.5f, 11f) - side * (s * Random.Range(-2.5f, 3.5f)) + fwd * Random.Range(-1.5f, 4f) + v * .55f; _confetti.Emit(e, 1);
            }
        }

        public void SetBall(int id)
        {
            if (id == _ballId) return; _ballId = id; if (_paint != null) Destroy(_paint); _paint = UnityBridge.BallTexture(id, 512); var b = Balls.All[id]; _ball.mainTexture = _paint; _ball.SetFloat("_Shine", b.Shine); _ball.SetFloat("_Glow", b.Glow * 0.8f);
            if (_extra.sharedMesh != null) Destroy(_extra.sharedMesh); _extra.sharedMesh = null; if (b.Extra != null) { var m = new MeshData(); b.Extra(m); _extra.sharedMesh = UnityBridge.ToMesh(m, "Extra"); }
        }
        public void SetTrail(string id) { _trailDef = null; foreach (var t in Progress.Trails) if (t.Id == id && t.Price > 0) _trailDef = t; }

        /// <summary>A level as numbers. This is the slow part of loading, and it needs nothing from Unity.</summary>
        sealed class Made
        {
            public readonly LevelData Level; public readonly WorldMesh World; public readonly Theme Theme; public readonly UnityBridge.Raw Back; public readonly List<UnityBridge.Raw> Track = new List<UnityBridge.Raw>(), Scenery = new List<UnityBridge.Raw>();
            public Made(int number, HashSet<string> backs)
            {
                Level = LevelBuilder.Build(number); World = new WorldMesh(Level); Theme = Theme.For(Level); foreach (var d in World.Track) Track.Add(new UnityBridge.Raw(d)); foreach (var d in World.Scenery) Scenery.Add(new UnityBridge.Raw(d));
                if (!backs.Contains(Theme.Key)) Back = new UnityBridge.Raw(WorldMesh.Backdrop(Theme, Level.World));
            }
        }
        /// <summary>Loads a level while the picture keeps moving. done goes from 0 to 1.</summary>
        public IEnumerator Load(int number, System.Action<float> done)
        {
            var backs = new HashSet<string>(_backs.Keys); var job = Task.Run(() => new Made(number, backs)); float k = 0; while (!job.IsCompleted) { done(k += (.5f - k) * .06f); yield return null; } if (job.IsFaulted) throw job.Exception;
            var steps = Show(job.Result, number); int n = 0; float from = Time.realtimeSinceStartup; while (steps.MoveNext()) { n++; if (Time.realtimeSinceStartup - from < .009f) continue; done(Mathf.Min(1, .5f + n * .012f)); yield return null; from = Time.realtimeSinceStartup; } done(1);
        }
        IEnumerator Show(Made made, int number)
        {
            if (_level != null) Destroy(_level.gameObject); foreach (var m in _levelMeshes) Destroy(m); _levelMeshes.Clear(); _coins.Clear(); _powers.Clear(); _chunks.Clear(); _lantern = null;
            var lv = made.Level; Sim = new Sim(lv); var w = _scene = made.World; _level = New("Level " + number, transform); var th = _theme = made.Theme; Sim.Ground = w.LandAt; Sim.Water = w.WaterAt; Sim.PushOut = w.PushOut; Sim.Animal = w.AnimalAt;
            void Add(string n, UnityBridge.Raw d) { if (d.Empty) return; var m = d.Make(n); _levelMeshes.Add(m); _chunks.Add(Make(n, m, _world, _level, true).GetComponent<Renderer>()); }
            foreach (var d in made.Track) { Add("Track", d); yield return null; } foreach (var d in made.Scenery) { Add("Scenery", d); yield return null; }
            foreach (var c in lv.Coins) { var t = Make("Coin", _coin, _glow, _level, false).transform; t.position = c.P.U(); _coins.Add(t); }
            foreach (var c in lv.Powers) { var t = Make("Power", _power[(int)c.Kind], _glow, _level, false).transform; t.position = c.P.U(); t.localScale = Vector3.one * 1.25f; _powers.Add(t); }
            if (lv.Lantern is System.Numerics.Vector3 l) { _lantern = Make("Lantern", _lanternM, _glow, _level, false).transform; _lantern.position = l.U(); }
            yield return null; if (!_backs.TryGetValue(th.Key, out var back)) _backs[th.Key] = back = made.Back.Make("Backdrop"); _skyT.GetComponent<MeshFilter>().sharedMesh = back; _rain.Clear(); yield return null;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = UnityBridge.Rgb(th.Fog); Haze(); RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight; Color amb = UnityBridge.Rgb(th.Ambient); RenderSettings.ambientSkyColor = Color.Lerp(Color.white, amb, .45f) * .62f; RenderSettings.ambientEquatorColor = Color.Lerp(Color.white, amb, .75f) * .52f; RenderSettings.ambientGroundColor = amb * .42f;
            Sun.color = UnityBridge.Rgb(th.SunLight); Sun.intensity = 0.64f; Look(th); _haze = th.FogEnd + 5; _dustC = UnityBridge.Rgb(new[] { 0xE8C48A, 0xF4E3BE, 0xD9C2A8, 0xC9B8E0, 0xFFFFFF }[lv.World], 110); Sun.transform.rotation = Quaternion.Euler(th.SunPitch, 180 - th.SunYaw, 0); Cam.clearFlags = CameraClearFlags.SolidColor; Cam.backgroundColor = UnityBridge.Rgb(th.Fog); Cam.farClipPlane = 520; Rig.Snap(true); var all = Prepare(); while (all.MoveNext()) yield return null;
        }
        /// <summary>Draws each look once behind the splash screen. The phone gets its shaders ready there and not in the middle of a level.</summary>
        public IEnumerator Warm()
        {
            var box = New("Warm", transform); MenuCamera(0); Draw(1, 0, false); int n = 0; foreach (var m in new[] { _worldNear, _worldNear, _glow, _fx, _shield, _ball }) { var t = Make("Look", _coin, m, box, true).transform; t.localScale = Vector3.one * .02f; t.position = Cam.transform.position + Cam.transform.forward * 2 + Cam.transform.right * (.03f * n++); }
            var at = new ParticleSystem.EmitParams { position = Cam.transform.position + Cam.transform.forward * 2, velocity = Vector3.zero, startSize = .01f, startLifetime = .1f }; foreach (var p in new[] { _spark, _dust, _air, _rain, _confetti, _trail, _flame }) p.Emit(at, 1);
            yield return null; yield return null; Destroy(box.gameObject);
        }

        /// <summary>Hands the light of a world to the shaders.</summary>
        static void Look(Theme th)
        {
            Color amb = UnityBridge.Rgb(th.Ambient), sky = Color.Lerp(Color.white, amb.linear, .45f) * .557f, low = amb.linear * .418f; Shader.SetGlobalVector("_LookAmbTop", sky); Shader.SetGlobalVector("_LookAmbLow", low);
            Shader.SetGlobalVector("_LookSkyTop", ((Color)UnityBridge.Rgb(th.SkyTop)).linear); Shader.SetGlobalVector("_LookSkyLow", ((Color)UnityBridge.Rgb(th.SkyLow)).linear);
        }
        /// <summary>Water flies up where the ball falls in.</summary>
        public void Splash(Vector3 p) { for (int i = 0; i < 36; i++) { float a = Random.value * 6.28f, w = Random.Range(1f, 4f); _spark.Emit(new ParticleSystem.EmitParams { position = p, velocity = new Vector3(Mathf.Cos(a) * w, Random.Range(4f, 10f), Mathf.Sin(a) * w), startColor = i % 3 == 0 ? new Color32(255, 255, 255, 255) : new Color32(150, 222, 246, 255), startSize = Random.Range(.25f, .5f), startLifetime = .9f }, 1); } }
        /// <summary>A soft cloud of dust under the ball.</summary>
        public void Puff(Vector3 p, int n) { _dust.transform.position = p + Vector3.down * 0.4f; _dust.Emit(new ParticleSystem.EmitParams { startColor = _dustC, applyShapeToPosition = true }, n); }

        Transform _ghostT; Material _ghostM; Ghost _race; Vector3 _ghostWas;
        /// <summary>Shows the best run as a see-through ball, or nothing.</summary>
        public void Race(Ghost g)
        {
            _race = g; if (g == null) { if (_ghostT != null) _ghostT.gameObject.SetActive(false); return; }
            if (_ghostT == null) { var m = UnityBridge.BallMesh(28, 16, 0.5f); var c = new Color32[m.vertexCount]; for (int i = 0; i < c.Length; i++) c[i] = Color.white; m.colors32 = c; _ghostM = new Material(_fx); _ghostT = Make("Ghost", m, _ghostM, transform, false).transform; _ghostT.gameObject.SetActive(false); }
            _ghostM.mainTexture = _paint; _ghostT.rotation = Quaternion.identity; _ghostWas = g.At(0).U();
        }
        void DrawGhost(float k, Vector3 ball)
        {
            if (_race == null) return; float t = Sim.PlayTime - (1 - k) * Sim.Dt; bool on = Sim.State == SimState.Rolling && t < _race.Time; if (_ghostT.gameObject.activeSelf != on) _ghostT.gameObject.SetActive(on); if (!on) return;
            var p = _race.At(t).U(); var d = p - _ghostWas; _ghostWas = p; _ghostT.position = p; if (d.sqrMagnitude > 1e-8f) _ghostT.rotation = Quaternion.AngleAxis(d.magnitude / .5f * Mathf.Rad2Deg, Vector3.Cross(Vector3.up, d.normalized)) * _ghostT.rotation;
            _ghostM.color = new Color(1.5f, 1.8f, 2.1f, .62f * Mathf.Clamp01((Vector3.Distance(p, ball) - .5f) / 1.6f));   // fades away where it would cover the player's ball
        }

        float _now;
        /// <summary>Shows the current state. k is how far we are between two physics steps.</summary>
        public void Draw(float k, float dt, bool followCamera)
        {
            var p = System.Numerics.Vector3.Lerp(Sim.PrevP, Sim.Ball.P, k); DrawGhost(k, p.U()); Ball.SetPositionAndRotation(p.U(), Sim.SeenSpin.U()); float size = Sim.SeenSize / Sim.R; Ball.localScale = Vector3.one * size;
            if (followCamera) { Rig.Update(Sim, p, dt); Cam.transform.position = Rig.Pos.U(); Cam.transform.rotation = Quaternion.LookRotation(Rig.Look.U() - Rig.Pos.U(), Rig.UpDir.U()); Cam.fieldOfView = Rig.Fov; }
            _skyT.position = Cam.transform.position - Vector3.up * 4; var f = Sim.Level.At(Sim.Ball.S);
            _blob.gameObject.SetActive(Sim.Ball.Grounded); _blob.SetPositionAndRotation(p.U() - f.U.U() * (Sim.SeenSize - .025f), f.Rot.U()); _blob.localScale = Vector3.one * (1.35f * size); _bubble.gameObject.SetActive(Sim.Shield || Sim.GhostT > 0.4f); _bubble.position = p.U(); _bubble.localScale = Vector3.one * size;
            for (int i = 0; i < _coins.Count; i++) Pick(_coins[i], Sim.CoinGone[i], Sim.Level.Coins[i].S, Sim.SeenTime * 170 + i * 17, 1); for (int i = 0; i < _powers.Count; i++) Pick(_powers[i], Sim.PowerGone[i], Sim.Level.Powers[i].S, Sim.SeenTime * 110, 1.25f);
            if (_lantern != null) Pick(_lantern, Sim.GotLantern, Sim.Level.LanternS, Sim.SeenTime * 85, 1);
            foreach (var g in _groups.Values) g.Used = 0; _parts.Clear(); Critters.Scene(Sim, _scene, _now += dt, _parts); float far = Cam.transform.position.z + _haze * Far; foreach (var c in _chunks) { bool on = c.bounds.min.z < far; if (c.enabled != on) c.enabled = on; }
            // Obstacles behind the ball dissolve in front of the camera. The chasing boss stays solid.
            { var eye = Cam.transform; _eye = eye.position; _eyeDir = eye.forward; float deep = Vector3.Dot(p.U() - _eye, _eyeDir); _fadeTo = Sim.State == SimState.Rolling ? deep + 1 : -1e9f; Shader.SetGlobalFloat(NearBall, deep); }
            foreach (var q in _parts) Place(q); foreach (var g in _groups.Values) for (int i = g.Used; i < g.Items.Count; i++) if (g.Items[i].gameObject.activeSelf) g.Items[i].gameObject.SetActive(false);
            if (dt > 0 && Sim.State == SimState.Rolling && Sim.Ball.Grounded && (_dustT += dt * Sim.Ball.V.Length() * 2.6f) > 1) { _dustT = 0; if (Sim.Ball.V.Length() > 6) { _dust.transform.position = p.U() + new Vector3((Random.value < .5f ? -.34f : .34f) * size, .2f - Sim.Size, 0); var q = _dustC; q.a = 46; _dust.Emit(new ParticleSystem.EmitParams { startColor = q, startSize = .22f, applyShapeToPosition = true }, 1); } }
            if (_theme.Rain && dt > 0)
            {
                // Rain falls as long drops around the camera and leans with the wind.
                var c = Cam.transform.position; _rainT += dt * 230; for (; _rainT > 1; _rainT--) _rain.Emit(new ParticleSystem.EmitParams { position = c + new Vector3(Random.Range(-13f, 13f) - Sim.Gust * 4, Random.Range(6f, 9f), Random.Range(1f, 32f)), velocity = new Vector3(Sim.Gust * 11, -21, 0), startColor = new Color32(212, 230, 244, 120), startLifetime = .75f, startSize = .035f }, 1);
            }
            if (_theme.Flies && dt > 0 && (_flyT += dt * 9) > 1) { _flyT = 0; _air.Emit(new ParticleSystem.EmitParams { position = p.U() + new Vector3(Random.Range(-10f, 10f), Random.Range(0f, 3.5f), Random.Range(4f, 30f)), startSize = .3f, startLifetime = 2.6f, startColor = Random.value < .5f ? new Color32(255, 240, 138, 255) : new Color32(200, 255, 138, 255) }, 1); }
            if (!_theme.Rain && dt > 0 && (_airT += dt * 14) > 1) { _airT = 0; _air.transform.position = p.U() + new Vector3(Random.Range(-11f, 11f), Random.Range(1f, 7f), Random.Range(4f, 30f)); _air.Emit(new ParticleSystem.EmitParams { startColor = new Color32(255, 243, 184, 230), applyShapeToPosition = true }, 1); }
            if (dt > 0 && Sim.State == SimState.Won && (_partyT += dt * 5) > 1)
            {
                _partyT = 0; int[] c = { 0xFFC421, 0xF0458A, 0x3FB8FF, 0x5BE07A }; Burst(p.U() + new Vector3(Random.Range(-7f, 7f), Random.Range(4f, 8f), Random.Range(-7f, 7f)), c[Random.Range(0, 4)], 22);
            }
            float speed = Sim.Ball.V.Length(); 
            // A smooth streak of light behind a fast ball. It is one ribbon, so it has no gaps on a slow phone.
            Burn(p.U(), size, dt);
            bool fast = _trailDef == null && Sim.FireT <= 0 && Sim.Size < .55f && speed > 11 && (Sim.State == SimState.Rolling || Sim.State == SimState.Jumping); { var way = speed > .5f ? Sim.Ball.V.U().normalized : f.F.U(); var up = f.U.U(); _streak.transform.SetPositionAndRotation(p.U() - way * .3f - up * .42f, Quaternion.LookRotation(-up, way)); } if (Sim.State == SimState.Ready) _streak.Clear(); _streak.emitting = fast;
            { var c = Sim.BoostT > 0 ? new Color(.5f, .91f, 1f) : new Color(1f, .87f, .5f); c.a = Mathf.Clamp01((speed - 11) * .07f) * .55f; _streak.startColor = c; c.a = 0; _streak.endColor = c; }
            if (_trailDef != null && Sim.State != SimState.Ready && speed > 4 && dt > 0) { _trail.transform.position = p.U() - Sim.Ball.V.U().normalized * 0.35f; _trail.Emit(new ParticleSystem.EmitParams { startColor = _trailDef.Id == "rainbow" ? Color.HSVToRGB(Sim.Time * .7f % 1f, .75f, 1f) : (Color)Color32.Lerp(UnityBridge.Rgb(_trailDef.ColorA), UnityBridge.Rgb(_trailDef.ColorB), Random.value), applyShapeToPosition = true }, 1); }
        }
        ParticleSystem _flame; Transform _halo; Material _fire;
        /// <summary>Soft tongues of fire that stream back from a burning ball, and a warm light around it.</summary>
        void Burn(Vector3 p, float size, float dt)
        {
            bool on = Sim.FireT > 0 && Sim.State != SimState.Fell; if (_halo.gameObject.activeSelf != on) _halo.gameObject.SetActive(on); if (!on) return; var v = Sim.Ball.V.U(); float strong = Mathf.Clamp01(Sim.FireT * 1.5f);
            _halo.SetPositionAndRotation(p, Cam.transform.rotation); _fire.color = new Color(1, 1, 1, strong); _halo.localScale = Vector3.one * (size * (2.5f + .25f * Mathf.Sin(_now * 21) + .15f * Mathf.Sin(_now * 37)));
            for (_fireT = Mathf.Min(6, _fireT + dt * 170 * strong); _fireT > 1; _fireT--)
            {
                var d = Random.onUnitSphere; d.y = d.y * .8f + .2f; float near = Vector3.Dot(d, Cam.transform.forward); if (near < 0) d -= Cam.transform.forward * near; var back = v.sqrMagnitude > 1 ? v.normalized : Vector3.forward;
                _flame.Emit(new ParticleSystem.EmitParams { position = p + d * (.52f * size) + back * (1.15f * size) + Vector3.up * (.1f * size), velocity = v * .86f - back * (1.6f * size) + d * (.7f * size) + Vector3.up * (1.5f * size), startSize = Random.Range(.32f, .62f) * size, startLifetime = Random.Range(.2f, .42f), startColor = Color.white }, 1);
            }
        }
        /// <summary>Coins, powers and the lantern piece turn. Far away they grow in softly.</summary>
        void Pick(Transform t, bool gone, float s, float spin, float size) { bool on = !gone && s > Sim.Ball.S - 12 && s < Sim.Ball.S + 120; if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); if (!on) return; t.rotation = Quaternion.Euler(0, spin, 0); t.localScale = Vector3.one * (size * Mathf.Clamp((Sim.Ball.S + 120 - s) / 15, .02f, 1)); }
        static readonly int NearBall = Shader.PropertyToID("_NearBall"); Vector3 _eye, _eyeDir; float _fadeTo;
        void Grow(Group g, string name) { var made = Make(name, g.Mesh, _world, _pool, true); g.Items.Add(made.transform); g.Looks.Add(made.GetComponent<MeshRenderer>()); }
        /// <summary>Makes every obstacle and animal of the level before it starts. Making them when they first appear stops the picture for a moment.</summary>
        IEnumerator Prepare()
        {
            // Also the basket and the pieces of what a giant smashes.
            var s = new Sim(Sim.Level) { Time = 1 }; foreach (var o in s.Level.Obstacles) if (s.Level.FormAt(o.S) == Form.Giant && o.Kind != ObstacleKind.Pots) o.Break(.9f, System.Numerics.Vector3.Zero); var need = new Dictionary<int, int>(); float end = Sim.Level.FinishS;
            for (float at = 0; at < end + 30; at += 20)
            {
                s.Ball.S = Mathf.Min(at, end); s.Ball.P = s.Level.At(s.Ball.S).P; s.Form = s.Level.FormAt(s.Ball.S); s.Size = Sim.SizeOf(s.Form); _parts.Clear(); Critters.Scene(s, _scene, at * .1f, _parts); need.Clear();
                foreach (var q in _parts)
                {
                    if (q.Scale.X == 0) continue; int key = (int)q.Mesh * 4096 + q.Variant; if (!_groups.TryGetValue(key, out var g)) { _groups[key] = g = new Group { Mesh = UnityBridge.ToMesh(Props.For(q.Mesh, q.Variant), q.Mesh.ToString()) }; yield return null; }
                    need.TryGetValue(key, out int n); need[key] = ++n; if (g.Items.Count < n) { Grow(g, q.Mesh.ToString()); g.Items[g.Items.Count - 1].gameObject.SetActive(false); }
                }
                yield return null;
            }
            foreach (var o in s.Level.Obstacles) o.Reset(); _parts.Clear();
        }
        /// <summary>Turns the looks for strong phones on or off: glow, deeper surfaces, brighter lamps.</summary>
        public void Fine(bool on)
        {
            if (on) Shader.EnableKeyword("LOOK_FINE"); else Shader.DisableKeyword("LOOK_FINE"); Shader.SetGlobalFloat("_LookGlow", on ? 2.1f : 1.12f); (_shine ??= new Glow(Cam, transform)).On(on);
            var c = on ? new Color(1.7f, 1.7f, 1.7f, 1) : Color.white; _spark.GetComponent<ParticleSystemRenderer>().sharedMaterial.color = c;
        }
        Glow _shine;
        void Place(in Part q)
        {
            if (q.Scale.X == 0) return;
            int key = (int)q.Mesh * 4096 + q.Variant; if (!_groups.TryGetValue(key, out var g)) _groups[key] = g = new Group { Mesh = UnityBridge.ToMesh(Props.For(q.Mesh, q.Variant), q.Mesh.ToString()) };
            if (g.Used == g.Items.Count) Grow(g, q.Mesh.ToString());
            var look = !q.Solid && Vector3.Dot(q.P.U() - _eye, _eyeDir) < _fadeTo ? _worldNear : _world; var r = g.Looks[g.Used]; if (r.sharedMaterial != look) r.sharedMaterial = look; var t = g.Items[g.Used++]; if (!t.gameObject.activeSelf) t.gameObject.SetActive(true); t.SetPositionAndRotation(q.P.U(), q.Q.U()); t.localScale = q.Scale.U();
        }
        /// <summary>The slow camera behind the main menu.</summary>
        /// <summary>True while the ball shop is open: the camera comes close and shows the ball above the list.</summary>
        public bool ShopLook;
        /// <summary>How far the world is drawn. 1 is up to where the haze hides it.</summary>
        public float Far { get => _far; set { _far = value; if (_theme != null) Haze(); } }
        float _far = 1, _shopK;
        /// <summary>On a weak phone the haze comes closer too. Otherwise the world would appear in pieces in front of it.</summary>
        void Haze() { RenderSettings.fogStartDistance = _theme.FogStart * _far; RenderSettings.fogEndDistance = _theme.FogEnd * _far; }
        public void MenuCamera(float t)
        {
            _shopK = Mathf.MoveTowards(_shopK, ShopLook ? 1 : 0, Time.deltaTime * 3.5f); float z = Mathf.SmoothStep(0, 1, _shopK);
            var f = Sim.Level.At(Sim.Ball.S); float a = Mathf.Sin(t * .25f) * .5f; var dir = (f.F.U() * Mathf.Cos(a) + f.R.U() * Mathf.Sin(a)).normalized; var b = Ball.position;
            Cam.transform.position = b - dir * Mathf.Lerp(5.2f, 4.1f, z) + Vector3.up * Mathf.Lerp(1.6f, .85f, z); Cam.transform.rotation = Quaternion.LookRotation(Vector3.Lerp(b + dir * 2f + Vector3.up * 0.2f, b + Vector3.down * .86f, z) - Cam.transform.position); Cam.fieldOfView = 55; Ball.rotation = Quaternion.Euler(0, 180 + Mathf.Lerp(Mathf.Sin(t * .8f) * 28, Mathf.Sin(t * 1.1f) * 70, z) + Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, 0);
        }
    }
}
