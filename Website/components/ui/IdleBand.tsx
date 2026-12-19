'use client';

import { useEffect, useRef, type ReactNode } from 'react';

/**
 * The running band of quotes: marked is-idle while it is off screen, so its CSS pauses the animation.
 * The class is toggled on the element, not rendered from state: the opening scene adds its own is-running class to it.
 */
export default function IdleBand({ children }: { children: ReactNode }) {
  const ref = useRef<HTMLDivElement>(null);
  useEffect(() => {
    const element = ref.current;
    if (!element || !('IntersectionObserver' in window)) return;
    const observer = new IntersectionObserver(entries => entries.forEach(entry => element.classList.toggle('is-idle', !entry.isIntersecting)));
    observer.observe(element);
    return () => observer.disconnect();
  }, []);
  return <div ref={ref} className="op-band" role="region" aria-label="What members say">{children}</div>;
}
