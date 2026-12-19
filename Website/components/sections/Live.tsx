import type { CSSProperties } from 'react';

const REPO_URL = 'https://github.com/Tanush-Gupta1812/SoundFork';

/** live: project roadmap and milestones across Phases 1-4 */
export default function Live() {
  return (
    <section id="live" className="lv" data-8b-section="live">
      <div className="lv-side">
        <figure className="m-frame lv-photo" data-8b-motion="frame">
          <img src="https://images.unsplash.com/photo-1545454675-3531b543be5d?auto=format&fit=crop&w=920&q=70" alt="Dual studio speakers on a desk setup" width="1600" height="1069" loading="lazy" />
        </figure>
        <p className="m-text-5 lv-cap">Four engineered phases—from lock-free WASAPI engine to a signed virtual speaker driver.</p>
      </div>
      <div className="lv-main">
        <h2 className="m-text-2 lv-h2" data-8b-motion="step"><span className="m-text-2__line">Built in</span> <span className="m-text-2__line">four phases</span></h2>
        <ol className="lv-list" data-8b-items=":scope > li">
          <li className="lv-row" style={{ '--live-li-lv-row-translate-from': "8.516vw", '--live-li-lv-row-translate-from-m': "26px" } as CSSProperties}>
            <time className="lv-date m-text-4" dateTime="2026-11">Phase 1</time>
            <div className="lv-what">
              <h3 className="m-text-4">Core Mirroring Engine &amp; CLI</h3>
              <p className="m-text-5 lv-meta">WASAPI loopback · SPSC ring buffer · Cubic resampler</p>
            </div>
            <a className="m-link m-text-5 lv-book" href={REPO_URL} target="_blank" rel="noreferrer">View source</a>
          </li>
          <li className="lv-row" style={{ '--live-li-lv-row-translate-from': "17.031vw", '--live-li-lv-row-translate-from-m': "52px" } as CSSProperties}>
            <time className="lv-date m-text-4" dateTime="2026-11">Phase 2</time>
            <div className="lv-what">
              <h3 className="m-text-4">WinUI 3 Desktop App + VB-CABLE</h3>
              <p className="m-text-5 lv-meta">Mica UI · Presets · System tray · Acoustic Mic Sync</p>
            </div>
            <a className="m-link m-text-5 lv-book" href="#journal">See specs</a>
          </li>
          <li className="lv-row" style={{ '--live-li-lv-row-translate-from': "25.547vw", '--live-li-lv-row-translate-from-m': "78px" } as CSSProperties}>
            <time className="lv-date m-text-4" dateTime="2026-11">Phase 3</time>
            <div className="lv-what">
              <h3 className="m-text-4">SoundFork Speaker WDK Driver</h3>
              <p className="m-text-5 lv-meta">SysVAD-based render-only WaveRT driver · VM test-signed</p>
            </div>
            <a className="m-link m-text-5 lv-book" href={`${REPO_URL}/blob/main/Docs/Phase3VmDriverTesting.md`} target="_blank" rel="noreferrer">VM guide</a>
          </li>
          <li className="lv-row" style={{ '--live-li-lv-row-translate-from': "34.063vw", '--live-li-lv-row-translate-from-m': "104px" } as CSSProperties}>
            <time className="lv-date m-text-4" dateTime="2026-11">Phase 4</time>
            <div className="lv-what">
              <h3 className="m-text-4">Release Installer &amp; Signing Guide</h3>
              <p className="m-text-5 lv-meta">Self-contained win-x64 · Partner Center &amp; WHCP/HLK docs</p>
            </div>
            <a className="m-link m-text-5 lv-book" href={`${REPO_URL}/blob/main/Docs/DriverSigningGuide.md`} target="_blank" rel="noreferrer">Signing docs</a>
          </li>
          <li className="lv-row" style={{ '--live-li-lv-row-translate-from': "42.578vw", '--live-li-lv-row-translate-from-m': "130px" } as CSSProperties}>
            <time className="lv-date m-text-4" dateTime="2026-12">Update</time>
            <div className="lv-what">
              <h3 className="m-text-4">Acoustic Mic Chirp Calibration</h3>
              <p className="m-text-5 lv-meta">Automatic speaker delay measurement via microphone</p>
            </div>
            <a className="m-link m-text-5 lv-book" href="#teams">Try it</a>
          </li>
          <li className="lv-row" style={{ '--live-li-lv-row-translate-from': "51.094vw", '--live-li-lv-row-translate-from-m': "156px" } as CSSProperties}>
            <time className="lv-date m-text-4" dateTime="2026-12">Tests</time>
            <div className="lv-what">
              <h3 className="m-text-4">DSP, Drift &amp; Device Test Suite</h3>
              <p className="m-text-5 lv-meta">xUnit coverage for ring buffer, resampler, and chirp analyzer</p>
            </div>
            <a className="m-link m-text-5 lv-book" href={REPO_URL} target="_blank" rel="noreferrer">Run tests</a>
          </li>
        </ol>
      </div>
    </section>
  );
}
