/** course: black column with numeral 2, stepped heading, 6-stage audio pipeline ledger */
export default function Course() {
  return (
    <section id="course" className="cr" data-8b-section="course">
      <div className="cr-num">
        <p className="cr-num__n m-text-6">2.</p>
      </div>
      <div className="cr-main">
        <h2 className="m-text-2 cr-h2" data-8b-motion="step"><span className="m-text-2__line">Six stages,</span> <span className="m-text-2__line">one clean mirror</span></h2>
        <p className="m-text cr-lead">Windows sends audio to your virtual speaker. SoundFork captures it once and feeds an isolated real-time pipeline to every selected output.</p>
        <ol className="cr-ledger" data-8b-items=":scope > li">
          <li className="cr-row">
            <span className="cr-row__wk m-text-5">Stage 1</span>
            <h3 className="m-text-4">Loopback Capture</h3>
            <p className="m-text-5 cr-row__txt">Event-driven shared-mode WASAPI captures pre-volume audio from the virtual speaker endpoint.</p>
          </li>
          <li className="cr-row">
            <span className="cr-row__wk m-text-5">Stage 2</span>
            <h3 className="m-text-4">Master Volume</h3>
            <p className="m-text-5 cr-row__txt">Reads Windows endpoint volume and mute via IAudioEndpointVolume and applies it exactly once.</p>
          </li>
          <li className="cr-row">
            <span className="cr-row__wk m-text-5">Stage 3</span>
            <h3 className="m-text-4">SPSC Ring Buffer</h3>
            <p className="m-text-5 cr-row__txt">Each output owns a pre-allocated, lock-free single-producer/single-consumer float buffer.</p>
          </li>
          <li className="cr-row">
            <span className="cr-row__wk m-text-5">Stage 4</span>
            <h3 className="m-text-4">Drift &amp; Resample</h3>
            <p className="m-text-5 cr-row__txt">A PI controller tracks fill error and drives a 4-point Catmull-Rom resampler per device.</p>
          </li>
          <li className="cr-row">
            <span className="cr-row__wk m-text-5">Stage 5</span>
            <h3 className="m-text-4">Delay &amp; Gain</h3>
            <p className="m-text-5 cr-row__txt">Applies 0–500 ms per-device delay, individual volume, mute, and live peak level metering.</p>
          </li>
          <li className="cr-row">
            <span className="cr-row__wk m-text-5">Stage 6</span>
            <h3 className="m-text-4">Fault Recovery</h3>
            <p className="m-text-5 cr-row__txt">Disconnects tear down only the affected stream and reconnect automatically with backoff.</p>
          </li>
        </ol>
        <div className="cr-foot">
          <p className="cr-price"><span className="m-text-4">100% Free</span> <span className="m-text-5">MIT-licensed, offline, and runs without administrator rights.</span></p>
          {" "}
          <a className="m-btn-2" href="#teams">
            <svg className="m-btn-2__icon" viewBox="0 0 24 24" aria-hidden="true">
              <path d="M12 4v11m0 0-4.5-4.5M12 15l4.5-4.5M5 19.5h14" />
            </svg>
            <span className="m-btn-2__label">Setup guide</span>
          </a>
        </div>
      </div>
    </section>
  );
}
