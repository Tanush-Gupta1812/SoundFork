import IdleBand from '@/components/ui/IdleBand';

const REPO_URL = 'https://github.com/Tanush-Gupta1812/SoundFork';

/** opening: running band of capabilities, numeral 1 column, main headline, action buttons and 3 core pillars */
export default function Opening() {
  return (
    <section id="opening" className="op" data-8b-section="opening">
      <div className="op-next">
        <IdleBand>
          <ul className="op-band__track" data-8b-items=":scope > li">
            <li className="op-band__item m-text-7">Laptop speakers + Bluetooth <span className="op-band__who">Simultaneous</span><svg className="m-ast" viewBox="-50 -50 100 100" aria-hidden="true" focusable="false"><path d="M-8-48h16v96h-16z" /><path d="M-8-48h16v96h-16z" transform="rotate(60)" /><path d="M-8-48h16v96h-16z" transform="rotate(-60)" /></svg></li>
            <li className="op-band__item m-text-7">Independent clock drift lock <span className="op-band__who">Cubic DSP</span><svg className="m-ast" viewBox="-50 -50 100 100" aria-hidden="true" focusable="false"><path d="M-8-48h16v96h-16z" /><path d="M-8-48h16v96h-16z" transform="rotate(60)" /><path d="M-8-48h16v96h-16z" transform="rotate(-60)" /></svg></li>
            <li className="op-band__item m-text-7">0–500 ms per-device delay <span className="op-band__who">Acoustic Sync</span><svg className="m-ast" viewBox="-50 -50 100 100" aria-hidden="true" focusable="false"><path d="M-8-48h16v96h-16z" /><path d="M-8-48h16v96h-16z" transform="rotate(60)" /><path d="M-8-48h16v96h-16z" transform="rotate(-60)" /></svg></li>
            <li className="op-band__item m-text-7">Offline, zero telemetry <span className="op-band__who">WinUI 3 + WASAPI</span><svg className="m-ast" viewBox="-50 -50 100 100" aria-hidden="true" focusable="false"><path d="M-8-48h16v96h-16z" /><path d="M-8-48h16v96h-16z" transform="rotate(60)" /><path d="M-8-48h16v96h-16z" transform="rotate(-60)" /></svg></li>
          </ul>
        </IdleBand>
        <div className="op-grid">
          <div className="op-num">
            <span className="op-num__ink" />
            {" "}
            <p className="op-num__n m-text-6">1.</p>
          </div>
          <div className="op-main">
            <h1 id="opening-title" className="m-text-2 op-h2"><span className="m-text-2__line">One virtual speaker,</span> <span className="m-text-2__line">every output at once.</span></h1>
            <div className="op-actions">
              <a className="m-btn" href={REPO_URL} target="_blank" rel="noreferrer">
                <svg className="m-btn__icon" viewBox="0 0 24 24" aria-hidden="true">
                  <path d="M12 4v11m0 0-4.5-4.5M12 15l4.5-4.5M5 19.5h14" />
                </svg>
                <span className="m-btn__label">Get SoundFork</span>
              </a>
              {" "}
              <a className="m-btn-2" href="#course">
                <svg className="m-btn-2__icon" viewBox="0 0 24 24" aria-hidden="true">
                  <path d="M8 5.5v13l10.5-6.5z" />
                </svg>
                <span className="m-btn-2__label">How it works</span>
              </a>
            </div>
            <ul className="op-cards" data-8b-items=":scope > li">
              <li className="m-surface op-card">
                <span className="m-icon" aria-hidden="true">
                  <svg viewBox="0 0 24 24">
                    <circle cx="12" cy="12" r="2.4" />
                    <path d="M8 8a5.7 5.7 0 0 0 0 8M16 8a5.7 5.7 0 0 1 0 8M5 5a10 10 0 0 0 0 14M19 5a10 10 0 0 1 0 14" />
                  </svg>
                </span>
                {" "}
                <h3 className="m-text-4">Any Output Mix</h3>
                <p className="m-text-5">Mirror system audio to built-in speakers, wired headphones, USB DACs, HDMI monitors, and Bluetooth devices simultaneously.</p>
              </li>
              <li className="m-surface op-card">
                <span className="m-icon" aria-hidden="true">
                  <svg viewBox="0 0 24 24">
                    <circle cx="12" cy="13.5" r="7" />
                    <path d="M12 13.5V9.5M9.5 3h5M18 6.5l1.6-1.6" />
                  </svg>
                </span>
                {" "}
                <h3 className="m-text-4">Acoustic Mic Sync</h3>
                <p className="m-text-5">Align faster speakers to slower Bluetooth devices with 0–500 ms delay, Auto-estimate, or microphone chirp calibration.</p>
              </li>
              <li className="m-surface op-card">
                <span className="m-icon" aria-hidden="true">
                  <svg viewBox="0 0 24 24">
                    <circle cx="12" cy="6.5" r="2.5" />
                    <circle cx="5.8" cy="16.5" r="2.5" />
                    <circle cx="18.2" cy="16.5" r="2.5" />
                    <path d="M10.6 8.7 7.2 14.3M13.4 8.7l3.4 5.6M8.3 16.5h7.4" />
                  </svg>
                </span>
                {" "}
                <h3 className="m-text-4">Fault Isolation</h3>
                <p className="m-text-5">Each device runs on an independent lock-free ring buffer. Unplugging one speaker never interrupts the others.</p>
              </li>
            </ul>
          </div>
        </div>
      </div>
    </section>
  );
}
