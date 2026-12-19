import type { CSSProperties } from 'react';

const REPO_URL = 'https://github.com/Tanush-Gupta1812/SoundFork';

/** footer: giant wordmark, four link columns, social icons and legal line with Design: 8B credit */
export default function Footer() {
  return (
    <footer id="footer" className="ft" data-8b-section="footer">
      <div className="ft-head">
        <p className="ft-mark m-text-3" style={{ '--len': "9" } as CSSProperties}>SoundFork</p>
      </div>
      <div className="ft-cols">
        <div className="m-surface ft-col">
          <h2 className="m-text-4">SoundFork</h2>
          <p className="m-text-5">Open-source Windows 10/11 multi-output audio mirroring with adaptive drift sync.</p>
        </div>
        <nav className="m-surface ft-col" aria-label="Footer">
          <h2 className="m-text-4">Sections</h2>
          {" "}
          <a className="m-link m-text-5" href="#course">Audio pipeline</a>
          {" "}
          <a className="m-link m-text-5" href="#live">Build phases</a>
          {" "}
          <a className="m-link m-text-5" href="#teams">Quick setup</a>
          {" "}
          <a className="m-link m-text-5" href="#journal">Tech specs</a>
        </nav>
        <div className="m-surface ft-col">
          <h2 className="m-text-4">Docs</h2>
          {" "}
          <a className="m-link m-text-5" href={REPO_URL} target="_blank" rel="noreferrer">Repository</a>
          {" "}
          <a className="m-link m-text-5" href={`${REPO_URL}/blob/main/Docs/Phase3VmDriverTesting.md`} target="_blank" rel="noreferrer">VM Driver Guide</a>
          {" "}
          <a className="m-link m-text-5" href={`${REPO_URL}/blob/main/Docs/DriverSigningGuide.md`} target="_blank" rel="noreferrer">Driver Signing Guide</a>
        </div>
        <div className="m-surface ft-col">
          <h2 className="m-text-4">Project</h2>
          <ul className="ft-social" data-8b-items=":scope > li">
            <li>
              <a className="m-icon-btn" href={REPO_URL} target="_blank" rel="noreferrer" aria-label="SoundFork on GitHub">
                <svg viewBox="0 0 24 24" aria-hidden="true">
                  <path d="M9 19c-4 1.2-4-2-6-2.5m12 4.5v-3.5a3 3 0 0 0-.9-2.3c3-.3 6-1.5 6-6.5a5 5 0 0 0-1.3-3.5 4.7 4.7 0 0 0-.1-3.5s-1.1-.3-3.6 1.3a12.4 12.4 0 0 0-6.2 0C6.4 1.4 5.3 1.7 5.3 1.7a4.7 4.7 0 0 0-.1 3.5A5 5 0 0 0 4 8.7c0 5 3 6.2 6 6.5a3 3 0 0 0-.9 2.3V21" />
                </svg>
              </a>
            </li>
            <li>
              <a className="m-icon-btn" href={`${REPO_URL}/releases`} target="_blank" rel="noreferrer" aria-label="SoundFork releases">
                <svg viewBox="0 0 24 24" aria-hidden="true">
                  <path d="M12 4v11m0 0-4.5-4.5M12 15l4.5-4.5M5 19.5h14" />
                </svg>
              </a>
            </li>
            <li>
              <a className="m-icon-btn" href={`${REPO_URL}/issues`} target="_blank" rel="noreferrer" aria-label="SoundFork issues">
                <svg viewBox="0 0 24 24" aria-hidden="true">
                  <path d="M3.5 11.5 20.5 4l-7.5 17-2.2-7.3z" />
                </svg>
              </a>
            </li>
          </ul>
        </div>
      </div>
      <div className="ft-legal">
        <p className="m-text-5">© 2026 SoundFork · MIT License · Design: <a href="https://8b.com/" style={{ color: "inherit" }} data-8b-credit="">8B</a>. Runs offline on Windows 10/11 x64 with zero telemetry.</p>
        <p className="m-text-5">
          <a className="m-link" href="#opening">Back to the top</a>
        </p>
      </div>
    </footer>
  );
}
