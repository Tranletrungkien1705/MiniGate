import React from 'react';
import { SuitePendingStage, useSuiteChrome, useSuiteMotionPolicy } from './suiteMotion.jsx';
import './gateMotion.css';

// A real touch pointer does not reliably set :active in Chromium. Give the native
// control a static press rim instead, without capturing or consuming its event.
function bindGateTouchPress(root) {
  if (!root) return undefined;
  let held = null;
  function clear() {
    if (held) held.control.removeAttribute('data-gate-touch-pressed');
    held = null;
  }
  function down(e) {
    if (!e.isTrusted || e.pointerType !== 'touch' || !e.isPrimary || e.button !== 0 || document.hidden) return;
    clear();
    const control = e.target.closest?.('.vsky-topbar button,[data-suite-action]');
    if (!control || !root.contains(control) || control.matches(':disabled,[aria-disabled="true"]') || control.closest('[inert]')) return;
    held = { control, pointerId: e.pointerId, x: e.clientX, y: e.clientY };
    control.setAttribute('data-gate-touch-pressed', 'true');
  }
  function move(e) {
    if (held?.pointerId === e.pointerId && Math.hypot(e.clientX - held.x, e.clientY - held.y) >= 12) clear();
  }
  function end(e) {
    if (held?.pointerId === e.pointerId) clear();
  }
  const options = { capture: true, passive: true };
  root.addEventListener('pointerdown', down, options);
  window.addEventListener('pointermove', move, options);
  for (const event of ['pointerup', 'pointercancel', 'lostpointercapture']) window.addEventListener(event, end, options);
  window.addEventListener('blur', clear);
  window.addEventListener('pagehide', clear);
  document.addEventListener('visibilitychange', clear);
  return () => {
    clear();
    root.removeEventListener('pointerdown', down, true);
    window.removeEventListener('pointermove', move, true);
    for (const event of ['pointerup', 'pointercancel', 'lostpointercapture']) window.removeEventListener(event, end, true);
    window.removeEventListener('blur', clear);
    window.removeEventListener('pagehide', clear);
    document.removeEventListener('visibilitychange', clear);
  };
}

// The gateway keeps its own night-time telemetry scene; this adapter owns only shell and session.
export function GateChrome({ children }) {
  const ref = useSuiteChrome();
  React.useEffect(() => bindGateTouchPress(ref.current), [ref]);
  const policy = useSuiteMotionPolicy();
  return <div ref={ref} className="vsky-shell gate-motion-root" data-suite-motion-root="" data-gate-micro={(policy & 2) ? 'on' : 'off'}>{children}</div>;
}

export function GatePending({ label }) {
  return <SuitePendingStage full scene="session" label={label} brand="MiniGate" className="gate-pending" />;
}
