import ContactForm from '@/components/ui/ContactForm';

const REPO_URL = 'https://github.com/Tanush-Gupta1812/SoundFork';

/** contact: project links and feedback form */
export default function Contact() {
  return (
    <section id="contact" className="ct" data-8b-section="contact">
      <div className="ct-info">
        <h2 className="m-text-2 ct-h2" data-8b-motion="step"><span className="m-text-2__line">Report an issue</span> <span className="m-text-2__line">or contribute</span></h2>
        <p className="m-text ct-lead">Found a device quirk, Bluetooth adapter edge case, or driver question? Open an issue on GitHub or send feedback.</p>
        <ul className="ct-lines" data-8b-items=":scope > li">
          <li>
            <span className="m-text-5 ct-k">GitHub</span>
            <a className="m-link" href={REPO_URL} target="_blank" rel="noreferrer">Tanush-Gupta1812/SoundFork</a>
          </li>
          <li>
            <span className="m-text-5 ct-k">Issues</span>
            <a className="m-link" href={`${REPO_URL}/issues`} target="_blank" rel="noreferrer">Bug reports &amp; hardware logs</a>
          </li>
          <li>
            <span className="m-text-5 ct-k">License</span>
            <span>MIT (App) · Ms-PL (SysVAD Driver)</span>
          </li>
          <li>
            <span className="m-text-5 ct-k">Platform</span>
            <span>Windows 10 / 11 x64</span>
          </li>
        </ul>
        <p className="m-text-5 ct-note">
          <svg className="m-ast" data-8b-motion="tick" viewBox="-50 -50 100 100" aria-hidden="true" focusable="false" data-8b-enter="92%">
            <path d="M-8-48h16v96h-16z" />
            <path d="M-8-48h16v96h-16z" transform="rotate(60)" />
            <path d="M-8-48h16v96h-16z" transform="rotate(-60)" />
          </svg>
          <span>Include your exported rolling log file when reporting audio device compatibility issues.</span>
        </p>
      </div>
      <ContactForm />
    </section>
  );
}
