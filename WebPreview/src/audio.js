// Synthesized 3D Web Audio marine soundscape (engine hum, wake churn, wooden creak, foghorn, dock bell).
export class MarineAudio {
  constructor() {
    this.ctx = null;
    this.muted = false;
    this.engineOsc = null;
    this.engineGain = null;
    this.wakeGain = null;
    this.hornGain = null;
    this.initialized = false;
  }

  unlock() {
    if (this.initialized) {
      if (this.ctx && this.ctx.state === 'suspended') this.ctx.resume();
      return;
    }
    try {
      const AC = window.AudioContext || window.webkitAudioContext;
      this.ctx = new AC();
      this.master = this.ctx.createGain();
      this.master.gain.value = 0.25;
      this.master.connect(this.ctx.destination);

      // Engine RPM drone
      this.engineOsc = this.ctx.createOscillator();
      this.engineOsc.type = 'sawtooth';
      const lp = this.ctx.createBiquadFilter();
      lp.type = 'lowpass';
      lp.frequency.value = 140;
      this.engineGain = this.ctx.createGain();
      this.engineGain.gain.value = 0.0;
      this.engineOsc.connect(lp).connect(this.engineGain).connect(this.master);
      this.engineOsc.start();

      // Wake / ocean white-noise bed
      const buf = this.ctx.createBuffer(1, this.ctx.sampleRate * 2, this.ctx.sampleRate);
      const data = buf.getChannelData(0);
      for (let i = 0; i < data.length; i++) data[i] = Math.random() * 2 - 1;
      const noise = this.ctx.createBufferSource();
      noise.buffer = buf;
      noise.loop = true;
      const bp = this.ctx.createBiquadFilter();
      bp.type = 'bandpass';
      bp.frequency.value = 480;
      bp.Q.value = 0.8;
      this.wakeGain = this.ctx.createGain();
      this.wakeGain.gain.value = 0.04;
      noise.connect(bp).connect(this.wakeGain).connect(this.master);
      noise.start();

      // Foghorn dual tone
      const h1 = this.ctx.createOscillator();
      const h2 = this.ctx.createOscillator();
      h1.type = 'sawtooth'; h2.type = 'triangle';
      h1.frequency.value = 82.4; h2.frequency.value = 123.5;
      const hlp = this.ctx.createBiquadFilter();
      hlp.type = 'lowpass'; hlp.frequency.value = 340;
      this.hornGain = this.ctx.createGain();
      this.hornGain.gain.value = 0;
      h1.connect(hlp); h2.connect(hlp);
      hlp.connect(this.hornGain).connect(this.master);
      h1.start(); h2.start();
      this.h1 = h1; this.h2 = h2;

      this.initialized = true;
    } catch {
      // Audio unavailable
    }
  }

  update(throttleAbs, speedKnots, hornHeld, isCruise, isSail) {
    if (!this.initialized || this.muted) return;
    const t = this.ctx.currentTime;
    const rpmFreq = isSail ? 42 : (isCruise ? 44 + throttleAbs * 34 : 58 + throttleAbs * 78);
    this.engineOsc.frequency.setTargetAtTime(rpmFreq, t, 0.1);
    this.engineGain.gain.setTargetAtTime(isSail ? throttleAbs * 0.06 : 0.04 + throttleAbs * 0.18, t, 0.1);
    this.wakeGain.gain.setTargetAtTime(0.05 + Math.min(0.28, speedKnots * 0.018), t, 0.12);

    this.h1.frequency.setTargetAtTime(isCruise ? 55 : 104, t, 0.05);
    this.h2.frequency.setTargetAtTime(isCruise ? 82.4 : 156, t, 0.05);
    this.hornGain.gain.setTargetAtTime(hornHeld ? 0.28 : 0.0, t, 0.06);
  }

  playBell() {
    if (!this.initialized || this.muted) return;
    const osc = this.ctx.createOscillator();
    const gain = this.ctx.createGain();
    osc.type = 'sine';
    osc.frequency.value = 880;
    gain.gain.setValueAtTime(0.28, this.ctx.currentTime);
    gain.gain.exponentialRampToValueAtTime(0.001, this.ctx.currentTime + 0.9);
    osc.connect(gain).connect(this.master);
    osc.start();
    osc.stop(this.ctx.currentTime + 0.95);
  }
}
