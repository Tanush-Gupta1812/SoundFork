/** faq: heading with note and five technical/practical questions */
export default function Faq() {
  return (
    <section id="faq" className="fq" data-8b-section="faq">
      <div className="fq-side">
        <h2 className="m-text-2 fq-h2" data-8b-motion="step"><span className="m-text-2__line">Fair</span> <span className="m-text-2__line">questions</span></h2>
        <p className="m-text-5 fq-note">
          <svg className="m-ast" data-8b-motion="tick" viewBox="-50 -50 100 100" aria-hidden="true" focusable="false" data-8b-enter="92%">
            <path d="M-8-48h16v96h-16z" />
            <path d="M-8-48h16v96h-16z" transform="rotate(60)" />
            <path d="M-8-48h16v96h-16z" transform="rotate(-60)" />
          </svg>
          <span>Everything about WASAPI loopback, Bluetooth limits, admin permissions, and driver signing.</span>
        </p>
      </div>
      <div className="fq-list" data-8b-items=":scope > details">
        <details className="fq-item">
          <summary className="fq-q">
            <span className="m-text-4">Does SoundFork need administrator rights?</span>
            <span className="fq-icon" aria-hidden="true" />
          </summary>
          <p className="m-text fq-a">No. The desktop app runs as a standard user. UAC elevation is requested only if you explicitly install or uninstall the kernel virtual speaker driver.</p>
        </details>
        <details className="fq-item">
          <summary className="fq-q">
            <span className="m-text-4">Why can't I run two Bluetooth speakers on one PC?</span>
            <span className="fq-icon" aria-hidden="true" />
          </summary>
          <p className="m-text fq-a">Most single-radio PC Bluetooth adapters allow only one active A2DP stereo stream at a time and reject a second with 0x88890008. SoundFork isolates the fault so your other devices keep playing; pairing a USB Bluetooth audio transmitter or LE Audio hardware removes this adapter limit.</p>
        </details>
        <details className="fq-item">
          <summary className="fq-q">
            <span className="m-text-4">How do I fix echo between laptop speakers and Bluetooth?</span>
            <span className="fq-icon" aria-hidden="true" />
          </summary>
          <p className="m-text fq-a">Open Sync devices and use Acoustic Mic Sync, Auto-estimate, or the repeating test click to delay the faster wired/built-in speaker (0–500 ms) until both align.</p>
        </details>
        <details className="fq-item">
          <summary className="fq-q">
            <span className="m-text-4">Does it collect telemetry or require internet?</span>
            <span className="fq-icon" aria-hidden="true" />
          </summary>
          <p className="m-text fq-a">Never. SoundFork is 100% offline with zero telemetry. Rolling diagnostic logs are stored locally only on your machine.</p>
        </details>
        <details className="fq-item">
          <summary className="fq-q">
            <span className="m-text-4">Can I use 44.1 kHz and 48 kHz devices together?</span>
            <span className="fq-icon" aria-hidden="true" />
          </summary>
          <p className="m-text fq-a">Yes. Each output pipeline converts sample rate, channel count, and bit depth independently and locks clocks via adaptive Catmull-Rom resampling.</p>
        </details>
      </div>
    </section>
  );
}
