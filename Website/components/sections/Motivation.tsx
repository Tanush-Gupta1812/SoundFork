import type { CSSProperties } from 'react';

/** motivation: giant word Resampling with asterisk, boxed heading, rules, link, footnote and studio photo */
export default function Motivation() {
  return (
    <section id="motivation" className="mv" data-8b-section="motivation">
      <div className="mv-head">
        <p className="mv-word m-text-3" style={{ '--len': "10" } as CSSProperties} data-8b-split="chars">Resampling</p>
        {" "}
        <span className="mv-ast">
          <svg className="m-ast" viewBox="-50 -50 100 100" aria-hidden="true" focusable="false">
            <path d="M-8-48h16v96h-16z" />
            <path d="M-8-48h16v96h-16z" transform="rotate(60)" />
            <path d="M-8-48h16v96h-16z" transform="rotate(-60)" />
          </svg>
        </span>
      </div>
      <div className="mv-body">
        <div className="mv-copy">
          <h2 className="m-text-2 mv-box">
            <span className="m-text-2__line">Zero clicks, zero drift.</span>
          </h2>
          <p className="m-text mv-text">Two audio devices never share the exact same hardware clock. SoundFork measures each ring buffer's fill level in real time and applies smooth Catmull-Rom cubic resampling so 44.1 kHz, 48 kHz, and wireless outputs stay locked for hours.</p>
          <ul className="mv-rules" data-8b-items=":scope > li">
            <li className="m-text">Zero heap allocations or locks on audio threads</li>
            <li className="m-text">PI drift controller tracks clock skew smoothly</li>
            <li className="m-text">Windows endpoint volume applied once—never doubled</li>
          </ul>
          <p className="mv-more">
            <a className="m-link" href="#course">Inspect the 6-stage pipeline</a>
          </p>
          <p className="m-text-5 mv-note">* Resampling: adaptive fractional rate control keeps independent hardware clocks in lockstep without audible glitches.</p>
        </div>
        <figure className="m-frame mv-photo">
          <img src="https://images.unsplash.com/photo-1598488035139-bdbb2231ce04?auto=format&fit=crop&w=900&q=70" alt="Audio mixing console and studio monitors in warm lighting" width="1600" height="2400" loading="lazy" />
        </figure>
      </div>
    </section>
  );
}
