// The moving body on the start page, the sign-in pages and the client dashboard.
// The body is built here from smooth cross-sections, bent at the joints and lit on the graphics card (WebGL).
// No library, photo or 3D file is used. If WebGL is missing, the page works the same without the body.
(() => {
  'use strict';

  const TAU = Math.PI * 2;
  const reducedMotion = matchMedia('(prefers-reduced-motion: reduce)').matches;
  const lerp = (a, b, k) => a + (b - a) * k;
  const clamp = (v, lo, hi) => Math.max(lo, Math.min(hi, v));
  const ease = k => 1 - Math.pow(1 - clamp(k, 0, 1), 3);
  const smooth = (lo, hi, v) => { const k = clamp((v - lo) / (hi - lo), 0, 1); return k * k * (3 - 2 * k); };
  const bump = (v, centre, width) => Math.exp(-((v - centre) ** 2) / (2 * width * width));

  // The same body on every visit
  let seed = 7;
  const random = () => { seed = (seed * 16807) % 2147483647; return seed / 2147483647; };

  /* ---------- Matrices, stored row by row ---------- */
  const rotX = a => { const c = Math.cos(a), s = Math.sin(a); return [1, 0, 0, 0, c, -s, 0, s, c]; };
  const rotY = a => { const c = Math.cos(a), s = Math.sin(a); return [c, 0, s, 0, 1, 0, -s, 0, c]; };
  const rotZ = a => { const c = Math.cos(a), s = Math.sin(a); return [c, -s, 0, s, c, 0, 0, 0, 1]; };
  const mul = (a, b) => {
    const r = new Array(9);
    for (let i = 0; i < 3; i++) for (let j = 0; j < 3; j++) r[i * 3 + j] = a[i * 3] * b[j] + a[i * 3 + 1] * b[3 + j] + a[i * 3 + 2] * b[6 + j];
    return r;
  };
  const apply = (m, v) => [m[0] * v[0] + m[1] * v[1] + m[2] * v[2], m[3] * v[0] + m[4] * v[1] + m[5] * v[2], m[6] * v[0] + m[7] * v[1] + m[8] * v[2]];

  /* ---------- Body shapes, in metres: [height on the bone, half width, half depth, shift forward] ---------- */
  const trunk = [[-.125, .012, .012, 0], [-.115, .06, .05, 0], [-.085, .118, .088, -.004], [-.03, .162, .112, -.012], [.04, .164, .11, -.012], [.12, .14, .092, 0], [.18, .134, .088, .004], [.27, .15, .1, .008], [.35, .174, .112, .006], [.41, .188, .1, -.002], [.445, .176, .086, -.006], [.475, .13, .074, -.012], [.505, .078, .064, -.012], [.53, .056, .056, -.006], [.56, .054, .056, .002],
    [.578, .056, .066, .016], [.6, .062, .082, .016], [.635, .07, .092, .01], [.675, .076, .098, .004], [.715, .077, .1, 0], [.75, .068, .09, -.002], [.775, .048, .064, -.004], [.788, .024, .03, -.004], [.791, .004, .004, -.004]];
  const leg = [[.1, .01, .01, 0], [.07, .036, .04, 0], [.02, .064, .07, -.004], [-.04, .078, .086, 0], [-.1, .083, .089, .003], [-.2, .072, .078, .007], [-.32, .056, .061, .006], [-.4, .05, .056, .006], [-.45, .049, .055, .006], [-.5, .046, .05, 0], [-.57, .053, .057, -.013], [-.66, .045, .049, -.013], [-.77, .032, .035, -.004], [-.86, .031, .037, 0], [-.9, .026, .032, .004], [-.91, .004, .004, .004]];
  const arm = [[.05, .006, .006, -.004], [.038, .03, .034, -.004], [.008, .047, .052, 0], [-.05, .051, .056, 0], [-.14, .044, .049, .003], [-.24, .037, .04, 0], [-.29, .036, .037, -.002], [-.35, .04, .039, 0], [-.43, .034, .034, 0], [-.52, .024, .023, 0], [-.555, .021, .024, 0], [-.6, .019, .037, .002], [-.65, .018, .04, .004], [-.7, .014, .032, .004], [-.735, .009, .018, .004], [-.742, .002, .003, .004]];
  const thumb = [[-.57, .004, .004, .018], [-.585, .012, .012, .026], [-.615, .011, .011, .044], [-.645, .009, .009, .054], [-.662, .002, .002, .056]];
  const foot = [[-.066, .004, .004, .012], [-.058, .022, .026, .01], [-.03, .034, .04, .006], [.02, .036, .04, .002], [.08, .042, .03, -.012], [.13, .044, .02, -.021], [.17, .034, .014, -.027], [.19, .01, .006, -.03], [.192, .001, .001, -.03]];

  // Muscles and face: how far the surface moves in or out. a is the angle, 0 = front.
  const trunkRelief = (h, a) => {
    const front = Math.max(0, Math.cos(a)), back = Math.max(0, -Math.cos(a)), side = Math.sin(a);
    if (h < .53) return .016 * bump(h, .355, .038) * (bump(side, .5, .24) + bump(side, -.5, .24)) * front   // chest
      - .007 * bump(h, .37, .07) * bump(side, 0, .13) * front                                              // breastbone
      - .006 * bump(side, 0, .09) * front * smooth(.31, .24, h) * smooth(.0, .06, h)                        // middle of the belly
      + .003 * (bump(h, .25, .017) + bump(h, .19, .017) + bump(h, .13, .017)) * bump(Math.abs(side), .28, .13) * front
      + .02 * bump(h, -.035, .045) * bump(Math.abs(side), .52, .25) * back                                  // seat
      - .012 * bump(side, 0, .13) * back * smooth(-.09, .0, h)                                              // spine
      + .011 * bump(h, .37, .05) * bump(Math.abs(side), .55, .2) * back                                     // shoulder blades
      + .012 * bump(h, .475, .03) * Math.abs(side);                                                         // neck muscle
    return .021 * bump(h, .648, .012) * bump(side, 0, .13) * front + .011 * bump(h, .668, .016) * bump(side, 0, .1) * front  // nose
      - .009 * bump(h, .678, .011) * bump(Math.abs(side), .36, .13) * front                                 // eyes
      + .005 * bump(h, .695, .009) * bump(side, 0, .4) * front                                              // brow
      + .006 * bump(h, .622, .006) * bump(side, 0, .2) * front + .009 * bump(h, .592, .011) * bump(side, 0, .26) * front  // lips and chin
      + .011 * bump(h, .665, .022) * bump(Math.abs(side), 1, .012) * bump(Math.cos(a), -.05, .16);          // ears
  };
  const legRelief = sign => (h, a) => {
    const front = Math.max(0, Math.cos(a)), back = Math.max(0, -Math.cos(a)), side = Math.sin(a) * sign;
    return .008 * bump(h, -.18, .1) * front * bump(Math.abs(side), .5, .3) + .008 * bump(h, -.36, .03) * front * bump(side, -.6, .3)
      + .006 * bump(h, -.435, .024) * bump(side, 0, .4) * front - .005 * bump(h, -.45, .03) * back
      + .009 * bump(h, -.565, .045) * back * bump(Math.abs(side), .5, .3) + .004 * bump(h, -.87, .012) * Math.abs(side);
  };
  const armRelief = (h, a) => {
    const front = Math.max(0, Math.cos(a)), back = Math.max(0, -Math.cos(a));
    return .008 * bump(h, -.14, .045) * front + .007 * bump(h, -.11, .06) * back - .005 * bump(h, -.075, .02) * Math.abs(Math.sin(a)) + .003 * bump(h, -.29, .015) * back;
  };

  /* ---------- Joints. The order is also the order of the matrices on the graphics card ---------- */
  const joints = ['torso', 'head', 'thighL', 'shankL', 'footL', 'thighR', 'shankR', 'footR', 'armL', 'foreL', 'armR', 'foreR', 'bar',
    'plateL0', 'plateL1', 'plateL2', 'plateL3', 'plateR0', 'plateR1', 'plateR2', 'plateR3'];
  const J = Object.fromEntries(joints.map((n, i) => [n, i]));
  // Tints: 0 head, 1 trunk, 2 thighs, 3 shins and feet, 4 upper arms, 5 forearms. They blend where the joints blend.
  const FIELDS = 17;
  // Head, lower leg and forearm are drawn in one piece with the part above, so their joint sits away from the origin
  const pivots = { head: .5, shankL: -.44, shankR: -.44, foreL: -.29, foreR: -.29 };

  // Each vertex: position 3, normal 3, joint A, joint B, share of B, tint group, colour 3, start offset 3, delay
  class Mesh {
    constructor() { this.data = []; this.index = []; this.count = 0; }

    // A closed tube through the cross-sections. skin(height) gives [joint A, joint B, share of B, tint group].
    tube(profile, { relief = () => 0, skin, colour = [1, 1, 1], steps = 90, around = 44, along = false }) {
      const top = profile[0][0], bottom = profile.at(-1)[0], rows = [];
      const tangent = (i, n) => i === 0 || i === profile.length - 1 ? 0 : (profile[i + 1][n] - profile[i - 1][n]) / (profile[i + 1][0] - profile[i - 1][0]);
      const at = h => {
        let i = 0;
        while (i < profile.length - 2 && Math.abs(profile[i + 1][0] - top) < Math.abs(h - top)) i++;
        const span = profile[i + 1][0] - profile[i][0], k = clamp((h - profile[i][0]) / span, 0, 1), k2 = k * k, k3 = k2 * k;
        return [1, 2, 3].map(n => (2 * k3 - 3 * k2 + 1) * profile[i][n] + (k3 - 2 * k2 + k) * span * tangent(i, n) + (-2 * k3 + 3 * k2) * profile[i + 1][n] + (k3 - k2) * span * tangent(i + 1, n));
      };
      for (let r = 0; r <= steps; r++) {
        // More rows near both ends, where the shape closes
        const u = r / steps, h = lerp(top, bottom, lerp(u, .5 - .5 * Math.cos(Math.PI * u), .5)), [w, d, shift] = at(h), row = [];
        for (let c = 0; c < around; c++) {
          const a = c / around * TAU, out = relief(h, a), x = Math.sin(a) * Math.max(.001, w + out), z = Math.cos(a) * Math.max(.001, d + out) + shift;
          row.push({ p: along ? [x, z - .04, h] : [x, h, z], h });
        }
        rows.push(row);
      }
      const flip = (bottom < top) !== along ? 1 : -1, first = this.count;
      rows.forEach((row, r) => row.forEach(({ p, h }, c) => {
        const up = rows[Math.max(0, r - 1)][c].p, down = rows[Math.min(steps, r + 1)][c].p;
        const left = row[(c + around - 1) % around].p, right = row[(c + 1) % around].p;
        const a = down.map((v, i) => v - up[i]), b = right.map((v, i) => v - left[i]);
        let n = [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]].map(v => v * flip);
        const size = Math.hypot(...n) || 1;
        this.vertex(p, n.map(v => v / size), skin(h), colour);
      }));
      for (let r = 0; r < steps; r++) for (let c = 0; c < around; c++) {
        const a = first + r * around + c, b = first + r * around + (c + 1) % around;
        this.index.push(a, a + around, b, b, a + around, b + around);
      }
    }

    // A disc or bar along x, made of rings: [x, radius]
    lathe(rings, joint, colour, around = 56) {
      for (let r = 0; r < rings.length - 1; r++) {
        const [x0, r0] = rings[r], [x1, r1] = rings[r + 1], size = Math.hypot(x1 - x0, r1 - r0) || 1, nx = -(r1 - r0) / size, nr = (x1 - x0) / size, first = this.count;
        for (let c = 0; c <= around; c++) {
          const a = c / around * TAU, y = Math.cos(a), z = Math.sin(a);
          for (const [x, radius] of [[x0, r0], [x1, r1]]) this.vertex([x, radius * y, radius * z], [nx, nr * y, nr * z], [joint, joint, 0, 0], colour);
        }
        for (let c = 0; c < around; c++) { const i = first + c * 2; this.index.push(i, i + 1, i + 2, i + 2, i + 1, i + 3); }
      }
    }

    vertex(p, n, [a, b, share, group], colour, far = [0, 0, 0], delay = 0) {
      this.data.push(...p, ...n, a, b, share, group, ...colour, ...far, delay);
      this.count++;
    }

    // Points spread evenly over the surface
    dots(count) {
      const { data, index } = this, area = [], out = new Mesh();
      const get = i => data.slice(i * FIELDS, i * FIELDS + FIELDS);
      let total = 0;
      for (let t = 0; t < index.length; t += 3) {
        const [a, b, c] = [0, 1, 2].map(k => index[t + k] * FIELDS);
        const u = [0, 1, 2].map(k => data[b + k] - data[a + k]), v = [0, 1, 2].map(k => data[c + k] - data[a + k]);
        area.push(total += Math.hypot(u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0]));
      }
      for (let i = 0; i < count; i++) {
        // The step size mixes the order, so the first few thousand points already cover the whole body
        const goal = (i * .6180339887 % 1) * total;
        let lo = 0, hi = area.length - 1;
        while (lo < hi) { const mid = (lo + hi) >> 1; if (area[mid] < goal) lo = mid + 1; else hi = mid; }
        let r = random(), s = random();
        if (r + s > 1) { r = 1 - r; s = 1 - s; }
        const [a, b, c] = [0, 1, 2].map(k => get(index[lo * 3 + k])), mix = a.map((v, k) => v + (b[k] - v) * r + (c[k] - v) * s);
        out.vertex(mix.slice(0, 3), mix.slice(3, 6), [a[6], a[7], mix[8], a[9]], mix.slice(10, 13), [(random() - .5) * 2.6, (random() - .5) * 1.7, (random() - .5) * 2.6], random() * .55);
      }
      return out;
    }
  }

  const buildBody = () => {
    const mesh = new Mesh();
    mesh.tube(trunk, { relief: trunkRelief, steps: 190, around: 84, skin: h => [J.torso, J.head, smooth(.5, .59, h), 1] });
    for (const [side, sign] of [['L', 1], ['R', -1]]) {
      mesh.tube(leg, { relief: legRelief(sign), steps: 110, around: 40, skin: h => [J['thigh' + side], J['shank' + side], smooth(-.37, -.51, h), 2] });
      mesh.tube(arm, { relief: armRelief, steps: 90, around: 32, skin: h => [J['arm' + side], J['fore' + side], smooth(-.24, -.34, h), 4] });
      mesh.tube(thumb, { steps: 16, around: 14, skin: () => [J['fore' + side], J['fore' + side], 1, 4] });
      mesh.tube(foot, { steps: 40, around: 26, along: true, skin: () => [J['foot' + side], J['foot' + side], 0, 3] });
    }
    return mesh;
  };
  const rgb = hex => [1, 3, 5].map(i => parseInt(hex.slice(i, i + 2), 16) / 255);
  const plateColours = ['#e0607a', '#5570e0', '#f0a02e', '#35a06c'].map(rgb), plateRadius = [.225, .225, .2, .165];
  const buildBar = () => {
    const mesh = new Mesh(), steel = [.62, .66, .74];
    mesh.lathe([[-.93, 0], [-.93, .024], [-.58, .024], [-.58, .034], [-.56, .034], [-.56, .014], [.56, .014], [.56, .034], [.58, .034], [.58, .024], [.93, .024], [.93, 0]], J.bar, steel, 24);
    for (const [side, sign] of [['L', 1], ['R', -1]]) plateRadius.forEach((r, i) =>
      mesh.lathe([[-.022, .03], [-.022, r * .3], [-.012, r * .36], [-.012, r * .78], [-.024, r * .84], [-.024, r - .006], [-.017, r], [.017, r], [.024, r - .006], [.024, r * .84], [.012, r * .78], [.012, r * .36], [.022, r * .3], [.022, .03]], J[`plate${side}${i}`], plateColours[i]));
    return mesh;
  };

  /* ---------- Poses. Angles in radians: flex = forward, out = sideways, turn = turned outwards ---------- */
  const poses = {
    stand: t => ({ lean: .02, twist: 0, nod: .04 * Math.sin(t * .7), bounce: 0, breath: Math.sin(t * 1.4),
      hipLf: .02, hipRf: .02, hipLo: .06, hipRo: .06, hipLt: .1, hipRt: .1, kneeL: .04, kneeR: .04,
      armLf: .02, armRf: .02, armLo: .17 + .012 * Math.sin(t * 1.4), armRo: .17 + .012 * Math.sin(t * 1.4), elbowL: .22, elbowR: .22 }),
    lift: t => {
      // One lift: down, hold, up, hold
      const cycle = (t / 2.9) % 1;
      const k = cycle < .4 ? ease(cycle / .4) : cycle < .52 ? 1 : 1 - ease((cycle - .52) / .36);
      const lean = .04 + 1.0 * k;
      return { lean, twist: 0, nod: -.55 * k, bounce: 0, breath: 0,
        hipLf: 1.22 * k, hipRf: 1.22 * k, hipLo: .09, hipRo: .09, hipLt: .16, hipRt: .16, kneeL: 1.5 * k + .02, kneeR: 1.5 * k + .02,
        armLf: lean + .2 * (1 - k), armRf: lean + .2 * (1 - k), armLo: .1, armRo: .1, elbowL: .02, elbowR: .02 };
    },
    run: t => {
      const p = t * TAU * 1.22, s = Math.sin(p), c = Math.cos(p);
      const swing = v => .22 + 1.55 * Math.pow(Math.max(0, v), 1.15);
      return { lean: .2, twist: -.14 * s, nod: -.1, bounce: .05 * Math.abs(Math.cos(p)), breath: 0,
        hipLf: .22 + .78 * s, hipRf: .22 - .78 * s, hipLo: 0, hipRo: 0, hipLt: 0, hipRt: 0,
        kneeL: swing(Math.cos(p + .45)), kneeR: swing(-Math.cos(p + .45)),
        armLf: .05 - .85 * s, armRf: .05 + .85 * s, armLo: .16, armRo: .16, elbowL: 1.55 - .2 * c, elbowR: 1.55 + .2 * c };
    },
    stretch: t => {
      const k = .5 - .5 * Math.cos(t * .85), up = lerp(1.35, 2.78, k);
      return { lean: 0, twist: 0, nod: -.12 * k, bounce: 0, breath: Math.sin(t * .85),
        hipLf: 0, hipRf: 1.0, hipLo: .02, hipRo: 0, hipLt: .06, hipRt: 1.3, kneeL: .02, kneeR: 2.25,
        armLf: 0, armRf: 0, armLo: up, armRo: up, elbowL: lerp(.12, .3, k), elbowR: lerp(.12, .3, k) };
    }
  };

  const skeleton = pose => {
    const b = {};
    const add = (name, parent, offset, turn) => {
      const from = b[parent], shift = apply(from.m, offset);
      b[name] = { m: mul(from.m, turn), o: [from.o[0] + shift[0], from.o[1] + shift[1], from.o[2] + shift[2]] };
    };
    b.root = { m: rotY(0), o: [0, 0, 0] };
    add('torso', 'root', [0, 0, 0], mul(rotX(pose.lean), rotY(pose.twist)));
    add('head', 'torso', [0, .5, 0], rotX(pose.nod));
    for (const [side, sign] of [['L', 1], ['R', -1]]) {
      add('thigh' + side, 'root', [sign * .092, -.01, 0], mul(rotZ(sign * pose[`hip${side}o`]), mul(rotY(sign * pose[`hip${side}t`]), rotX(-pose[`hip${side}f`]))));
      add('shank' + side, 'thigh' + side, [0, -.44, 0], rotX(pose['knee' + side]));
      // The foot stays level while standing and points down a little when the leg swings back
      const shin = pose['knee' + side] - pose[`hip${side}f`];
      add('foot' + side, 'shank' + side, [0, -.43, 0], rotX(-shin + clamp(shin, 0, 1.1) * .75));
      add('arm' + side, 'torso', [sign * .178, .415, 0], mul(rotZ(sign * pose[`arm${side}o`]), rotX(-pose[`arm${side}f`])));
      add('fore' + side, 'arm' + side, [0, -.29, 0], rotX(-pose['elbow' + side]));
    }
    // Put the lower foot on the ground
    const low = Math.min(b.footL.o[1], b.footR.o[1]) - .078;
    for (const k in b) b[k].o[1] += pose.bounce - low;
    return b;
  };

  /* ---------- Programs for the graphics card ---------- */
  const vertexSource = `
    attribute vec3 aAt, aNormal, aColour, aFar; attribute vec4 aSkin; attribute float aDelay;
    uniform vec4 uBones[${joints.length * 3}]; uniform mat3 uView; uniform vec4 uFrame; uniform vec3 uMiddle;
    uniform float uTime, uSize, uFloor, uBreath, uTints[6];
    varying vec3 vNormal, vColour; varying float vTint, vHere, vHeight;
    vec3 bend(int b, vec4 p) { return vec3(dot(uBones[b * 3], p), dot(uBones[b * 3 + 1], p), dot(uBones[b * 3 + 2], p)); }
    void main() {
      vec3 at = aAt;
      if (aSkin.x < .5 && aSkin.w > .5) at.xz *= 1. + uBreath * smoothstep(.15, .36, at.y);
      int a = int(aSkin.x + .5), b = int(aSkin.y + .5);
      vec3 p = mix(bend(a, vec4(at, 1.)), bend(b, vec4(at, 1.)), aSkin.z);
      vec3 n = normalize(mix(bend(a, vec4(aNormal, 0.)), bend(b, vec4(aNormal, 0.)), aSkin.z));
      vHere = 1.;
      if (uSize > 0.) { float k = clamp((uTime - aDelay) / 1.4, 0., 1.); k = 1. - pow(1. - k, 3.); p += aFar * (1. - k) + n * .0015; vHere = k; }
      vHeight = p.y;
      if (uFloor > 0.) { p.xz += vec2(.22, -.12) * p.y; p.y = .002; }
      vec3 v = uView * (p - uMiddle);
      float depth = 5. / (5. - v.z);
      gl_Position = vec4(v.xy * uFrame.xy * depth, -v.z * .25, 1.);
      gl_PointSize = uSize * depth;
      vNormal = uView * n; vColour = aColour;
      float g = aSkin.w;
      vTint = g < 1.5 ? mix(uTints[1], uTints[0], aSkin.z) : g < 2.5 ? mix(uTints[2], uTints[3], aSkin.z) : g < 3.5 ? uTints[3] : mix(uTints[4], uTints[5], aSkin.z);
    }`;
  const fragmentSource = `
    precision highp float;
    uniform vec3 uTint; uniform float uSize, uFloor, uAlpha, uPlain;
    varying vec3 vNormal, vColour; varying float vTint, vHere, vHeight;
    void main() {
      vec3 n = normalize(vNormal);
      float key = max(0., dot(n, normalize(vec3(-.55, .62, .56)))), fill = max(0., dot(n, normalize(vec3(.8, .1, .5))));
      float edge = pow(1. - clamp(n.z, 0., 1.), 2.4), sky = .5 + .5 * n.y;
if (uFloor > 0.) { gl_FragColor = vec4(0., 0., 0., .008 * vHere * (1. - smoothstep(0., 1.9, vHeight) * .85) * smoothstep(.5, .1, distance(gl_PointCoord, vec2(.5)))); return; }
      if (uSize > 0.) {
        // Dots: strong in the shade, almost gone in the light
        float shade = 1. - clamp(key * .95 + fill * .25, 0., 1.);
        vec3 c = mix(vec3(.27, .32, .5), uTint * .72, vTint);
        gl_FragColor = vec4(c, 1.) * clamp(.1 + shade * .62, 0., .72) * vHere * uAlpha * smoothstep(-.05, mix(-.04, .45, step(uAlpha, .99)), n.z);
        return;
      }
      vec3 base = uPlain > .5 ? vColour : mix(vec3(.93, .945, .975), mix(vec3(.96), uTint, .62), vTint);
      vec3 c = base * (.5 + .16 * sky + .46 * key + .1 * fill);
      vec3 rim = mix(vec3(.72, .78, .95), uTint, .45 * vTint + .2);
      c = mix(c, rim, edge * (uPlain > .5 ? .15 : .5));
      float gloss = pow(max(0., dot(n, normalize(vec3(-.4, .5, 1.)))), uPlain > .5 ? 26. : 40.);
      c += gloss * (uPlain > .5 ? .22 : .1);
      gl_FragColor = vec4(c, 1.) * uAlpha;
    }`;

  // The parts that do the work are tinted
  const blue = rgb('#5570e0'), amber = rgb('#f0982a'), green = rgb('#35a06c');
  const work = {
    stand: { tint: rgb('#7d90ea'), parts: [0, .22, .1, 0, .1, 0] },
    lift: { tint: blue, parts: [0, .4, .95, .15, .2, .55] },
    run: { tint: amber, parts: [0, .12, .95, .85, .25, .1] },
    stretch: { tint: green, parts: [0, .6, .55, .1, .85, .6] }
  };
  let shared;

  class Figure {
    constructor(canvas) {
      this.canvas = canvas;
      this.gl = canvas.getContext('webgl', { alpha: true, antialias: true, premultipliedAlpha: true });
      this.stage = canvas.closest('[data-figure-stage]') ?? canvas.parentElement;
      this.crop = canvas.dataset.crop ?? 'full';
      this.mode = canvas.dataset.figure || 'stand';
      this.pose = poses[this.mode](0);
      this.labels = [...this.stage.querySelectorAll('[data-anchor]')];
      this.lines = this.stage.querySelector('[data-lines]');
      this.baseYaw = Number(canvas.dataset.yaw ?? .55);
      this.yaw = this.baseYaw;
      this.pointer = 0;
      this.plates = 1;
      this.time = this.modeTime = 0;
      this.blend = 1;
      this.barShown = 0;
      this.tint = [...work[this.mode].tint];
      this.tints = [...work[this.mode].parts];
      if (!this.gl || !this.prepare()) { this.gl = null; this.stage.classList.add('no-figure'); return; }

      this.stage.addEventListener('pointermove', e => {
        const box = this.stage.getBoundingClientRect();
        this.pointer = (e.clientX - box.left) / box.width - .5;
      });
      this.stage.addEventListener('pointerleave', () => { this.pointer = 0; });
      this.running = !reducedMotion;
      new ResizeObserver(() => this.resize()).observe(this.stage);
      this.resize();
      if (this.running) new IntersectionObserver(([entry]) => { this.visible = entry.isIntersecting; if (this.visible) this.loop(); }).observe(canvas);
    }

    prepare() {
      const { gl } = this, program = gl.createProgram();
      for (const [type, source] of [[gl.VERTEX_SHADER, vertexSource], [gl.FRAGMENT_SHADER, fragmentSource]]) {
        const shader = gl.createShader(type);
        gl.shaderSource(shader, source);
        gl.compileShader(shader);
        gl.attachShader(program, shader);
      }
      gl.linkProgram(program);
      if (!gl.getProgramParameter(program, gl.LINK_STATUS)) { console.warn('The body could not be drawn: ' + gl.getProgramInfoLog(program)); return false; }
      gl.useProgram(program);
      this.uniform = name => (this.places ??= {})[name] ??= gl.getUniformLocation(program, name);
      if (!shared) { const body = buildBody(); shared = { body, bar: buildBar(), dots: body.dots(26000) }; }
      this.buffers = {};
      for (const [name, mesh] of Object.entries(shared)) {
        const vertices = gl.createBuffer(), indices = mesh.index.length ? gl.createBuffer() : null;
        gl.bindBuffer(gl.ARRAY_BUFFER, vertices);
        gl.bufferData(gl.ARRAY_BUFFER, new Float32Array(mesh.data), gl.STATIC_DRAW);
        if (indices) { gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, indices); gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, new Uint16Array(mesh.index), gl.STATIC_DRAW); }
        this.buffers[name] = { vertices, indices, count: indices ? mesh.index.length : mesh.count };
      }
      this.fields = [['aAt', 3, 0], ['aNormal', 3, 3], ['aSkin', 4, 6], ['aColour', 3, 10], ['aFar', 3, 13], ['aDelay', 1, 16]].map(([name, size, at]) => [gl.getAttribLocation(program, name), size, at]);
      gl.enable(gl.DEPTH_TEST);
      gl.depthFunc(gl.LEQUAL);
      gl.blendFunc(gl.ONE, gl.ONE_MINUS_SRC_ALPHA);
      return true;
    }

    resize() {
      const box = this.canvas.getBoundingClientRect();
      if (!box.width) return;
      const ratio = Math.min(devicePixelRatio || 1, 2);
      this.ratio = ratio;
      this.width = box.width;
      this.height = box.height;
      this.canvas.width = Math.round(box.width * ratio);
      this.canvas.height = Math.round(box.height * ratio);
      if (!this.running) this.still(); else if (this.time > 0) this.draw();
    }

    show(mode) {
      if (mode === this.mode) return;
      this.previous = this.pose;
      this.mode = mode;
      this.modeTime = 0;
      this.plates = 1;
      this.blend = 0;
      if (this.gl && !this.running) this.still();
    }

    pause(on) {
      if (!this.gl) return;
      this.running = !on;
      if (this.running) { this.last = undefined; this.loop(); }
    }

    // One picture without movement, for people who asked for less motion
    still() {
      this.time = 10;
      this.modeTime = { run: .62, lift: .52, stretch: 2.6, stand: 0 }[this.mode];
      this.plates = 4;
      this.blend = 1;
      this.barShown = this.mode === 'lift' ? 1 : 0;
      this.tint = [...work[this.mode].tint];
      this.tints = [...work[this.mode].parts];
      this.pose = poses[this.mode](this.modeTime);
      this.draw();
    }

    loop() {
      if (this.looping) return;
      this.looping = true;
      const frame = now => {
        if (!this.visible || !this.running) { this.looping = false; this.last = undefined; return; }
        const step = Math.min(.05, (now - (this.last ?? now)) / 1000), near = Math.min(1, step * 5);
        this.last = now;
        this.time += step;
        this.modeTime += step;
        this.blend = Math.min(1, this.blend + step / .8);
        const target = poses[this.mode](this.modeTime);
        if (this.blend < 1 && this.previous) { const k = smooth(0, 1, this.blend); for (const key in target) target[key] = lerp(this.previous[key], target[key], k); }
        this.pose = target;
        const lifting = this.mode === 'lift';
        const reps = lifting ? Math.min(4, 1 + Math.floor(this.modeTime / 2.9)) : 0;
        if (reps !== this.reps) { this.reps = reps; this.canvas.dispatchEvent(new CustomEvent('rep', { detail: reps })); }
        if (lifting) this.plates += clamp(reps - this.plates, 0, step * 1.6);
        this.barShown = clamp(this.barShown + (lifting && this.time > 1.3 ? step : -step) * 1.8, 0, 1);
        this.tint = this.tint.map((v, i) => lerp(v, work[this.mode].tint[i], near));
        this.tints = this.tints.map((v, i) => lerp(v, work[this.mode].parts[i], near));
        this.yaw += (this.baseYaw + .16 * Math.sin(this.time * .35) + this.pointer * .7 - this.yaw) * Math.min(1, step * 4);
        this.draw();
        requestAnimationFrame(frame);
      };
      requestAnimationFrame(frame);
    }

    draw() {
      const { gl, uniform, width, height } = this;
      if (!width) return;
      const body = skeleton(this.pose);
      const hand = side => { const h = body['fore' + side], v = apply(h.m, [0, -.35, .012]); return h.o.map((o, i) => o + v[i]); };
      const l = hand('L'), r = hand('R'), centre = l.map((v, i) => (v + r[i]) / 2), flat = rotY(0);
      body.bar = { m: flat, o: centre };
      for (const [side, sign] of [['L', 1], ['R', -1]]) for (let i = 0; i < 4; i++) {
        const here = clamp(this.plates - i, 0, 1), k = i ? ease(here) : 1;
        body[`plate${side}${i}`] = { m: flat.map(v => v * (here > 0 || !i ? 1 : 0)), o: [centre[0] + sign * (.607 + i * .052 + (1 - k) * .3), centre[1], centre[2]] };
      }
      const matrices = new Float32Array(joints.length * 12);
      joints.forEach((name, i) => { const { m } = body[name], lift = pivots[name] ?? 0, o = body[name].o.map((v, k) => v - m[k * 3 + 1] * lift); for (let row = 0; row < 3; row++) matrices.set([m[row * 3], m[row * 3 + 1], m[row * 3 + 2], o[row]], i * 12 + row * 4); });

      const bust = this.crop === 'bust', view = mul(rotX(bust ? .02 : .1), rotY(this.yaw));
      // Room around the body: height, width and the height that sits in the middle. It changes slowly from one pose to the next.
      const room = bust ? [1.16, width < 480 ? 1.05 : .8, 1.3] : { lift: [2.3, 2.15, .9], stretch: [2.62, 1.75, 1.08] }[this.mode] ?? [2.3, 1.7, .9];
      this.room = (this.room ?? room).map((v, k) => lerp(v, room[k], this.running ? .06 : 1));
      const [tall, wide, middle] = this.room;
      const scale = Math.min(height / tall, width / wide), z = this.mode === 'run' ? 0 : body.footL.o[2] + .06;
      this.middleZ = lerp(this.middleZ ?? z, z, this.running ? .08 : 1);
      const centreOfView = [0, middle, this.middleZ];

      gl.viewport(0, 0, this.canvas.width, this.canvas.height);
      gl.clearColor(0, 0, 0, 0);
      gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
      gl.uniform4fv(uniform('uBones[0]'), matrices);
      gl.uniformMatrix3fv(uniform('uView'), false, [0, 3, 6, 1, 4, 7, 2, 5, 8].map(i => view[i]));
      gl.uniform4f(uniform('uFrame'), 2 * scale / width, 2 * scale / height, 0, 0);
      gl.uniform3fv(uniform('uMiddle'), centreOfView);
      gl.uniform1f(uniform('uTime'), this.time);
      gl.uniform1f(uniform('uBreath'), .016 * this.pose.breath);
      gl.uniform1fv(uniform('uTints[0]'), this.tints);
      gl.uniform3fv(uniform('uTint'), this.tint);

      const solid = smooth(1, 2, this.time);
      const paint = (name, { size = 0, floor = 0, alpha = 1, plain = 0, blend = false, limit = Infinity }) => {
        const { vertices, indices, count } = this.buffers[name];
        gl.bindBuffer(gl.ARRAY_BUFFER, vertices);
        for (const [place, length, at] of this.fields) if (place >= 0) { gl.enableVertexAttribArray(place); gl.vertexAttribPointer(place, length, gl.FLOAT, false, FIELDS * 4, at * 4); }
        gl.uniform1f(uniform('uSize'), size * this.ratio);
        gl.uniform1f(uniform('uFloor'), floor);
        gl.uniform1f(uniform('uAlpha'), alpha);
        gl.uniform1f(uniform('uPlain'), plain);
        if (blend) gl.enable(gl.BLEND); else gl.disable(gl.BLEND);
        gl.depthMask(!floor && !size);
        if (indices) { gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, indices); gl.drawElements(gl.TRIANGLES, count, gl.UNSIGNED_SHORT, 0); } else gl.drawArrays(gl.POINTS, 0, Math.min(count, limit));
      };
      if (!bust) paint('dots', { size: scale * .09, floor: 1, blend: true, limit: 6500 });
      if (solid > 0) paint('body', { alpha: solid, blend: solid < 1 });
      paint('dots', { size: clamp(scale / 300, 1, 2.1), alpha: lerp(1, bust ? .28 : .42, solid), blend: true });
      if (this.barShown > 0) paint('bar', { alpha: ease(this.barShown), plain: 1, blend: this.barShown < 1 });

      this.placeLabels(body, (x, y, zed) => {
        const v = apply(view, [x, y - middle, zed - this.middleZ]), depth = 5 / (5 - v[2]);
        return [width / 2 + v[0] * scale * depth, height / 2 - v[1] * scale * depth];
      });
    }

    // Lines from the body to the labels next to it
    placeLabels(body, project) {
      if (!this.labels.length) return;
      const spots = { head: ['head', [.055, .215, .055]], heart: ['torso', [.045, .35, .12]], waist: ['torso', [0, .12, .1]], arm: ['armR', [0, -.13, .055]], leg: ['thighL', [0, -.2, .08]] };
      const shown = this.running ? ease((this.time - 1.5) / .8) : 1, origin = this.canvas.getBoundingClientRect();
      let marks = '';
      for (const label of this.labels) {
        const [bone, at] = spots[label.dataset.anchor], b = body[bone], w = apply(b.m, at);
        const [x, y] = project(w[0] + b.o[0], w[1] + b.o[1], w[2] + b.o[2]);
        label.style.opacity = shown;
        const box = label.getBoundingClientRect(), left = box.left - origin.left, right = left + box.width, ly = box.top - origin.top + 12;
        const end = x > right ? right + 8 : x < left ? left - 8 : x, turn = lerp(end, x, .4);
        const beat = label.dataset.anchor === 'heart' && this.running ? Math.pow(Math.max(0, Math.sin(this.time * TAU * (Number(label.dataset.rate) || 60) / 60)), 6) : 0;
        marks += `<path d="M${end.toFixed(1)} ${ly.toFixed(1)}H${turn.toFixed(1)}L${x.toFixed(1)} ${y.toFixed(1)}"/><circle class="halo" cx="${x.toFixed(1)}" cy="${y.toFixed(1)}" r="${(11 + beat * 6).toFixed(1)}"/><circle class="dot dot-${label.dataset.anchor}" cx="${x.toFixed(1)}" cy="${y.toFixed(1)}" r="${(4 + beat).toFixed(1)}"/>`;
      }
      this.lines.style.opacity = shown;
      this.lines.innerHTML = marks;
    }
  }

  document.querySelectorAll('canvas[data-figure]').forEach(canvas => { canvas.figure = new Figure(canvas); });

  // Start page: choose what the body does, or let it change by itself
  const picker = document.querySelector('[data-activities]');
  if (picker) {
    const figure = picker.closest('[data-figure-stage]').querySelector('canvas').figure;
    const buttons = [...picker.querySelectorAll('[data-activity]')];
    const out = Object.fromEntries([...document.querySelectorAll('[data-out]')].map(e => [e.dataset.out, e]));
    let index = 0, timer;
    const choose = i => {
      index = i;
      buttons.forEach((b, n) => b.setAttribute('aria-pressed', String(n === i)));
      figure.show(buttons[i].dataset.activity);
      out.kcal.textContent = buttons[i].dataset.kcal;
      out.name.textContent = buttons[i].dataset.name;
    };
    const auto = () => { clearInterval(timer); if (!reducedMotion) timer = setInterval(() => choose((index + 1) % buttons.length), 13000); };
    buttons.forEach((b, i) => b.addEventListener('click', () => { clearInterval(timer); choose(i); }));
    const pause = document.querySelector('[data-pause]');
    if (reducedMotion) pause.hidden = true;
    pause.addEventListener('click', () => {
      const stop = pause.getAttribute('aria-pressed') !== 'true';
      pause.setAttribute('aria-pressed', String(stop));
      figure.pause(stop);
      if (stop) clearInterval(timer); else auto();
    });
    const days = [...document.querySelectorAll('[data-days] i')];
    figure.canvas.addEventListener('rep', e => e.detail && days.forEach((d, i) => d.classList.toggle('on', i < e.detail)));
    if (reducedMotion) days.forEach(d => d.classList.add('on'));
    auto();
  }
})();
