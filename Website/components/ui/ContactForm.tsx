'use client';

import { useState, type FormEvent } from 'react';

const REPO_ISSUES_URL = 'https://github.com/Tanush-Gupta1812/SoundFork/issues/new';
const SENT = 'Opening GitHub Issues with your prefilled message...';

/**
 * Feedback form that opens a prefilled GitHub Issue (no backend server required for static export).
 */
export default function ContactForm() {
  const [status, setStatus] = useState('');
  const submit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const form = event.currentTarget;
    if (!form.reportValidity()) return;

    const data = new FormData(form);
    const topic = String(data.get('topic') ?? 'Feedback');
    const name = String(data.get('name') ?? '');
    const message = String(data.get('message') ?? '');
    const title = encodeURIComponent(`[Website] ${topic}`);
    const body = encodeURIComponent(`From: ${name}\n\n${message}`);
    window.open(`${REPO_ISSUES_URL}?title=${title}&body=${body}`, '_blank', 'noopener,noreferrer');

    setStatus(SENT);
    form.reset();
  };
  return (
    <form className="ct-form" action={REPO_ISSUES_URL} method="get" onSubmit={submit}>
      <label className="ct-field">
        <span className="m-text-5 ct-label">Your name</span>
        <input className="m-field" type="text" name="name" autoComplete="name" required />
      </label>
      {" "}
      <label className="ct-field">
        <span className="m-text-5 ct-label">Windows version</span>
        <input className="m-field" type="text" name="windows" placeholder="e.g. Windows 11 24H2" required />
      </label>
      {" "}
      <label className="ct-field ct-field--wide">
        <span className="m-text-5 ct-label">Topic</span>
        <select className="m-field" name="topic">
          <option>Device compatibility report</option>
          <option>Bluetooth or sync question</option>
          <option>Driver build / VM testing</option>
          <option>Feature suggestion</option>
        </select>
      </label>
      {" "}
      <label className="ct-field ct-field--wide">
        <span className="m-text-5 ct-label">Message</span>
        <textarea className="m-field" name="message" rows={4} required />
      </label>
      {" "}
      <div className="ct-send">
        <button className="m-btn" type="submit">
          <svg className="m-btn__icon" viewBox="0 0 24 24" aria-hidden="true">
            <path d="M3.5 11.5 20.5 4l-7.5 17-2.2-7.3z" />
          </svg>
          <span className="m-btn__label">Open GitHub Issue</span>
        </button>
        {" "}
        <p className="m-text-5 ct-status" role="status" data-sent-text={SENT}>{status}</p>
      </div>
    </form>
  );
}
