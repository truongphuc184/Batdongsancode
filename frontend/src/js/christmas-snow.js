/**
 * Christmas Side-Margin Snowfall Decoration
 * - Desktop (> 1024px): 32 flakes total (16 left 0%–12%, 16 right 88%–99%)
 * - Mobile / Tablet (<= 1024px): 10 flakes total (5 left 0%–5%, 5 right 95%–99%),
 *   size 8px–14px, opacity <= 0.5
 * - Zero layout thrash, GPU-composited CSS animations, strictly pointer-events: none
 */
(function () {
  'use strict';

  if (window.__bdsChristmasSnowInitialized) return;
  window.__bdsChristmasSnowInitialized = true;

  const BREAKPOINT_PX = 1024;
  const GLYPHS = ['❄', '❅', '❆', '❄', '❅', '•'];
  const ICE_COLORS = ['#bae6fd', '#93c5fd', '#7dd3fc', '#a5f3fc'];
  const SIGNIN_ICE_COLORS = ['#ffffff', '#e0f2fe', '#bae6fd', '#93c5fd', '#7dd3fc'];

  const CONFIG = {
    desktop: {
      perSide: 16,          // 32 bông tổng (trong khoảng 30–35 bông)
      minSize: 12,
      maxSize: 22,
      dotMinSize: 10,
      dotMaxSize: 15,
      minOpacity: 0.62,
      maxOpacity: 0.92,
      minFallSec: 8,
      maxFallSec: 16,
      minSwaySec: 2.8,
      maxSwaySec: 5.4,
      minSwayPx: 7,
      maxSwayPx: 16,
      minLanePct: 8,
      maxLanePct: 78,
      colors: ICE_COLORS
    },
    mobile: {
      perSide: 5,           // 10 bông tổng (trong khoảng 8–10 bông)
      minSize: 8,
      maxSize: 14,
      dotMinSize: 8,
      dotMaxSize: 11,
      minOpacity: 0.36,
      maxOpacity: 0.50,     // Độ mờ tối đa 0.5 theo chuẩn mobile
      minFallSec: 9,
      maxFallSec: 15,
      minSwaySec: 2.6,
      maxSwaySec: 4.8,
      minSwayPx: 1.5,
      maxSwayPx: 3.5,
      minLanePct: 2,
      maxLanePct: 32,
      colors: ICE_COLORS
    },
    signinDesktop: {
      perSide: 34,          // 68 bông tổng hai bên khung đăng nhập (nhiều tuyết, lung linh hơn)
      minSize: 11,
      maxSize: 24,
      dotMinSize: 8,
      dotMaxSize: 15,
      minOpacity: 0.68,
      maxOpacity: 0.96,
      minFallSec: 7.5,
      maxFallSec: 15.5,
      minSwaySec: 2.6,
      maxSwaySec: 5.2,
      minSwayPx: 8,
      maxSwayPx: 20,
      minLanePct: 4,
      maxLanePct: 90,
      colors: SIGNIN_ICE_COLORS
    },
    signinMobile: {
      perSide: 8,           // 16 bông tổng sát 2 mép trang đăng nhập trên mobile
      minSize: 9,
      maxSize: 15,
      dotMinSize: 8,
      dotMaxSize: 12,
      minOpacity: 0.42,
      maxOpacity: 0.58,
      minFallSec: 8.5,
      maxFallSec: 14.5,
      minSwaySec: 2.5,
      maxSwaySec: 4.6,
      minSwayPx: 2,
      maxSwayPx: 5,
      minLanePct: 2,
      maxLanePct: 55,
      colors: SIGNIN_ICE_COLORS
    }
  };

  function isSignInPage() {
    if (document.body && document.body.dataset && document.body.dataset.snowMode === 'signin') {
      return true;
    }
    return /(?:^|\/)signin\.html$/i.test(window.location.pathname || '');
  }

  let overlayEl = null;
  let leftLaneEl = null;
  let rightLaneEl = null;
  let currentMode = null;
  let resizeTimer = null;

  function rand(min, max) {
    return min + Math.random() * (max - min);
  }

  function pick(arr) {
    return arr[Math.floor(Math.random() * arr.length)];
  }

  function buildLaneFlakes(laneEl, cfg) {
    const frag = document.createDocumentFragment();
    const count = cfg.perSide;

    for (let i = 0; i < count; i++) {
      const glyph = pick(GLYPHS);
      const isDot = glyph === '•';
      const size = isDot
        ? rand(cfg.dotMinSize, cfg.dotMaxSize)
        : rand(cfg.minSize, cfg.maxSize);
      const opacity = rand(cfg.minOpacity, cfg.maxOpacity);
      const fallSec = rand(cfg.minFallSec, cfg.maxFallSec);
      // Delay âm để ngay khi tải trang đã có tuyết rơi rải đều từ trên xuống
      const fallDelay = -rand(0, fallSec);
      const swaySec = rand(cfg.minSwaySec, cfg.maxSwaySec);
      const swayDelay = -rand(0, swaySec);
      const swayPx = rand(cfg.minSwayPx, cfg.maxSwayPx);
      const swayRot = isDot ? 0 : Math.round(rand(-35, 35));

      // Phân bố ngang đều theo từng khoảng trong dải rìa để tránh dồn cục
      const slotSpan = (cfg.maxLanePct - cfg.minLanePct) / count;
      const laneLeftPct = cfg.minLanePct + i * slotSpan + rand(0, slotSpan * 0.85);

      const wrap = document.createElement('span');
      wrap.className = 'bds-flake-wrap';
      wrap.style.left = laneLeftPct.toFixed(1) + '%';
      wrap.style.animationDuration = fallSec.toFixed(2) + 's';
      wrap.style.animationDelay = fallDelay.toFixed(2) + 's';

      const inner = document.createElement('span');
      inner.className = 'bds-flake-glyph';
      inner.textContent = glyph;
      inner.style.setProperty('--bds-snow-size', size.toFixed(1) + 'px');
      inner.style.setProperty('--bds-snow-opacity', opacity.toFixed(2));
      inner.style.setProperty('--bds-snow-color', pick(cfg.colors || ICE_COLORS));
      inner.style.setProperty('--bds-sway-x', swayPx.toFixed(1) + 'px');
      inner.style.setProperty('--bds-sway-rot', swayRot + 'deg');
      inner.style.animationDuration = swaySec.toFixed(2) + 's';
      inner.style.animationDelay = swayDelay.toFixed(2) + 's';

      wrap.appendChild(inner);
      frag.appendChild(wrap);
    }

    laneEl.innerHTML = '';
    laneEl.appendChild(frag);
  }

  function renderSnow(force) {
    if (!overlayEl || !leftLaneEl || !rightLaneEl) return;
    const isDesktop = window.innerWidth > BREAKPOINT_PX;
    const isSignin = isSignInPage();
    const mode = isSignin
      ? (isDesktop ? 'signinDesktop' : 'signinMobile')
      : (isDesktop ? 'desktop' : 'mobile');
    if (!force && mode === currentMode) return;
    currentMode = mode;

    overlayEl.classList.toggle('bds-snow--signin', isSignin);
    const cfg = CONFIG[mode];
    buildLaneFlakes(leftLaneEl, cfg);
    buildLaneFlakes(rightLaneEl, cfg);
  }

  function mountSnowOverlay() {
    if (!document.body || document.getElementById('bds-snow-overlay')) return;

    overlayEl = document.createElement('div');
    overlayEl.id = 'bds-snow-overlay';
    overlayEl.setAttribute('aria-hidden', 'true');

    leftLaneEl = document.createElement('div');
    leftLaneEl.className = 'bds-snow-lane bds-snow-lane--left';

    rightLaneEl = document.createElement('div');
    rightLaneEl.className = 'bds-snow-lane bds-snow-lane--right';

    overlayEl.appendChild(leftLaneEl);
    overlayEl.appendChild(rightLaneEl);
    document.body.appendChild(overlayEl);

    renderSnow(true);

    window.addEventListener('resize', function () {
      clearTimeout(resizeTimer);
      resizeTimer = setTimeout(function () {
        renderSnow(false);
      }, 180);
    }, { passive: true });

    document.addEventListener('visibilitychange', function () {
      if (!overlayEl) return;
      overlayEl.classList.toggle('is-paused', document.hidden);
    });
  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', mountSnowOverlay, { once: true });
  } else {
    mountSnowOverlay();
  }
})();
