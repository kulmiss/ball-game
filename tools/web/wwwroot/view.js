import * as THREE from './three.module.min.js';
import { dotnet } from './framework/dotnet.js';
const rt = await dotnet.create(); const cfg = rt.getConfig(); const ex = await rt.getAssemblyExports(cfg.mainAssemblyName); rt.runMain?.();
export const api = ex.Api;
api.Models(new Uint8Array(await (await fetch('./look/models.bin')).arrayBuffer())); export { THREE };
// The surface patterns: colour and gloss come as two small pictures, one square per surface, top to bottom.
const pix = async f => { const im = await createImageBitmap(await (await fetch(f)).blob()), c = document.createElement('canvas'); c.width = im.width; c.height = im.height; const x = c.getContext('2d', { willReadFrequently: true }); x.drawImage(im, 0, 0); return x.getImageData(0, 0, c.width, c.height); };
const [pc, pg] = await Promise.all([pix('./look/surface-color.jpg'), pix('./look/surface-gloss.jpg')]), SZ = pc.width, layers = pc.height / SZ, sd = new Uint8Array(SZ * SZ * layers * 4);
for (let l = 0; l < layers; l++) for (let y = 0; y < SZ; y++) for (let x = 0; x < SZ; x++) { const a = ((l * SZ + SZ - 1 - y) * SZ + x) * 4, b = ((l * SZ + y) * SZ + x) * 4; sd[b] = pc.data[a]; sd[b + 1] = pc.data[a + 1]; sd[b + 2] = pc.data[a + 2]; sd[b + 3] = pg.data[a]; }
const surf = new THREE.DataArrayTexture(sd, SZ, SZ, layers); surf.wrapS = surf.wrapT = THREE.RepeatWrapping; surf.magFilter = THREE.LinearFilter; surf.minFilter = THREE.LinearMipmapLinearFilter; surf.generateMipmaps = true; surf.anisotropy = 4; surf.needsUpdate = true;
export const U = { uSurf: { value: surf }, uTime: { value: 0 }, uTop: { value: new THREE.Color() }, uLow: { value: new THREE.Color() }, uSun: { value: new THREE.Vector3(0, 1, 0) }, uSunC: { value: new THREE.Color() } };
/** The same look as World.shader in Unity: pattern, sway, sky reflection, sun glint and richer colour. */
export function dress(mat, isBall) {
  mat.onBeforeCompile = s => {
    Object.assign(s.uniforms, U); const v = 'varying vec3 vWp;\n' + (isBall ? '' : 'varying vec2 vSu;\nflat varying float vSl;\n');
    s.vertexShader = v + (isBall ? '' : 'attribute vec2 su;\nattribute float sa;\n') + 'uniform float uTime;\n' + s.vertexShader.replace('#include <begin_vertex>', '#include <begin_vertex>\n' + (isBall ? '' : `vSu = su; vSl = floor(sa / 32.); float sw = (sa - vSl * 32.) / 31.; vec3 wq = (modelMatrix * vec4(position, 1.)).xyz; transformed.x += sw * .16 * (sin(uTime * 1.9 + wq.x * .35 + wq.z * .25) + .4 * sin(uTime * 4.3 + wq.x * 1.3)); transformed.z += sw * .07 * sin(uTime * 1.4 + wq.x * .5);`) + 'vWp = (modelMatrix * vec4(transformed, 1.)).xyz;');
    s.fragmentShader = v + 'precision highp sampler2DArray; uniform sampler2DArray uSurf; uniform vec3 uTop, uLow, uSun, uSunC; float gloss;\n' + s.fragmentShader.replace('#include <color_fragment>', '#include <color_fragment>\n' + (isBall ? 'gloss = .62;' : 'vec4 sx = texture(uSurf, vec3(vSu, vSl)); diffuseColor.rgb *= sx.rgb * 2.; gloss = sx.a;')).replace('#include <opaque_fragment>', `
      vec3 wn = inverseTransformDirection(normalize(normal), viewMatrix), wv = normalize(cameraPosition - vWp), rf = reflect(-wv, wn); float nv = max(dot(wn, wv), 0.), fr = pow(1. - nv, 5.);
      vec3 skyc = mix(uLow, uTop, smoothstep(-.05, .75, rf.y)); skyc = mix(vec3(.30, .20, .10), skyc, smoothstep(-.25, .05, rf.y)); float rs = max(dot(rf, uSun), 0.), lit = clamp(dot(reflectedLight.directDiffuse, vec3(.4)) * 2., 0., 1.);
      outgoingLight = mix(outgoingLight, skyc, gloss * (.10 + .55 * fr)); outgoingLight += uSunC * gloss * lit * (pow(rs, 18.) * .35 + pow(rs, 160.) * 1.6); outgoingLight += uLow * pow(1. - nv, 3.) * .07;
      float lu = dot(outgoingLight, vec3(.3, .6, .1)); outgoingLight = max(vec3(0.), mix(vec3(lu), outgoingLight, 1.14));
      #include <opaque_fragment>`);
  }; mat.customProgramCacheKey = () => 'dress' + !!isBall; return mat;
}
const lin = new Float32Array(256); for (let i = 0; i < 256; i++) { const c = i / 255; lin[i] = c <= .04045 ? c / 12.92 : ((c + .055) / 1.055) ** 2.4; }
export function geo(b) {
  const dv = new DataView(b.buffer, b.byteOffset, b.byteLength), nv = dv.getInt32(0, true), nt = dv.getInt32(4, true), buf = b.buffer.slice(b.byteOffset + 8, b.byteOffset + b.byteLength), g = new THREE.BufferGeometry();
  g.setAttribute('position', new THREE.BufferAttribute(new Float32Array(buf, 0, nv * 3), 3)); g.setAttribute('normal', new THREE.BufferAttribute(new Float32Array(buf, nv * 12, nv * 3), 3)); g.setIndex(new THREE.BufferAttribute(new Uint32Array(buf, nv * 24, nt), 1));
  const c8 = new Uint8Array(buf, nv * 24 + nt * 4, nv * 3), c = new Float32Array(nv * 3); for (let i = 0; i < c.length; i++) c[i] = lin[c8[i]]; g.setAttribute('color', new THREE.BufferAttribute(c, 3));
  const o = nv * 27 + nt * 4; g.setAttribute('su', new THREE.BufferAttribute(new Float32Array(buf.slice(o, o + nv * 8)), 2)); g.setAttribute('sa', new THREE.BufferAttribute(new Uint8Array(buf, o + nv * 8, nv), 1)); return g;
}
export function make(canvas, shots) {
  const hi = true;
  const r = new THREE.WebGLRenderer({ canvas, antialias: true, alpha: true, preserveDrawingBuffer: !!shots }); r.outputColorSpace = THREE.SRGBColorSpace;
  if (hi) { r.shadowMap.enabled = true; r.shadowMap.type = THREE.PCFSoftShadowMap; }
  const scene = new THREE.Scene(), root = new THREE.Group(); root.scale.z = -1; scene.add(root); const cam = new THREE.PerspectiveCamera(58, 1, .3, 700), mat = dress(new THREE.MeshLambertMaterial({ vertexColors: true })), skyMat = new THREE.MeshBasicMaterial({ vertexColors: true, fog: false, depthWrite: false });
  const hemi = new THREE.HemisphereLight(0xffffff, 0x888888, 1.75), sun = new THREE.DirectionalLight(0xffffff, 2.0); scene.add(hemi, sun, sun.target); if (hi) { sun.castShadow = true; sun.shadow.mapSize.set(shots ? 2048 : 1536, shots ? 2048 : 1536); Object.assign(sun.shadow.camera, { left: -26, right: 26, top: 40, bottom: -26, near: 1, far: 160 }); sun.shadow.bias = -.0006; sun.shadow.normalBias = .05; }
  // Dust, sparkles, confetti and light specks in the air: one cloud of points.
  const NP = 420, pt = [], pg0 = new THREE.BufferGeometry(), pp = new Float32Array(NP * 3), pc0 = new Float32Array(NP * 4), ps = new Float32Array(NP); for (let i = 0; i < NP; i++) pt.push({ life: 0 }); let pn = 0;
  pg0.setAttribute('position', new THREE.BufferAttribute(pp, 3)); pg0.setAttribute('pc', new THREE.BufferAttribute(pc0, 4)); pg0.setAttribute('ps', new THREE.BufferAttribute(ps, 1));
  const dots = new THREE.Points(pg0, new THREE.ShaderMaterial({ transparent: true, depthWrite: false, uniforms: { h: { value: 800 } }, vertexShader: 'attribute vec4 pc; attribute float ps; uniform float h; varying vec4 c; void main(){ c = pc; vec4 m = modelViewMatrix * vec4(position, 1.); gl_Position = projectionMatrix * m; gl_PointSize = abs(ps) * h / -m.z; if (ps < 0.) c.a += 2.; }', fragmentShader: 'varying vec4 c; void main(){ vec2 p = gl_PointCoord * 2. - 1.; float a; if (c.a >= 4.) { float w = c.a - 5.; a = step(abs(p.x * .8 + p.y * .6), .75) * step(abs(p.y * .8 - p.x * .6), .45) * clamp((1. - w) * 6., 0., 1.); } else if (c.a >= 2.) { float r = abs(p.x * p.y) * 14. + dot(p, p); a = clamp(1.2 - r * 1.2, 0., 1.) * (c.a - 2.); } else a = smoothstep(1., .35, length(p)) * c.a; if (a < .01) discard; gl_FragColor = vec4(c.rgb, a); }' })); dots.frustumCulled = false; dots.renderOrder = 5;
  /** o: place, spread, speed, up, life, size (below zero is a star), grow, fall, colour, strength, count */
  const puff = o => { for (let k = 0; k < o.n; k++) { const q = pt[pn++ % NP], a = Math.random() * 6.283, u = Math.random() * 2 - 1, w = Math.sqrt(1 - u * u), v = o.v * (.4 + .6 * Math.random()), c = new THREE.Color(Array.isArray(o.c) ? o.c[k % o.c.length] : o.c); Object.assign(q, { x: o.p[0] + w * Math.cos(a) * o.r, y: o.p[1] + u * o.r, z: o.p[2] + w * Math.sin(a) * o.r, vx: w * Math.cos(a) * v, vy: u * v + (o.up || 0), vz: w * Math.sin(a) * v, life: o.t * (.6 + .4 * Math.random()), t: 0, s: o.s * (.6 + .4 * Math.random()), g: o.g || 0, f: o.f || 0, a: o.a ?? 1, sq: o.sq, c: [c.r ** .4545, c.g ** .4545, c.b ** .4545] }); q.max = q.life; } };
  const tickDots = dt => { for (let i = 0; i < NP; i++) { const q = pt[i]; if (q.life <= 0) { ps[i] = 0; pc0[i * 4 + 3] = 0; pp[i * 3 + 1] = -999; continue; } q.life -= dt; q.vy -= q.f * dt; q.x += q.vx * dt; q.y += q.vy * dt; q.z += q.vz * dt; const k = 1 - Math.max(0, q.life) / q.max; pp[i * 3] = q.x; pp[i * 3 + 1] = q.y; pp[i * 3 + 2] = q.z; ps[i] = q.s * (1 + q.g * k); pc0[i * 4] = q.c[0]; pc0[i * 4 + 1] = q.c[1]; pc0[i * 4 + 2] = q.c[2]; pc0[i * 4 + 3] = q.sq ? 5 + k * .999 : q.a * Math.min(1, k * 12) * (1 - k); } for (const n of ['position', 'pc', 'ps']) pg0.attributes[n].needsUpdate = true; };
  const world = new THREE.Group(), pool = new THREE.Group(), sky = new THREE.Group(); root.add(world, pool, sky, dots);
  const ball = new THREE.Group(), ballMesh = new THREE.Mesh(new THREE.SphereGeometry(.5, 40, 28), dress(new THREE.MeshStandardMaterial({ roughness: .5 }), true)); ball.add(ballMesh); const exm = new THREE.Mesh(new THREE.BufferGeometry(), mat); exm.scale.setScalar(.5); ball.add(exm); root.add(ball); if (hi) { ballMesh.castShadow = exm.castShadow = true; }
  const blob = new THREE.Mesh(new THREE.CircleGeometry(.55, 24), new THREE.MeshBasicMaterial({ color: 0x2a0c14, transparent: true, opacity: .28, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -4 })); if (!hi) root.add(blob);
  const named = k => geo(api.NamedMesh(k)), coinG = named('coin'), pw = ['p0', 'p1', 'p2'].map(named), lanG = named('lantern'), cache = new Map(), used = new Map(); const chunks = []; let info, coins = [], powers = [], lantern, skyW = -1;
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
    scene.fog = new THREE.Fog(info.fog, info.fs, info.fe); hemi.color = col(0xffffff).lerp(col(info.amb), .45); hemi.groundColor = col(info.amb).multiplyScalar(.75); sun.color = col(info.sun); U.uTop.value.set(info.top); U.uLow.value.set(info.low); U.uSunC.value.set(info.sun);
    chunks.length = 0; const chunk = m => { m.geometry.computeBoundingBox(); chunks.push(m); world.add(m); };
    for (let i = 0; i < info.track; i++) { const m = new THREE.Mesh(geo(api.TrackMesh(i)), mat); if (hi) { m.receiveShadow = true; m.castShadow = true; } chunk(m); } for (let i = 0; i < info.scenery; i++) { const m = new THREE.Mesh(geo(api.SceneryMesh(i)), mat); if (hi) m.receiveShadow = m.castShadow = true; chunk(m); }
    coins = []; for (let i = 0; i < info.coins.length; i += 3) { const m = new THREE.Mesh(coinG, mat); m.userData.keep = 1; m.position.set(...info.coins.slice(i, i + 3)); if (hi) m.castShadow = true; world.add(m); coins.push(m); }
    powers = []; for (let i = 0; i < info.powers.length; i += 4) { const m = new THREE.Mesh(pw[info.powers[i + 3]], mat); m.userData.keep = 1; m.position.set(...info.powers.slice(i, i + 3)); world.add(m); powers.push(m); }
    lantern = null; if (info.lantern.length) { lantern = new THREE.Mesh(lanG, mat); lantern.userData.keep = 1; lantern.position.set(...info.lantern); world.add(lantern); }
    if (skyW !== info.world) { sky.clear(); const m = new THREE.Mesh(named(String(info.world)), skyMat); m.renderOrder = -10; m.frustumCulled = false; sky.add(m); skyW = info.world; } return info;
  };
  const q = new THREE.Quaternion();
  S.frame = (dt, sx, sy, draw = true) => {
    const b = api.Frame(dt, sx, sy), f = new Float32Array(b.buffer.slice(b.byteOffset, b.byteOffset + b.byteLength)); let i = 0; const st = {}; ball.position.set(f[0], f[1], f[2]); ball.quaternion.set(f[3], f[4], f[5], f[6]);
    cam.position.set(f[7], f[8], -f[9]); cam.up.set(f[28], f[29], -f[30]); cam.lookAt(f[10], f[11], -f[12]); cam.fov = f[13]; cam.updateProjectionMatrix(); sky.position.set(f[7], f[8] - 4, f[9]);
    [st.ground, st.state, st.progress, st.coins, st.total, st.mult, st.time, st.magnet, st.boost, st.shield, st.t, st.speed, st.stars, st.lantern] = f.slice(14, 28); i = 31; st.ev = []; const ne = f[i++]; for (let k = 0; k < ne; k++) st.ev.push([f[i++], f[i++]]);
    blob.position.set(f[0], f[1] - .48, f[2]); blob.rotation.x = Math.PI / 2; blob.material.side = THREE.DoubleSide; blob.visible = !!st.ground;
    used.clear(); for (const m of pool.children) m.visible = false; const n = f[i++]; for (let k = 0; k < n; k++, i += 12) { const key = f[i] + '_' + f[i + 1]; let c = cache.get(key); if (!c) cache.set(key, c = { g: geo(api.PartMesh(f[i], f[i + 1])), l: [] }); const u = used.get(key) || 0; used.set(key, u + 1); let m = c.l[u]; if (!m) { m = new THREE.Mesh(c.g, mat); if (hi) m.castShadow = m.receiveShadow = true; m.userData.k = f[i + 1]; c.l.push(m); pool.add(m); } m.visible = true; m.position.set(f[i + 2], f[i + 3], f[i + 4]); m.quaternion.set(f[i + 5], f[i + 6], f[i + 7], f[i + 8]); m.scale.set(f[i + 9], f[i + 10], f[i + 11]); }
    if (dt > .001) {
      const B = [f[0], f[1], f[2]], F = [f[0], f[1] - .42, f[2]], dusty = [0xE8C48A, 0xF4E3BE, 0xD9C2A8, 0xC9B8E0, 0xFFFFFF][info.world];
      if (st.ground && st.speed > 6 && st.state === 1 && Math.random() < dt * st.speed * 2.6) puff({ p: F, r: .22, v: .7, up: .9, t: .7, s: .34, g: 1.6, c: dusty, a: .42, n: 1 });
      for (const [k, a] of st.ev) { if (k === 0) puff({ p: B, r: .45, v: 3.2, up: 2.2, t: .6, s: -.42, f: 5, c: [0xFFF2A0, 0xFFD23A, 0xFFFFFF], n: 9 }); else if (k === 2 && a > 4) puff({ p: F, r: .3, v: 3, up: .5, t: .75, s: .5, g: 1.6, c: dusty, a: .55, n: 14 }); else if (k === 1) puff({ p: B, r: .4, v: 4, up: 1, t: .5, s: -.5, f: 6, c: [0xFFFFFF, 0xFFE07A], n: 12 }); else if (k === 7 || k === 4) puff({ p: [f[0], f[1] + 1, f[2]], r: .6, v: 7.5, up: 5, t: 2.4, s: .3, f: 7, sq: 1, c: [0xFFC421, 0xD8303A, 0x1F9A50, 0x1766C2, 0xF0458A], n: k === 7 ? 110 : 40 }); }
      if (st.speed > 10 && st.state < 3 && st.state > 0) puff({ p: B, r: .14, v: .1, t: .34, s: .62, g: -.9, c: st.boost > 0 ? [0x7FE8FF, 0xFFFFFF] : [0xFFD86A, 0xFFF2C0], a: Math.min(.5, (st.speed - 10) * .09), n: 1 });
      if (st.state === 3 && Math.random() < dt * 5) puff({ p: [f[0] + (Math.random() - .5) * 14, f[1] + 4 + Math.random() * 4, f[2] + (Math.random() - .5) * 14], r: .2, v: 4, up: 1, t: 1.1, s: -.5, f: 3, c: [[0xFFC421, 0xFFF2A0], [0xF0458A, 0xFFD0E0], [0x3FB8FF, 0xD0F0FF], [0x5BE07A, 0xE0FFE0]][Math.random() * 4 | 0], n: 26 });
      if (Math.random() < dt * 14) puff({ p: [f[0] + (Math.random() - .5) * 22, f[1] + 1 + Math.random() * 6, f[2] + 4 + Math.random() * 26], r: .1, v: .35, up: .1, t: 3.2, s: -.16, c: 0xFFF3B8, a: .9, n: 1 });
    } dots.material.uniforms.h.value = r.domElement.height / (2 * Math.tan(cam.fov * Math.PI / 360)); tickDots(dt);
    for (const m of chunks) m.visible = m.geometry.boundingBox.min.z < f[9] + info.fe + 5; // Past the haze nothing is drawn.
    const gone = api.Gone(); coins.forEach((m, k) => { m.visible = !gone[k]; m.rotation.y = st.t * 3 + k * .3; m.position.y = info.coins[k * 3 + 1] + Math.sin(st.t * 3 + k * .5) * .06; }); powers.forEach((m, k) => { m.visible = !gone[coins.length + k]; m.rotation.y = st.t * 2; m.scale.setScalar(1.25); }); if (lantern) { lantern.visible = !st.lantern; lantern.rotation.y = st.t * 1.5; }
    const sy1 = info.sy * Math.PI / 180, sp = info.sp * Math.PI / 180, c = cam.position; sun.target.position.set(f[0], f[1], -f[2] - 12); sun.position.copy(sun.target.position).add(new THREE.Vector3(Math.cos(sp) * Math.sin(sy1), Math.sin(sp), .5 * Math.cos(sp) * Math.cos(sy1)).multiplyScalar(70)); U.uSun.value.copy(sun.position).sub(sun.target.position).normalize(); U.uTime.value += dt; if (draw) r.render(scene, cam); return st;
  };
  S.size = (w, h, pr = 1) => { r.setPixelRatio(pr); r.setSize(w, h, false); cam.aspect = w / h; cam.updateProjectionMatrix(); }; S.ball_ = ball.position; S.shadows = on => { sun.castShadow = on; if (!on) root.add(blob); }; S.exm = exm; S.ballMesh = ballMesh; return S;
}
