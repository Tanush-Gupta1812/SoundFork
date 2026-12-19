'use client';

import { useEffect, useRef, useState } from 'react';

const LINKS = [
  { href: '#motivation', label: 'Engine' },
  { href: '#course', label: 'Pipeline' },
  { href: '#live', label: 'Phases' },
  { href: '#teams', label: 'Setup' },
  { href: '#journal', label: 'Specs' },
  { href: '#contact', label: 'Feedback' }
];

const REPO_URL = 'https://github.com/Tanush-Gupta1812/SoundFork';

/** navigation: top bar, sticky bar with boxed wordmark, six section links, GitHub action, social rail, phone menu overlay */
export default function Nav() {
  const [open, setOpen] = useState(false);
  const [hidden, setHidden] = useState(false);
  const openRef = useRef(false);
  const toggle = useRef<HTMLButtonElement>(null);
  const closeButton = useRef<HTMLButtonElement>(null);
  openRef.current = open;

  useEffect(() => {
    let last = window.scrollY, travel = 0;
    const onScroll = () => {
      const y = window.scrollY, delta = y - last;
      last = y;
      if (openRef.current) return;
      if (delta === 0) return;
      if (Math.sign(delta) !== Math.sign(travel)) travel = 0;
      travel += delta;
      if (y < 160) setHidden(false);
      else if (travel > 40) setHidden(true);
      else if (travel < -40) setHidden(false);
    };
    window.addEventListener('scroll', onScroll, { passive: true });
    return () => window.removeEventListener('scroll', onScroll);
  }, []);

  useEffect(() => {
    if (open) closeButton.current?.focus();
  }, [open]);

  const openMenu = () => {
    setOpen(true);
    window.motionKit?.wheel?.stop();
  };
  const closeMenu = () => {
    setOpen(false);
    window.motionKit?.wheel?.start();
    toggle.current?.focus();
  };
  const leaveMenu = () => {
    setOpen(false);
    window.motionKit?.wheel?.start();
  };

  return (
    <header id="navigation" className={'nav' + (hidden ? ' is-hidden' : '') + (open ? ' is-open' : '')} data-8b-section="navigation">
      <div className="nav__top">
        <p className="m-text-5">Open source (MIT): <a className="m-link" href={REPO_URL} target="_blank" rel="noreferrer">github.com/Tanush-Gupta1812/SoundFork</a></p>
        <p className="m-text-5 nav__phone">Target: <span>Windows 10 / 11 x64</span></p>
      </div>
      <div className="nav__bar">
        <a className="nav__logo" href="#opening" aria-label="SoundFork, back to the top">SoundFork</a>
        {" "}
        <nav className="nav__menu" aria-label="Main">
          <ul className="nav__list" data-8b-items=":scope > li">
            {LINKS.map(link => (
              <li key={link.href}>
                <a className="m-link-2" href={link.href}>{link.label}</a>
              </li>
            ))}
          </ul>
        </nav>
        <div className="nav__end">
          <a className="m-icon-btn nav__cart" href={`${REPO_URL}/releases`} target="_blank" rel="noreferrer" aria-label="View SoundFork releases on GitHub">
            {" "}
            <svg viewBox="0 0 24 24" aria-hidden="true">
              <path d="M12 4v11m0 0-4.5-4.5M12 15l4.5-4.5M5 19.5h14" />
            </svg>
            {" "}
          </a>
          {" "}
          <button className="m-icon-btn nav__toggle" type="button" aria-expanded={open} aria-controls="menu" aria-label="Open the menu" ref={toggle} onClick={openMenu}>
            {" "}
            <svg viewBox="0 0 24 24" aria-hidden="true">
              <path d="M4 8.5h16M4 15.5h16" />
            </svg>
            {" "}
          </button>
        </div>
      </div>
      <ul className="nav__rail" aria-label="SoundFork links">
        <li>
          <a className="m-icon-btn" href={REPO_URL} target="_blank" rel="noreferrer" aria-label="SoundFork on GitHub">
            <svg viewBox="0 0 24 24" aria-hidden="true">
              <path d="M9 19c-4 1.2-4-2-6-2.5m12 4.5v-3.5a3 3 0 0 0-.9-2.3c3-.3 6-1.5 6-6.5a5 5 0 0 0-1.3-3.5 4.7 4.7 0 0 0-.1-3.5s-1.1-.3-3.6 1.3a12.4 12.4 0 0 0-6.2 0C6.4 1.4 5.3 1.7 5.3 1.7a4.7 4.7 0 0 0-.1 3.5A5 5 0 0 0 4 8.7c0 5 3 6.2 6 6.5a3 3 0 0 0-.9 2.3V21" />
            </svg>
          </a>
        </li>
        <li>
          <a className="m-icon-btn" href="#course" aria-label="Audio pipeline">
            <svg viewBox="0 0 24 24" aria-hidden="true">
              <circle cx="12" cy="12" r="2.4" />
              <path d="M8 8a5.7 5.7 0 0 0 0 8M16 8a5.7 5.7 0 0 1 0 8M5 5a10 10 0 0 0 0 14M19 5a10 10 0 0 1 0 14" />
            </svg>
          </a>
        </li>
        <li>
          <a className="m-icon-btn" href="#contact" aria-label="Send feedback">
            <svg viewBox="0 0 24 24" aria-hidden="true">
              <path d="M3.5 11.5 20.5 4l-7.5 17-2.2-7.3z" />
            </svg>
          </a>
        </li>
      </ul>
      <div className="nav__overlay" id="menu" hidden={!open}>
        <div className="nav__top">
          <a className="nav__logo" href="#opening" onClick={leaveMenu}>SoundFork</a>
          {" "}
          <button className="m-icon-btn nav__close" type="button" aria-label="Close the menu" ref={closeButton} onClick={closeMenu}>
            {" "}
            <svg viewBox="0 0 24 24" aria-hidden="true">
              <path d="M6 6l12 12M18 6L6 18" />
            </svg>
            {" "}
          </button>
        </div>
        <nav aria-label="Mobile menu">
          <ul className="nav__m-list">
            {LINKS.map(link => (
              <li key={link.href}>
                <a className="m-text-2 nav__m-link" href={link.href} onClick={leaveMenu}>{link.label}</a>
              </li>
            ))}
          </ul>
        </nav>
        <div className="nav__m-foot">
          <p className="m-text-5"><a className="m-link" href={REPO_URL} target="_blank" rel="noreferrer">GitHub Repository</a></p>
          <p className="m-text-5">Windows 10 / 11 x64 · Offline · MIT</p>
        </div>
      </div>
    </header>
  );
}
