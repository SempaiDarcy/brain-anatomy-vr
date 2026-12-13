// Generates the project's original audio (music loop, ambience and SFX) as 16-bit mono WAV files.
// Everything is synthesized here, so the project carries no third-party audio licences.
// Usage: node tools/generate_audio.js  (writes to Assets/Project/Audio/Resources/BrainLabAudio)
const fs = require('fs');
const path = require('path');

const RATE = 44100;
const OUT = path.join(__dirname, '..', 'Assets', 'Project', 'Audio', 'Resources', 'BrainLabAudio');
fs.mkdirSync(OUT, { recursive: true });

let seed = 1234567;
const rand = () => { seed = (seed * 1664525 + 1013904223) >>> 0; return seed / 4294967296 * 2 - 1; };
const midi = n => 440 * Math.pow(2, (n - 69) / 12);
const buf = sec => new Float32Array(Math.round(sec * RATE));

function env(t, a, d, len) { // attack, exponential decay, hard end at len
  if (t < 0 || t > len) return 0;
  const att = a > 0 ? Math.min(1, t / a) : 1;
  return att * Math.exp(-t / d);
}

function tone(out, start, dur, freq, amp, opts = {}) {
  const { attack = 0.005, decay = dur / 3, harmonics = [1], glideTo = null, vibrato = 0 } = opts;
  const s0 = Math.round(start * RATE), n = Math.round(dur * RATE);
  let phase = 0;
  for (let i = 0; i < n && s0 + i < out.length; i++) {
    const t = i / RATE;
    const f = (glideTo ? freq + (glideTo - freq) * (t / dur) : freq) * (1 + vibrato * Math.sin(2 * Math.PI * 5 * t));
    phase += 2 * Math.PI * f / RATE;
    let v = 0;
    harmonics.forEach((h, k) => { v += h * Math.sin(phase * (k + 1)); });
    const release = Math.min(1, (dur - t) / 0.02);
    out[s0 + i] += amp * v * env(t, attack, decay, dur) * Math.max(0, release);
  }
}

function noise(out, start, dur, amp, cutoffFrom, cutoffTo, attack = 0.2) {
  const s0 = Math.round(start * RATE), n = Math.round(dur * RATE);
  let lp = 0;
  for (let i = 0; i < n && s0 + i < out.length; i++) {
    const t = i / RATE, p = t / dur;
    const cutoff = cutoffFrom + (cutoffTo - cutoffFrom) * p;
    const a = 1 - Math.exp(-2 * Math.PI * cutoff / RATE);
    lp += a * (rand() - lp);
    const e = Math.min(1, t / attack) * Math.sin(Math.PI * Math.min(1, p));
    out[s0 + i] += amp * lp * e;
  }
}

function echo(out, delaySec, feedback, mix) {
  const d = Math.round(delaySec * RATE);
  const wet = new Float32Array(out.length);
  for (let i = 0; i < out.length; i++) {
    const prev = i >= d ? wet[i - d] : 0;
    wet[i] = out[i] + prev * feedback;
  }
  for (let i = 0; i < out.length; i++) out[i] = out[i] * (1 - mix) + wet[i] * mix;
}

function loopEcho(out, delaySec, feedback, mix) { // circular echo so the loop point stays seamless
  const d = Math.round(delaySec * RATE), n = out.length;
  const wet = Float32Array.from(out);
  for (let pass = 0; pass < 2; pass++)
    for (let i = 0; i < n; i++) wet[i] = out[i] + wet[(i - d + n) % n] * feedback;
  for (let i = 0; i < n; i++) out[i] = out[i] * (1 - mix) + wet[i] * mix;
}

function lowpass(out, cutoff) {
  const a = 1 - Math.exp(-2 * Math.PI * cutoff / RATE);
  let y = out[out.length - 1];
  for (let pass = 0; pass < 2; pass++)
    for (let i = 0; i < out.length; i++) { y += a * (out[i] - y); if (pass === 1) out[i] = y; }
}

function normalize(out, peak) {
  let m = 0; for (const v of out) m = Math.max(m, Math.abs(v));
  if (m > 0) for (let i = 0; i < out.length; i++) out[i] *= peak / m;
}

function write(name, out, peak = 0.8) {
  normalize(out, peak);
  const data = Buffer.alloc(44 + out.length * 2);
  data.write('RIFF', 0); data.writeUInt32LE(36 + out.length * 2, 4); data.write('WAVE', 8);
  data.write('fmt ', 12); data.writeUInt32LE(16, 16); data.writeUInt16LE(1, 20); data.writeUInt16LE(1, 22);
  data.writeUInt32LE(RATE, 24); data.writeUInt32LE(RATE * 2, 28); data.writeUInt16LE(2, 32); data.writeUInt16LE(16, 34);
  data.write('data', 36); data.writeUInt32LE(out.length * 2, 40);
  out.forEach((v, i) => data.writeInt16LE(Math.max(-32767, Math.min(32767, Math.round(v * 32767))), 44 + i * 2));
  fs.writeFileSync(path.join(OUT, name + '.wav'), data);
  console.log(name, (out.length / RATE).toFixed(2) + 's');
}

