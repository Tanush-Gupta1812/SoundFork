/** founder: architecture note about SoundFork's clean layered design */
export default function Founder() {
  return (
    <section id="founder" className="fd" data-8b-section="founder">
      <figure className="m-frame fd-photo" data-8b-motion="frame">
        <img src="https://images.unsplash.com/photo-1511671782779-c97d3d27a1d4?auto=format&fit=crop&w=900&q=70" alt="Close-up of a studio microphone and headphones in warm studio light" width="1600" height="2400" loading="lazy" />
      </figure>
      <div className="fd-copy">
        <h2 className="m-text-2 fd-h2" data-8b-motion="step"><span className="m-text-2__line">Built for</span> <span className="m-text-2__line">everyday ears</span></h2>
        <div className="m-text fd-letter">
          <p>Windows makes it easy to pick one speaker, and frustrating to play two at once—especially when one is wired and the other is wireless Bluetooth with 180 ms of codec delay.</p>
          <p>SoundFork does one job cleanly: mirror system audio to your chosen outputs in native WinUI 3, with zero studio-mixer clutter and zero background telemetry.</p>
        </div>
        <p className="fd-sign"><span className="m-text-4">SoundFork</span> <span className="m-text-5 fd-role">.NET 10 LTS · WinUI 3 · WASAPI · WDK</span></p>
        <p className="fd-more">
          <a className="m-link" href="#live">See the four build phases</a>
        </p>
      </div>
    </section>
  );
}
