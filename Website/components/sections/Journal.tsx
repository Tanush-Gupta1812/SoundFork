import type { CSSProperties } from 'react';

const REPO_URL = 'https://github.com/Tanush-Gupta1812/SoundFork';

/** journal: technical architecture specs, three visual frames, four facts, and GitHub release CTA */
export default function Journal() {
  return (
    <section id="journal" className="jr" data-8b-section="journal">
      <div className="jr-head">
        <h2 className="m-text-2 jr-h2" data-8b-motion="step"><span className="m-text-2__line">Cleanly</span> <span className="m-text-2__line">Engineered</span></h2>
        <p className="m-text jr-lead">Built on .NET 10 LTS, WinUI 3 (Windows App SDK 2.7.0), direct WASAPI COM interop, and a stripped-down SysVAD WDK driver.</p>
      </div>
      <div className="jr-pile" data-8b-items=":scope > figure" data-8b-fixed="3">
        <figure className="m-frame jr-photo" style={{ '--journal-figure-m-frame-rotate-from': "-8deg" } as CSSProperties}>
          <img src="https://images.unsplash.com/photo-1558403194-611308249627?auto=format&fit=crop&w=670&q=70" alt="Audio waveforms and studio equipment" width="1600" height="1067" loading="lazy" />
        </figure>
        <figure className="m-frame jr-photo" style={{ '--journal-figure-m-frame-rotate-from': "5deg" } as CSSProperties}>
          <img src="https://images.unsplash.com/photo-1505740420928-5e560c06d30e?auto=format&fit=crop&w=650&q=70" alt="Over-ear wireless headphones on a minimal surface" width="1600" height="1067" loading="lazy" />
        </figure>
        <figure className="m-frame jr-photo" style={{ '--journal-figure-m-frame-rotate-from': "-2.5deg" } as CSSProperties}>
          <img src="https://images.unsplash.com/photo-1518770660439-4636190af475?auto=format&fit=crop&w=630&q=70" alt="Precision hardware circuitry close-up" width="1600" height="1066" loading="lazy" />
        </figure>
      </div>
      <div className="jr-buy">
        <ul className="jr-facts" data-8b-items=":scope > li">
          <li className="m-surface m-text-5">Windows 10 (19041+) &amp; Windows 11 x64</li>
          <li className="m-surface m-text-5">.NET 10 LTS · WinUI 3 Mica UI</li>
          <li className="m-surface m-text-5">Buffer profiles: Low latency / Balanced / Stable</li>
          <li className="m-surface m-text-5">MIT License · Zero third-party audio binaries</li>
        </ul>
        <div className="jr-act">
          <p className="m-text-4 jr-price">Open Source</p>
          {" "}
          <a className="m-btn-2" href={`${REPO_URL}/releases`} target="_blank" rel="noreferrer">
            <svg className="m-btn-2__icon" viewBox="0 0 24 24" aria-hidden="true">
              <path d="M12 4v11m0 0-4.5-4.5M12 15l4.5-4.5M5 19.5h14" />
            </svg>
            <span className="m-btn-2__label">Releases</span>
          </a>
        </div>
      </div>
    </section>
  );
}
