import type { CSSProperties } from 'react';

/** words: giant struck word Mono, "is not enough.", 24 audio capability cells, and footnote */
export default function Words() {
  return (
    <section id="words" className="wd" data-8b-section="words">
      <h2 className="wd-title">
        <span className="wd-word m-text-3" style={{ '--len': "4" } as CSSProperties}>Mono<span className="wd-strike" /></span>
        {" "}
        <span className="m-text-2 wd-sub"><span className="m-text-2__line">is not</span> <span className="m-text-2__line">enough.</span></span>
      </h2>
      {" "}
      <span className="wd-ast">
        <svg className="m-ast" viewBox="-50 -50 100 100" aria-hidden="true" focusable="false">
          <path d="M-8-48h16v96h-16z" />
          <path d="M-8-48h16v96h-16z" transform="rotate(60)" />
          <path d="M-8-48h16v96h-16z" transform="rotate(-60)" />
        </svg>
      </span>
      {" "}
      <ul className="wd-wall" data-8b-items=":scope > li" data-face="mono" aria-label="Audio formats, transports, and engine capabilities supported by SoundFork">
        <li className="wd-cell">
          <span className="wd-cell__w m-text-4">Built-in</span>
        </li>
        <li className="wd-cell">
          <span className="wd-cell__w m-text-4">Bluetooth</span>
        </li>
        <li className="wd-cell">
          <span className="wd-cell__w m-text-4">USB DAC</span>
        </li>
        <li className="wd-cell">
          <span className="wd-cell__w m-text-4">HDMI Audio</span>
        </li>
        <li className="wd-cell">
          <span className="wd-cell__w m-text-4">44.1 kHz</span>
        </li>
        <li className="wd-cell">
          <span className="wd-cell__w m-text-4">48 kHz</span>
        </li>
        <li className="wd-cell">
          <span className="wd-cell__w m-text-4">WASAPI</span>
        </li>
        <li className="wd-cell">
          <span className="wd-cell__w m-text-4">WaveRT</span>
        </li>
        <li className="wd-cell">
          <span className="wd-cell__w m-text-4">SPSC Ring</span>
        </li>
        <li className="wd-cell">
          <span className="wd-cell__w m-text-4">Cubic Sync</span>
        </li>
        <li className="wd-cell">
          <span className="wd-cell__w m-text-4">Drift Lock</span>
        </li>
        <li className="wd-cell">
          <span className="wd-cell__w m-text-4">0–500 ms</span>
        </li>
        <li className="wd-cell">
          <span className="wd-cell__w m-text-4">Per-Device</span>
        </li>
        <li className="wd-cell">
          <span className="wd-cell__w m-text-4">Mute Toggle</span>
        </li>
        <li className="wd-cell">
          <span className="wd-cell__w m-text-4">Peak Meter</span>
        </li>
        <li className="wd-cell">
          <span className="wd-cell__w m-text-4">Chirp Sync</span>
        </li>
        <li className="wd-cell">
          <span className="wd-cell__w m-text-4">Auto-Estimate</span>
        </li>
        <li className="wd-cell">
          <span className="wd-cell__w m-text-4">Low Latency</span>
        </li>
        <li className="wd-cell">
          <span className="wd-cell__w m-text-4">Balanced</span>
        </li>
        <li className="wd-cell">
          <span className="wd-cell__w m-text-4">Stable</span>
        </li>
        <li className="wd-cell">
          <span className="wd-cell__w m-text-4">Presets</span>
        </li>
        <li className="wd-cell">
          <span className="wd-cell__w m-text-4">System Tray</span>
        </li>
        <li className="wd-cell">
          <span className="wd-cell__w m-text-4">Offline</span>
        </li>
        <li className="wd-cell">
          <span className="wd-cell__w m-text-4">Open Source</span>
        </li>
      </ul>
      <p className="m-text-5 wd-note">* SoundFork prefers high-quality Bluetooth A2DP stereo output and warns automatically if a headset drops to Hands-Free (mono) mode.</p>
    </section>
  );
}
