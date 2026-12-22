import * as THREE from './three.module.min.js';
import { dotnet } from './framework/dotnet.js';
const rt = await dotnet.create(); const cfg = rt.getConfig(); const ex = await rt.getAssemblyExports(cfg.mainAssemblyName); rt.runMain?.();
export const api = ex.Api; export { THREE };
const lin = new Float32Array(256); for (let i = 0; i < 256; i++) { const c = i / 255; lin[i] = c <= .04045 ? c / 12.92 : ((c + .055) / 1.055) ** 2.4; }
export function geo(b) {
  const dv = new DataView(b.buffer, b.byteOffset, b.byteLength), nv = dv.getInt32(0, true), nt = dv.getInt32(4, true), buf = b.buffer.slice(b.byteOffset + 8, b.byteOffset + b.byteLength), g = new THREE.BufferGeometry();
  g.setAttribute('position', new THREE.BufferAttribute(new Float32Array(buf, 0, nv * 3), 3)); g.setAttribute('normal', new THREE.BufferAttribute(new Float32Array(buf, nv * 12, nv * 3), 3)); g.setIndex(new THREE.BufferAttribute(new Uint32Array(buf, nv * 24, nt), 1));
  const c8 = new Uint8Array(buf, nv * 24 + nt * 4, nv * 3), c = new Float32Array(nv * 3); for (let i = 0; i < c.length; i++) c[i] = lin[c8[i]]; g.setAttribute('color', new THREE.BufferAttribute(c, 3)); return g;
}
export function make(canvas, hi) {
  const r = new THREE.WebGLRenderer({ canvas, antialias: true, alpha: true, preserveDrawingBuffer: !!hi }); r.outputColorSpace = THREE.SRGBColorSpace;
  if (hi) { r.shadowMap.enabled = true; r.shadowMap.type = THREE.PCFSoftShadowMap; }
  const scene = new THREE.Scene(), root = new THREE.Group(); root.scale.z = -1; scene.add(root); const cam = new THREE.PerspectiveCamera(58, 1, .3, 700), mat = new THREE.MeshLambertMaterial({ vertexColors: true }), skyMat = new THREE.MeshBasicMaterial({ vertexColors: true, fog: false, depthWrite: false });
  const hemi = new THREE.HemisphereLight(0xffffff, 0x888888, 1.75), sun = new THREE.DirectionalLight(0xffffff, 2.0); scene.add(hemi, sun, sun.target); if (hi) { sun.castShadow = true; sun.shadow.mapSize.set(2048, 2048); Object.assign(sun.shadow.camera, { left: -26, right: 26, top: 40, bottom: -26, near: 1, far: 160 }); sun.shadow.bias = -.0006; sun.shadow.normalBias = .05; }
  const world = new THREE.Group(), pool = new THREE.Group(), sky = new THREE.Group(); root.add(world, pool, sky);
  const ball = new THREE.Group(), ballMesh = new THREE.Mesh(new THREE.SphereGeometry(.5, 40, 28), new THREE.MeshStandardMaterial({ roughness: .5 })); ball.add(ballMesh); const exm = new THREE.Mesh(new THREE.BufferGeometry(), mat); exm.scale.setScalar(.5); ball.add(exm); root.add(ball); if (hi) { ballMesh.castShadow = exm.castShadow = true; }
  const blob = new THREE.Mesh(new THREE.CircleGeometry(.55, 24), new THREE.MeshBasicMaterial({ color: 0x2a0c14, transparent: true, opacity: .28, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -4 })); if (!hi) root.add(blob);
  const named = k => geo(api.NamedMesh(k)), coinG = named('coin'), pw = ['p0', 'p1', 'p2'].map(named), lanG = named('lantern'), cache = new Map(), used = new Map(); let info, coins = [], powers = [], lantern, skyW = -1;
  const S = { r, scene, cam, root, ball, info: null };
  S.ball = (i, hd) => {
    const W = hd ? 2048 : 512, H = W / 2, t = api.BallTexture(i, W, H), d = new Uint8Array(W * H * 4); for (let k = 0; k < W * H; k++) { d[k * 4] = t[k * 3]; d[k * 4 + 1] = t[k * 3 + 1]; d[k * 4 + 2] = t[k * 3 + 2]; d[k * 4 + 3] = 255; }
    const tx = new THREE.DataTexture(d, W, H); tx.colorSpace = THREE.SRGBColorSpace; tx.magFilter = THREE.LinearFilter; tx.minFilter = THREE.LinearMipmapLinearFilter; tx.generateMipmaps = true; tx.wrapS = THREE.RepeatWrapping; tx.needsUpdate = true;
    const g = ballMesh.geometry, p = g.attributes.position, uv = g.attributes.uv; // own mapping so that +Z is the middle
    for (let k = 0; k < p.count; k++) { const seg = 41, col = k % seg, u = col / 40; const a = (u - .5) * 2 * Math.PI, y = p.getY(k) / .5, c = Math.sqrt(Math.max(0, 1 - y * y)); p.setXYZ(k, .5 * c * Math.sin(a), y * .5, .5 * c * Math.cos(a)); g.attributes.normal.setXYZ(k, c * Math.sin(a), y, c * Math.cos(a)); uv.setXY(k, u, Math.asin(Math.max(-1, Math.min(1, y))) / Math.PI + .5); }
    p.needsUpdate = uv.needsUpdate = g.attributes.normal.needsUpdate = true; const nf = api.BallInfo().split(';')[i].split(','); ballMesh.material.map = tx; ballMesh.material.side = THREE.DoubleSide; ballMesh.material.roughness = .75 - nf[1] * .55; ballMesh.material.metalness = nf[1] > .75 ? .35 : 0; ballMesh.material.emissive.set(0xffffff); ballMesh.material.emissiveMap = tx; ballMesh.material.emissiveIntensity = +nf[2] * .7 + .08; ballMesh.material.needsUpdate = true;
    exm.geometry.dispose(); exm.geometry = geo(api.BallExtra(i));
  };
  S.load = n => {
    info = S.info = JSON.parse(api.Load(n)); for (const c of [...world.children]) { if (c.geometry && !c.userData.keep) c.geometry.dispose(); world.remove(c); } const col = c => new THREE.Color(c);
    scene.fog = new THREE.Fog(info.fog, info.fs, info.fe); hemi.color = col(0xffffff).lerp(col(info.amb), .45); hemi.groundColor = col(info.amb).multiplyScalar(.75); sun.color = col(info.sun);
    for (let i = 0; i < info.track; i++) { const m = new THREE.Mesh(geo(api.TrackMesh(i)), mat); if (hi) { m.receiveShadow = true; m.castShadow = true; } world.add(m); } for (let i = 0; i < info.scenery; i++) { const m = new THREE.Mesh(geo(api.SceneryMesh(i)), mat); if (hi) m.receiveShadow = m.castShadow = true; world.add(m); }
    coins = []; for (let i = 0; i < info.coins.length; i += 3) { const m = new THREE.Mesh(coinG, mat); m.userData.keep = 1; m.position.set(...info.coins.slice(i, i + 3)); if (hi) m.castShadow = true; world.add(m); coins.push(m); }
    powers = []; for (let i = 0; i < info.powers.length; i += 4) { const m = new THREE.Mesh(pw[info.powers[i + 3]], mat); m.userData.keep = 1; m.position.set(...info.powers.slice(i, i + 3)); world.add(m); powers.push(m); }
    lantern = null; if (info.lantern.length) { lantern = new THREE.Mesh(lanG, mat); lantern.userData.keep = 1; lantern.position.set(...info.lantern); world.add(lantern); }
    if (skyW !== info.world) { sky.clear(); const m = new THREE.Mesh(named(String(info.world)), skyMat); m.renderOrder = -10; m.frustumCulled = false; sky.add(m); skyW = info.world; } return info;
  };
  const q = new THREE.Quaternion();
  S.frame = (dt, sx, sy, draw = true) => {
    const b = api.Frame(dt, sx, sy), f = new Float32Array(b.buffer.slice(b.byteOffset, b.byteOffset + b.byteLength)); let i = 0; const st = {}; ball.position.set(f[0], f[1], f[2]); ball.quaternion.set(f[3], f[4], f[5], f[6]);
    cam.position.set(f[7], f[8], -f[9]); cam.lookAt(f[10], f[11], -f[12]); cam.fov = f[13]; cam.updateProjectionMatrix(); sky.position.set(f[7], f[8] - 4, f[9]);
    [st.ground, st.state, st.progress, st.coins, st.total, st.mult, st.time, st.magnet, st.boost, st.shield, st.t, st.speed, st.stars, st.lantern] = f.slice(14, 28); i = 28; st.ev = []; const ne = f[i++]; for (let k = 0; k < ne; k++) st.ev.push([f[i++], f[i++]]);
    blob.position.set(f[0], f[1] - .48, f[2]); blob.rotation.x = Math.PI / 2; blob.material.side = THREE.DoubleSide; blob.visible = !!st.ground;
    used.clear(); for (const m of pool.children) m.visible = false; const n = f[i++]; for (let k = 0; k < n; k++, i += 12) { const key = f[i] + '_' + f[i + 1]; let c = cache.get(key); if (!c) cache.set(key, c = { g: geo(api.PartMesh(f[i], f[i + 1])), l: [] }); const u = used.get(key) || 0; used.set(key, u + 1); let m = c.l[u]; if (!m) { m = new THREE.Mesh(c.g, mat); if (hi) m.castShadow = m.receiveShadow = true; c.l.push(m); pool.add(m); } m.visible = true; m.position.set(f[i + 2], f[i + 3], f[i + 4]); m.quaternion.set(f[i + 5], f[i + 6], f[i + 7], f[i + 8]); m.scale.set(f[i + 9], f[i + 10], f[i + 11]); }
    const gone = api.Gone(); coins.forEach((m, k) => { m.visible = !gone[k]; m.rotation.y = st.t * 3 + k * .3; }); powers.forEach((m, k) => { m.visible = !gone[coins.length + k]; m.rotation.y = st.t * 2; m.scale.setScalar(1.25); }); if (lantern) { lantern.visible = !st.lantern; lantern.rotation.y = st.t * 1.5; }
    const sy1 = info.sy * Math.PI / 180, sp = info.sp * Math.PI / 180, c = cam.position; sun.target.position.set(f[0], f[1], -f[2] - 12); sun.position.copy(sun.target.position).add(new THREE.Vector3(Math.cos(sp) * Math.sin(sy1), Math.sin(sp), .5 * Math.cos(sp) * Math.cos(sy1)).multiplyScalar(70)); if (draw) r.render(scene, cam); return st;
  };
  S.size = (w, h, pr = 1) => { r.setPixelRatio(pr); r.setSize(w, h, false); cam.aspect = w / h; cam.updateProjectionMatrix(); }; S.exm = exm; S.ballMesh = ballMesh; return S;
}