// Seamless pad loop: four chords (Am - F - C - G), 8 seconds each, built from whole-cycle sines.
function music() {
  const chordLen = 8, chords = [[57, 60, 64, 69], [53, 57, 60, 65], [48, 55, 60, 64], [55, 59, 62, 67]];
  const out = buf(chordLen * chords.length);
  const n = out.length;
  chords.forEach((chord, c) => {
    chord.forEach((note, k) => {
      const f = midi(note), s0 = c * chordLen * RATE;
      for (let i = 0; i < (chordLen + 2) * RATE; i++) {
        const t = i / RATE;
        const e = Math.sin(Math.PI * Math.min(1, t / (chordLen + 2))) ** 1.5;
        const det = Math.sin(2 * Math.PI * f * t) + 0.5 * Math.sin(2 * Math.PI * f * 1.003 * t) + 0.18 * Math.sin(2 * Math.PI * f * 2 * t);
        out[(s0 + i - RATE + n) % n] += 0.09 * e * det * (k === 0 ? 1.2 : 1);
      }
    });
    const bass = midi(chords[c][0] - 12), s0 = c * chordLen * RATE;
    for (let i = 0; i < chordLen * RATE; i++) {
      const t = i / RATE;
      out[(s0 + i) % n] += 0.12 * Math.sin(2 * Math.PI * bass * t) * Math.sin(Math.PI * t / chordLen);
    }
    // gentle bell motif
    [0, 1.5, 3, 5].forEach((dt, j) => tone(out, c * chordLen + dt + 0.5, 2.5, midi(chords[c][(j + 1) % 4] + 12), 0.05, { decay: 0.8, harmonics: [1, 0.3, 0.1] }));
  });
  loopEcho(out, 0.375, 0.45, 0.35);
  lowpass(out, 3200);
  write('music_ambient_loop', out, 0.55);
}

function hum() {
  const len = 8, out = buf(len);
  for (let i = 0; i < out.length; i++) {
    const t = i / RATE, lfo = 0.75 + 0.25 * Math.sin(2 * Math.PI * t / len);
    out[i] = lfo * (Math.sin(2 * Math.PI * 55 * t) * 0.5 + Math.sin(2 * Math.PI * 110 * t) * 0.3 + Math.sin(2 * Math.PI * 165.5 * t) * 0.08 * Math.sin(2 * Math.PI * t / 2));
  }
  write('hum_brain_loop', out, 0.5);
}

function sfx() {
  let o;
  o = buf(0.12); tone(o, 0, 0.12, 1320, 1, { decay: 0.03, harmonics: [1, 0.2] }); write('sfx_hover', o, 0.35);
  o = buf(0.3); tone(o, 0, 0.12, 523, 1, { decay: 0.06, harmonics: [1, 0.4, 0.2] }); tone(o, 0.07, 0.2, 784, 1, { decay: 0.08, harmonics: [1, 0.4] }); write('sfx_grab', o, 0.6);
  o = buf(0.25); tone(o, 0, 0.25, 660, 1, { decay: 0.08, glideTo: 440, harmonics: [1, 0.3] }); write('sfx_release', o, 0.45);
  o = buf(0.08); noise(o, 0, 0.03, 1, 6000, 3000, 0.001); tone(o, 0, 0.06, 1800, 0.6, { decay: 0.015 }); write('sfx_click', o, 0.5);
  o = buf(0.9); [72, 76, 79].forEach((m, i) => tone(o, i * 0.09, 0.6, midi(m), 1, { decay: 0.25, harmonics: [1, 0.35, 0.12] })); echo(o, 0.12, 0.3, 0.3); write('sfx_correct', o, 0.7);
  o = buf(0.6); tone(o, 0, 0.22, 220, 1, { decay: 0.12, harmonics: [1, 0.6, 0.4, 0.3] }); tone(o, 0.2, 0.35, 196, 1, { decay: 0.15, harmonics: [1, 0.6, 0.4, 0.3] }); lowpass(o, 1800); write('sfx_wrong', o, 0.6);
  o = buf(2.6); [60, 64, 67, 72, 76, 79, 84].forEach((m, i) => tone(o, i * 0.11, 1.6, midi(m), 1, { decay: 0.6, harmonics: [1, 0.3, 0.1] }));
  for (let k = 0; k < 14; k++) tone(o, 0.8 + k * 0.07, 0.4, midi(96 + (k * 5) % 12), 0.25, { decay: 0.12 });
  echo(o, 0.18, 0.35, 0.35); write('sfx_complete', o, 0.75);
  o = buf(1.4); noise(o, 0, 1.4, 1, 300, 1400, 0.3); tone(o, 0, 1.3, 70, 0.5, { attack: 0.2, decay: 1, glideTo: 55 }); write('sfx_door', o, 0.7);
  o = buf(1.8); tone(o, 0, 1.6, 220, 0.6, { attack: 0.4, decay: 1.5, glideTo: 880, harmonics: [1, 0.5, 0.25] }); noise(o, 0, 1.6, 0.4, 800, 5000, 0.6); echo(o, 0.15, 0.4, 0.35); write('sfx_portal', o, 0.7);
  o = buf(1.6); [79, 84, 88].forEach((m, i) => tone(o, i * 0.14, 1.2, midi(m), 1, { decay: 0.5, harmonics: [1, 0.2] })); echo(o, 0.2, 0.4, 0.4); write('sfx_zone', o, 0.55);
}

music(); hum(); sfx();
