// Lazy native gateway scene. Static mode keeps the same journal action usable without WebGL.
import React, { useEffect, useLayoutEffect, useRef, useState, useSyncExternalStore } from 'react';
import './vinaScene.css';

const motionQuery = '(prefers-reduced-motion: reduce)';
function sceneMotionAllowed() {
  if (typeof window === 'undefined') return false;
  const root = document.documentElement;
  return !window.matchMedia(motionQuery).matches && root.dataset.vm !== 'off' &&
    root.dataset.vcMicro !== 'off' && !root.hasAttribute('data-vm-lite');
}
function subscribeSceneMotion(notify) {
  const media = window.matchMedia(motionQuery);
  const observer = new MutationObserver(notify);
  observer.observe(document.documentElement, { attributes: true, attributeFilter: ['data-vm', 'data-vc-micro', 'data-vm-lite'] });
  media.addEventListener?.('change', notify);
  if (!media.addEventListener) media.addListener?.(notify);
  return () => {
    observer.disconnect();
    media.removeEventListener?.('change', notify);
    if (!media.removeEventListener) media.removeListener?.(notify);
  };
}

/** load: lazy native stage module; data/items remain the existing 3D scene inputs only. */
export function VinaScene({ load, data, items = [], onPick, label, className = '' }) {
  const canvas = useRef(null);
  const stage = useRef(null);
  const journal = useRef(null);
  const keys = useRef(null);
  const focusedLane = useRef(false);
  const latest = useRef({});
  latest.current = { load, data, onPick };
  const allowed = useSyncExternalStore(subscribeSceneMotion, sceneMotionAllowed, () => false);
  const [phase, setPhase] = useState('loading');
  const [on, setOn] = useState(-1);
  const ready = allowed && phase === 'ready';
  const view = !allowed ? 'static' : ready ? 'ready' : phase === 'unavailable' ? 'unavailable' : 'loading';

  useEffect(() => {
    if (!allowed) {
      setPhase('static');
      setOn(-1);
      return undefined;
    }
    let gone = false;
    let started = false;
    let failed = false;
    let timer = 0;
    let owned = null;
    let loaded = null;
    setPhase('loading');
    setOn(-1);
    function stopOwned() {
      const current = owned;
      owned = null;
      if (stage.current === current) stage.current = null;
      if (current) current.stop();
    }
    function unavailable() {
      if (gone || failed) return;
      failed = true;
      try { stopOwned(); } catch { /* a lost renderer has already stopped its frame loop */ }
      setOn(-1);
      setPhase('unavailable');
    }
    function mountLoaded() {
      if (gone || failed || owned || !loaded || document.hidden || !canvas.current || !sceneMotionAllowed()) return;
      const [{ createStage }, { build }] = loaded;
      loaded = null;
      try {
        owned = createStage(canvas.current, build, {
          data: latest.current.data,
          onHover: (i) => { if (!gone && !failed) setOn(i); },
          onPick: latest.current.onPick && ((i) => latest.current.onPick?.(i)),
          onReady: () => { if (!gone && !failed) setPhase('ready'); },
          onLost: unavailable,
        });
        if (failed) stopOwned();
        else stage.current = owned;
      } catch { unavailable(); }
    }
    function schedule() {
      if (gone || failed || document.hidden || !sceneMotionAllowed()) return;
      if (loaded) { mountLoaded(); return; }
      if (started || timer) return;
      timer = window.setTimeout(() => {
        timer = 0;
        if (gone || document.hidden || !sceneMotionAllowed()) return;
        started = true;
        Promise.resolve().then(() => Promise.all([import('./stage.js'), latest.current.load()])).then((modules) => {
          if (gone || failed) return;
          loaded = modules;
          mountLoaded(); // if hidden during import, the visible event will mount it later
        }).catch(unavailable);
      }, 60); // let the native numbers paint first
    }
    document.addEventListener('visibilitychange', schedule);
    schedule();
    return () => {
      gone = true;
      window.clearTimeout(timer);
      document.removeEventListener('visibilitychange', schedule);
      try { stopOwned(); } catch { /* teardown was already attempted */ }
    };
  }, [allowed]);

  useEffect(() => { stage.current?.setData(data); }, [data]);
  useLayoutEffect(() => {
    if (!ready && focusedLane.current) {
      focusedLane.current = false;
      if (!document.hidden) journal.current?.focus({ preventScroll: true });
    }
  }, [ready]);
  const focus = (i) => { setOn(i); stage.current?.focus(i); };
  const now = ready ? items[on] : null;
  const status = view === 'static' ? 'Chế độ tĩnh' : view === 'unavailable' ? 'Đồ họa 3D không khả dụng' : 'Đang tải đồ họa 3D';

  return (
    <div className={`vs${ready ? ' is-ready' : ''} ${className}`} data-scene-mode={view} data-hover={on} role="group" aria-label={label}>
      {allowed && phase !== 'unavailable' && <canvas ref={canvas} aria-hidden="true" />}
      {!ready && <div className="vs-fallback">
        <div className="vs-static-brand">
          <svg viewBox="0 0 64 64" width="54" height="54" fill="none" aria-hidden="true" focusable="false">
            <path d="M32 6 54 16v17c0 12-9 21-22 26C19 54 10 45 10 33V16L32 6Z" stroke="currentColor" strokeWidth="2"/>
            <path d="M22 26v12m0-12 5 7 5-7v12m10-12h-5v12h5v-5h-3" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"/>
          </svg>
          <div><strong>MiniGate Gateway</strong><p>{label}</p></div>
        </div>
        <p className="vs-static-status" role="status">{status}</p>
      </div>}
      {onPick && <button ref={journal} className="vs-open-journal" type="button" onClick={() => onPick()}>Mở nhật ký cổng</button>}
      {ready && <div className="vs-keys" ref={keys}>
        {items.map((it, i) => <button key={`${it.label}:${i}`} type="button" onFocus={() => { focusedLane.current = true; focus(i); }} onBlur={(e) => { if (e.relatedTarget && !keys.current?.contains(e.relatedTarget)) focusedLane.current = false; focus(-1); }} onClick={() => onPick?.(i)}>{`${it.label}: ${it.note}`}</button>)}
      </div>}
      {ready && <p className="vs-now" aria-hidden="true">{now && <><span>{now.label}</span> <strong>{now.note}</strong></>}</p>}
    </div>
  );
}
