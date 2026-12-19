import type { CSSProperties } from 'react';

const REPO_URL = 'https://github.com/Tanush-Gupta1812/SoundFork';

/** teams: giant word Together, numeral 3 column, photo and 3 quick-start setup steps */
export default function Teams() {
  return (
    <section id="teams" className="tm" data-8b-section="teams">
      <div className="tm-head">
        <p className="tm-word m-text-3" style={{ '--len': "8" } as CSSProperties}>Together</p>
        {" "}
        <span className="tm-ast">
          <svg className="m-ast" viewBox="-50 -50 100 100" aria-hidden="true" focusable="false">
            <path d="M-8-48h16v96h-16z" />
            <path d="M-8-48h16v96h-16z" transform="rotate(60)" />
            <path d="M-8-48h16v96h-16z" transform="rotate(-60)" />
          </svg>
        </span>
      </div>
      <div className="tm-grid">
        <div className="tm-num">
          <p className="tm-num__n m-text-6">3.</p>
        </div>
        <figure className="m-frame tm-photo">
          <img src="https://images.unsplash.com/photo-1589903308904-1010c2294adc?auto=format&fit=crop&w=1600&q=70" alt="Wireless headphones and laptop on a clean desk" width="1600" height="1067" loading="lazy" />
        </figure>
        <div className="tm-offer">
          <h2 className="m-text-2 tm-h2"><span className="m-text-2__line">Three steps</span> <span className="m-text-2__line">to multi-output</span></h2>
          <ul className="tm-formats" data-8b-items=":scope > li">
            <li className="tm-format">
              <h3 className="m-text-4">1. Set Virtual Speaker</h3>
              <p className="m-text-4 tm-price">Default Output</p>
              <p className="m-text-5">Select SoundFork Speaker (or VB-CABLE in Phase 2) in Windows Sound settings via the built-in shortcut.</p>
            </li>
            <li className="tm-format">
              <h3 className="m-text-4">2. Pick 2+ Devices</h3>
              <p className="m-text-4 tm-price">Mix &amp; Match</p>
              <p className="m-text-5">Check laptop speakers, wired headphones, USB DACs, HDMI displays, or Bluetooth speakers—each with its own slider.</p>
            </li>
            <li className="tm-format">
              <h3 className="m-text-4">3. Sync &amp; Save Preset</h3>
              <p className="m-text-4 tm-price">0–500 ms</p>
              <p className="m-text-5">Use Acoustic Mic Sync, Auto-estimate, or the repeating test click to align faster devices to slower ones.</p>
            </li>
          </ul>
          <p className="tm-act">
            <a className="m-btn" href={REPO_URL} target="_blank" rel="noreferrer">
              <svg className="m-btn__icon" viewBox="0 0 24 24" aria-hidden="true">
                <path d="M12 4v11m0 0-4.5-4.5M12 15l4.5-4.5M5 19.5h14" />
              </svg>
              <span className="m-btn__label">Clone &amp; build</span>
            </a>
          </p>
          <p className="m-text-5 tm-note">* Together: every speaker in the room plays the same stream, at the same instant, under your Windows volume key.</p>
        </div>
      </div>
    </section>
  );
}
