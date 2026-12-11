// ============================================================================
// UI HELPERS: iPhone Call Action Sheet & In-Call Screen + Custom Modals
// Dùng chung cho user_profile.html, property_detail.html, home_property_search.html, admin.html
// ============================================================================
(function () {
  if (window.__bdsUiHelpersLoaded) return;
  window.__bdsUiHelpersLoaded = true;

  function esc(str) {
    return String(str ?? '')
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;')
      .replace(/'/g, '&#39;');
  }

  function formatPhoneDisplay(raw) {
    const clean = String(raw || '').replace(/[^\d+]/g, '');
    if (/^0\d{9}$/.test(clean)) {
      return clean.slice(0, 4) + ' ' + clean.slice(4, 7) + ' ' + clean.slice(7);
    }
    if (/^\+84\d{9}$/.test(clean)) {
      return '+84 ' + clean.slice(3, 6) + ' ' + clean.slice(6, 9) + ' ' + clean.slice(9);
    }
    return raw || '';
  }

  // Inject minimal CSS keyframes once
  function ensureHelperStyles() {
    if (document.getElementById('bds-ui-helper-styles')) return;
    const style = document.createElement('style');
    style.id = 'bds-ui-helper-styles';
    style.textContent = `
      @keyframes bdsSlideUpSheet {
        from { transform: translateY(100%); opacity: 0.4; }
        to { transform: translateY(0); opacity: 1; }
      }
      @keyframes bdsFadeIn {
        from { opacity: 0; }
        to { opacity: 1; }
      }
      @keyframes bdsCallRipple {
        0% { transform: scale(1); opacity: 0.55; }
        100% { transform: scale(1.65); opacity: 0; }
      }
      @keyframes bdsGlossSweep {
        0%, 58% { left: -125%; }
        100% { left: 165%; }
      }
      @keyframes bdsHeartPop {
        0% { transform: scale(1); }
        35% { transform: scale(1.45); }
        65% { transform: scale(0.88); }
        100% { transform: scale(1); }
      }
      @keyframes bdsNavHeartbeat {
        0% { transform: scale(1); }
        22% { transform: scale(1.26) translateY(-3px); }
        42% { transform: scale(0.94) translateY(0); }
        68% { transform: scale(1.16) translateY(-2px); }
        100% { transform: scale(1) translateY(0); }
      }
      @keyframes bdsNavIconBounce {
        0% { transform: translateY(0) scale(1); }
        40% { transform: translateY(-5px) scale(1.12); }
        72% { transform: translateY(1px) scale(0.97); }
        100% { transform: translateY(-1px) scale(1); }
      }
      @keyframes bdsBadgePop {
        0% { transform: scale(0.6); }
        55% { transform: scale(1.32); }
        100% { transform: scale(1); }
      }
      @keyframes bdsSkelWave {
        0% { background-position: -200% 0; }
        100% { background-position: 200% 0; }
      }
      .bds-ios-sheet-anim { animation: bdsSlideUpSheet 0.24s cubic-bezier(0.22, 1, 0.36, 1) forwards; }
      .bds-fade-in { animation: bdsFadeIn 0.2s ease-out forwards; }
      .bds-call-ripple { animation: bdsCallRipple 1.8s cubic-bezier(0.2, 0.6, 0.4, 1) infinite; }
      .bds-ios-btn-active { background: #ffffff !important; color: #111827 !important; }
      .bds-gloss-sweep { position: relative; overflow: hidden; }
      .bds-gloss-sweep::after {
        content: "";
        position: absolute;
        top: 0; left: -125%;
        width: 52%; height: 100%;
        background: linear-gradient(120deg, rgba(255,255,255,0) 0%, rgba(255,255,255,0.28) 50%, rgba(255,255,255,0) 100%);
        transform: skewX(-24deg);
        animation: bdsGlossSweep 4.6s ease-in-out infinite;
        pointer-events: none;
      }
      @keyframes bdsSoftMetallicSweep {
        0%, 40% { transform: translateX(-150%) skewX(-22deg); opacity: 0; }
        50% { opacity: 1; }
        88% { opacity: 1; }
        100% { transform: translateX(260%) skewX(-22deg); opacity: 0; }
      }
      .bds-vip-card-shine { position: relative; overflow: hidden; }
      .bds-vip-card-shine::before {
        content: "";
        position: absolute;
        top: 0; left: 0;
        width: 42%; height: 100%;
        background: linear-gradient(
          90deg,
          rgba(255, 255, 255, 0) 0%,
          rgba(254, 243, 199, 0.24) 36%,
          rgba(255, 255, 255, 0.36) 50%,
          rgba(251, 191, 36, 0.13) 64%,
          rgba(255, 255, 255, 0) 100%
        );
        animation: bdsSoftMetallicSweep 4.8s cubic-bezier(0.4, 0, 0.2, 1) infinite;
        pointer-events: none;
        z-index: 2;
      }
      .bds-vip-sheen-soft { position: relative; overflow: hidden; }
      .bds-vip-sheen-soft::after {
        content: "";
        position: absolute;
        top: 0; left: 0;
        width: 46%; height: 100%;
        background: linear-gradient(
          90deg,
          rgba(255, 255, 255, 0) 0%,
          rgba(255, 255, 255, 0.30) 48%,
          rgba(254, 243, 199, 0.22) 56%,
          rgba(255, 255, 255, 0) 100%
        );
        animation: bdsSoftMetallicSweep 4.4s cubic-bezier(0.4, 0, 0.2, 1) infinite;
        pointer-events: none;
      }
      .bds-listing-card {
        transition: transform 0.28s cubic-bezier(0.22, 1, 0.36, 1), box-shadow 0.28s ease, border-color 0.25s ease !important;
        will-change: transform;
      }
      .bds-listing-card:hover {
        transform: translate3d(0, -4px, 0) !important;
        box-shadow: 0 22px 40px -14px rgba(15, 23, 42, 0.16), 0 10px 20px -8px rgba(79, 70, 229, 0.12), 0 0 0 1px rgba(99, 102, 241, 0.16) !important;
      }
      .bds-listing-card .bds-card-img {
        transition: transform 0.42s cubic-bezier(0.22, 1, 0.36, 1);
      }
      .bds-listing-card:hover .bds-card-img {
        transform: scale(1.05);
      }
      .bds-heart-pop { animation: bdsHeartPop 0.44s cubic-bezier(0.22, 1, 0.36, 1); }
      .bds-nav-heartbeat { animation: bdsNavHeartbeat 0.56s cubic-bezier(0.22, 1, 0.36, 1); }
      .bds-nav-icon-bounce { animation: bdsNavIconBounce 0.42s cubic-bezier(0.34, 1.56, 0.64, 1) forwards; }
      .bds-badge-pop { animation: bdsBadgePop 0.36s cubic-bezier(0.34, 1.56, 0.64, 1); }
      .bds-saved-nav-circle {
        transition: transform 0.24s cubic-bezier(0.34, 1.56, 0.64, 1), box-shadow 0.25s ease, background-color 0.2s ease, border-color 0.2s ease;
      }
      .bds-saved-nav-circle:hover {
        transform: scale(1.07) translateY(-1px);
        box-shadow: 0 0 22px rgba(239, 68, 68, 0.42), 0 8px 18px -6px rgba(239, 68, 68, 0.32);
      }
      .bds-saved-nav-circle:active {
        transform: scale(0.94);
      }
      .bds-nav-active-dot {
        position: absolute;
        bottom: 4px;
        left: 0;
        width: 5px;
        height: 5px;
        border-radius: 999px;
        background: #4f46e5;
        box-shadow: 0 0 8px rgba(79, 70, 229, 0.5);
        transition: transform 0.36s cubic-bezier(0.34, 1.56, 0.64, 1), background-color 0.25s ease, opacity 0.2s ease;
        pointer-events: none;
      }
      .bds-pag-pill {
        background: linear-gradient(135deg, #4f46e5 0%, #7c3aed 100%);
        box-shadow: 0 5px 15px -3px rgba(79, 70, 229, 0.42);
        transition: transform 0.34s cubic-bezier(0.34, 1.45, 0.64, 1), width 0.3s cubic-bezier(0.34, 1.45, 0.64, 1);
      }
      .bds-skel-shimmer {
        background: linear-gradient(90deg, #e5e7eb 25%, #f3f4f6 50%, #e5e7eb 75%);
        background-size: 200% 100%;
        animation: bdsSkelWave 1.35s ease-in-out infinite;
      }
      .bds-scroll-reveal {
        opacity: 0;
        transform: translateY(26px);
        transition: opacity 0.52s cubic-bezier(0.22, 1, 0.36, 1), transform 0.52s cubic-bezier(0.22, 1, 0.36, 1) !important;
      }
      .bds-scroll-reveal.bds-revealed {
        opacity: 1;
        transform: translateY(0);
      }
      .no-scrollbar {
        -ms-overflow-style: none;
        scrollbar-width: none;
      }
      .no-scrollbar::-webkit-scrollbar {
        display: none;
      }
    `;
    document.head.appendChild(style);
  }
  ensureHelperStyles();

  // Toast notification gọn nhẹ
  window.showUiToast = function (message, tone = 'info') {
    ensureHelperStyles();
    let wrap = document.getElementById('bds-toast-wrap');
    if (!wrap) {
      wrap = document.createElement('div');
      wrap.id = 'bds-toast-wrap';
      wrap.style.cssText = 'position:fixed;top:18px;right:18px;z-index:10050;display:flex;flex-direction:column;gap:8px;max-width:340px;pointer-events:none;';
      document.body.appendChild(wrap);
    }
    const bgMap = {
      success: 'background:#065f46;color:#fff;border:1px solid #10b981;',
      error: 'background:#991b1b;color:#fff;border:1px solid #f87171;',
      warning: 'background:#92400e;color:#fff;border:1px solid #fbbf24;',
      info: 'background:#1e293b;color:#fff;border:1px solid #475569;'
    };
    const toast = document.createElement('div');
    toast.className = 'bds-fade-in';
    toast.style.cssText = `${bgMap[tone] || bgMap.info}padding:10px 14px;border-radius:14px;font-size:12px;font-weight:700;box-shadow:0 12px 30px rgba(0,0,0,0.22);pointer-events:auto;line-height:1.4;`;
    toast.textContent = message;
    wrap.appendChild(toast);
    setTimeout(() => {
      toast.style.opacity = '0';
      toast.style.transition = 'opacity 0.25s ease';
      setTimeout(() => toast.remove(), 260);
    }, 2800);
  };

  // ==========================================================================
  // 1. GIAO DIỆN GỌI ĐIỆN GIỐNG IPHONE (Action Sheet -> Màn hình Đang gọi...)
  // ==========================================================================
  let activeRingTimer = null;
  let activeCallSecTimer = null;
  let activeAudioCtx = null;

  function stopRingTone() {
    if (activeRingTimer) {
      clearInterval(activeRingTimer);
      activeRingTimer = null;
    }
    if (activeCallSecTimer) {
      clearInterval(activeCallSecTimer);
      activeCallSecTimer = null;
    }
    if (activeAudioCtx) {
      try { activeAudioCtx.close(); } catch { }
      activeAudioCtx = null;
    }
  }

  function playSubtleRingBeep(loud) {
    try {
      const AudioCtx = window.AudioContext || window.webkitAudioContext;
      if (!AudioCtx) return;
      if (!activeAudioCtx || activeAudioCtx.state === 'closed') {
        activeAudioCtx = new AudioCtx();
      }
      const ctx = activeAudioCtx;
      if (ctx.state === 'suspended') ctx.resume();
      const osc = ctx.createOscillator();
      const gain = ctx.createGain();
      osc.type = 'sine';
      osc.frequency.setValueAtTime(425, ctx.currentTime);
      gain.gain.setValueAtTime(loud ? 0.045 : 0.018, ctx.currentTime);
      gain.gain.exponentialRampToValueAtTime(0.0001, ctx.currentTime + 0.85);
      osc.connect(gain);
      gain.connect(ctx.destination);
      osc.start();
      osc.stop(ctx.currentTime + 0.88);
    } catch { }
  }

  function closeIphoneCallUi() {
    stopRingTone();
    document.getElementById('bds-ios-action-sheet')?.remove();
    document.getElementById('bds-ios-calling-screen')?.remove();
  }

  window.openIphoneCallSheet = function (phoneRaw, contactName) {
    ensureHelperStyles();
    closeIphoneCallUi();

    const phone = String(phoneRaw || '').replace(/^tel:/i, '').trim();
    if (!phone) return;
    const formatted = formatPhoneDisplay(phone);
    const labelName = (contactName || '').trim();

    const backdrop = document.createElement('div');
    backdrop.id = 'bds-ios-action-sheet';
    backdrop.className = 'bds-fade-in';
    backdrop.style.cssText = 'position:fixed;inset:0;z-index:10020;background:rgba(15,23,42,0.48);backdrop-filter:blur(4px);display:flex;align-items:flex-end;justify-content:center;padding:12px 12px 18px;';

    backdrop.innerHTML = `
      <div class="bds-ios-sheet-anim" style="width:100%;max-width:410px;font-family:-apple-system,BlinkMacSystemFont,'SF Pro Text','Inter',sans-serif;">
        <div style="background:rgba(249,250,251,0.95);backdrop-filter:blur(22px);border-radius:16px;overflow:hidden;box-shadow:0 16px 40px rgba(0,0,0,0.25);">
          <div style="padding:13px 16px;text-align:center;border-bottom:1px solid rgba(15,23,42,0.08);">
            <div style="font-size:12px;font-weight:700;color:#64748b;">${labelName ? esc(labelName) : 'Liên hệ qua điện thoại'}</div>
            <div style="font-size:11px;color:#94a3b8;margin-top:2px;">Chọn thao tác gọi điện</div>
          </div>
          <button type="button" id="bdsIosBtnCallNow" style="width:100%;padding:15px 16px;background:transparent;border:none;border-bottom:1px solid rgba(15,23,42,0.08);cursor:pointer;display:flex;align-items:center;justify-content:center;gap:8px;font-size:17px;font-weight:600;color:#007AFF;transition:background 0.15s;">
            <span class="material-symbols-outlined" style="font-size:21px;color:#007AFF;">call</span>
            <span>Gọi ${esc(formatted)}</span>
          </button>
          <button type="button" id="bdsIosBtnCopyPhone" style="width:100%;padding:14px 16px;background:transparent;border:none;cursor:pointer;display:flex;align-items:center;justify-content:center;gap:7px;font-size:15px;font-weight:500;color:#007AFF;transition:background 0.15s;">
            <span class="material-symbols-outlined" style="font-size:18px;color:#007AFF;">content_copy</span>
            <span>Sao chép số điện thoại</span>
          </button>
        </div>
        <button type="button" id="bdsIosBtnCancelSheet" style="margin-top:8px;width:100%;padding:14px 16px;background:rgba(255,255,255,0.97);border:none;border-radius:16px;cursor:pointer;font-size:17px;font-weight:700;color:#007AFF;box-shadow:0 10px 28px rgba(0,0,0,0.18);">
          Hủy
        </button>
      </div>
    `;

    backdrop.addEventListener('click', (e) => {
      if (e.target === backdrop) closeIphoneCallUi();
    });
    document.body.appendChild(backdrop);

    document.getElementById('bdsIosBtnCancelSheet').onclick = closeIphoneCallUi;
    document.getElementById('bdsIosBtnCopyPhone').onclick = () => {
      try {
        navigator.clipboard.writeText(phone);
      } catch { }
      closeIphoneCallUi();
      window.showUiToast('Đã sao chép số ' + formatted, 'success');
    };
    document.getElementById('bdsIosBtnCallNow').onclick = () => {
      backdrop.remove();
      openIphoneCallingScreen(phone, labelName);
    };
  };

  function openIphoneCallingScreen(phone, contactName) {
    ensureHelperStyles();
    stopRingTone();

    const formatted = formatPhoneDisplay(phone);
    const displayName = contactName || formatted;
    const initial = (contactName ? contactName.trim().charAt(0) : '📞').toUpperCase();
    let isSpeakerOn = false;
    let isMuted = false;
    let keypadOpen = false;
    let seconds = 0;

    const screen = document.createElement('div');
    screen.id = 'bds-ios-calling-screen';
    screen.className = 'bds-fade-in';
    screen.style.cssText = 'position:fixed;inset:0;z-index:10030;background:rgba(2,6,23,0.72);backdrop-filter:blur(10px);display:flex;align-items:center;justify-content:center;padding:16px;font-family:-apple-system,BlinkMacSystemFont,"SF Pro Display","Inter",sans-serif;';

    screen.innerHTML = `
      <div style="width:100%;max-width:360px;min-height:600px;background:linear-gradient(165deg,#25324b 0%,#121a2b 52%,#090e1a 100%);border-radius:42px;border:1px solid rgba(255,255,255,0.16);box-shadow:0 28px 70px rgba(0,0,0,0.55);color:#fff;padding:28px 26px 30px;display:flex;flex-direction:column;justify-content:space-between;position:relative;overflow:hidden;">
        <!-- Dynamic Island giả lập iPhone -->
        <div style="width:106px;height:26px;background:#000;border-radius:20px;margin:0 auto 14px;display:flex;align-items:center;justify-content:space-between;padding:0 10px;">
          <span style="width:8px;height:8px;border-radius:999px;background:#22c55e;box-shadow:0 0 8px #22c55e;"></span>
          <span style="font-size:10px;font-weight:700;color:#4ade80;letter-spacing:0.4px;" id="bdsIosIslandTime">Đang gọi</span>
        </div>

        <!-- Thông tin người đang gọi -->
        <div style="text-align:center;margin-top:4px;">
          <div style="position:relative;width:88px;height:88px;margin:0 auto 16px;">
            <span id="bdsIosCallRipple" class="bds-call-ripple" style="position:absolute;inset:0;border-radius:999px;border:2px solid rgba(74,222,128,0.65);"></span>
            <div style="position:relative;width:88px;height:88px;border-radius:999px;background:linear-gradient(135deg,#6366f1,#3b82f6);display:flex;align-items:center;justify-content:center;font-size:32px;font-weight:800;box-shadow:0 10px 26px rgba(59,130,246,0.35);">
              ${esc(initial)}
            </div>
          </div>
          <div style="font-size:24px;font-weight:700;letter-spacing:-0.3px;line-height:1.25;word-break:break-word;">${esc(displayName)}</div>
          ${contactName ? `<div style="font-size:14px;color:rgba(226,232,240,0.75);margin-top:4px;font-weight:500;">${esc(formatted)}</div>` : ''}
          <div id="bdsIosCallStatusText" style="font-size:15px;color:#86efac;font-weight:600;margin-top:8px;">đang gọi...</div>
        </div>

        <!-- Lưới 6 nút điều khiển chuẩn iPhone -->
        <div id="bdsIosControlsGrid" style="display:grid;grid-template-columns:repeat(3,1fr);gap:18px 14px;margin:24px 4px 20px;">
          <button type="button" data-ios-ctrl="mute" style="background:none;border:none;color:#fff;cursor:pointer;display:flex;flex-direction:column;align-items:center;gap:6px;">
            <span class="ios-circle" style="width:62px;height:62px;border-radius:999px;background:rgba(255,255,255,0.14);backdrop-filter:blur(10px);display:flex;align-items:center;justify-content:center;transition:all 0.15s;">
              <span class="material-symbols-outlined" style="font-size:26px;">mic_off</span>
            </span>
            <span style="font-size:11px;color:rgba(255,255,255,0.85);">Tắt tiếng</span>
          </button>
          <button type="button" data-ios-ctrl="keypad" style="background:none;border:none;color:#fff;cursor:pointer;display:flex;flex-direction:column;align-items:center;gap:6px;">
            <span class="ios-circle" style="width:62px;height:62px;border-radius:999px;background:rgba(255,255,255,0.14);backdrop-filter:blur(10px);display:flex;align-items:center;justify-content:center;transition:all 0.15s;">
              <span class="material-symbols-outlined" style="font-size:26px;">dialpad</span>
            </span>
            <span style="font-size:11px;color:rgba(255,255,255,0.85);">Bàn phím</span>
          </button>
          <button type="button" data-ios-ctrl="speaker" style="background:none;border:none;color:#fff;cursor:pointer;display:flex;flex-direction:column;align-items:center;gap:6px;">
            <span class="ios-circle" style="width:62px;height:62px;border-radius:999px;background:rgba(255,255,255,0.14);backdrop-filter:blur(10px);display:flex;align-items:center;justify-content:center;transition:all 0.15s;">
              <span class="material-symbols-outlined" style="font-size:26px;">volume_up</span>
            </span>
            <span style="font-size:11px;color:rgba(255,255,255,0.85);">Âm thanh</span>
          </button>
          <button type="button" data-ios-ctrl="copy" style="background:none;border:none;color:#fff;cursor:pointer;display:flex;flex-direction:column;align-items:center;gap:6px;">
            <span class="ios-circle" style="width:62px;height:62px;border-radius:999px;background:rgba(255,255,255,0.14);backdrop-filter:blur(10px);display:flex;align-items:center;justify-content:center;transition:all 0.15s;">
              <span class="material-symbols-outlined" style="font-size:24px;">content_copy</span>
            </span>
            <span style="font-size:11px;color:rgba(255,255,255,0.85);">Sao chép</span>
          </button>
          <button type="button" data-ios-ctrl="facetime" style="background:none;border:none;color:#fff;cursor:pointer;display:flex;flex-direction:column;align-items:center;gap:6px;opacity:0.55;">
            <span class="ios-circle" style="width:62px;height:62px;border-radius:999px;background:rgba(255,255,255,0.12);display:flex;align-items:center;justify-content:center;">
              <span class="material-symbols-outlined" style="font-size:26px;">videocam</span>
            </span>
            <span style="font-size:11px;color:rgba(255,255,255,0.85);">FaceTime</span>
          </button>
          <button type="button" data-ios-ctrl="contacts" style="background:none;border:none;color:#fff;cursor:pointer;display:flex;flex-direction:column;align-items:center;gap:6px;opacity:0.75;">
            <span class="ios-circle" style="width:62px;height:62px;border-radius:999px;background:rgba(255,255,255,0.14);display:flex;align-items:center;justify-content:center;">
              <span class="material-symbols-outlined" style="font-size:26px;">person</span>
            </span>
            <span style="font-size:11px;color:rgba(255,255,255,0.85);">Danh bạ</span>
          </button>
        </div>

        <!-- Bàn phím số ẩn (hiện khi bấm Bàn phím) -->
        <div id="bdsIosMiniKeypad" style="display:none;margin:10px 4px 16px;">
          <div id="bdsIosDialedText" style="text-align:center;font-size:20px;font-weight:700;letter-spacing:2px;min-height:28px;margin-bottom:10px;color:#e2e8f0;"></div>
          <div style="display:grid;grid-template-columns:repeat(3,1fr);gap:10px;justify-items:center;">
            ${['1', '2', '3', '4', '5', '6', '7', '8', '9', '*', '0', '#'].map(k => `
              <button type="button" data-ios-key="${k}" style="width:54px;height:54px;border-radius:999px;background:rgba(255,255,255,0.16);border:none;color:#fff;font-size:21px;font-weight:600;cursor:pointer;">${k}</button>
            `).join('')}
          </div>
          <button type="button" id="bdsIosHideKeypad" style="display:block;margin:10px auto 0;background:none;border:none;color:#93c5fd;font-size:12px;font-weight:700;cursor:pointer;">Ẩn bàn phím</button>
        </div>

        <!-- Nút Kết thúc cuộc gọi (Đỏ iPhone) -->
        <div style="text-align:center;">
          <button type="button" id="bdsIosEndCallBtn" style="width:68px;height:68px;border-radius:999px;background:#FF3B30;border:none;color:#fff;cursor:pointer;display:inline-flex;align-items:center;justify-content:center;box-shadow:0 10px 26px rgba(255,59,48,0.48);transition:transform 0.15s;">
            <span class="material-symbols-outlined" style="font-size:32px;">call_end</span>
          </button>
          <div style="font-size:11px;color:rgba(255,255,255,0.65);margin-top:8px;">Bấm để kết thúc cuộc gọi</div>
        </div>
      </div>
    `;

    document.body.appendChild(screen);

    const statusEl = document.getElementById('bdsIosCallStatusText');
    const islandEl = document.getElementById('bdsIosIslandTime');
    const rippleEl = document.getElementById('bdsIosCallRipple');
    const gridEl = document.getElementById('bdsIosControlsGrid');
    const padEl = document.getElementById('bdsIosMiniKeypad');

    // Nhịp đổ chuông nhẹ + đếm giây
    playSubtleRingBeep(false);
    activeRingTimer = setInterval(() => {
      if (!isMuted) playSubtleRingBeep(isSpeakerOn);
    }, 2600);

    activeCallSecTimer = setInterval(() => {
      seconds += 1;
      const mm = String(Math.floor(seconds / 60)).padStart(2, '0');
      const ss = String(seconds % 60).padStart(2, '0');
      if (seconds < 3) {
        if (statusEl) statusEl.textContent = 'đang gọi...';
      } else {
        if (statusEl) statusEl.textContent = `đang đổ chuông... • ${mm}:${ss}`;
        if (islandEl) islandEl.textContent = `${mm}:${ss}`;
      }
    }, 1000);

    screen.querySelectorAll('[data-ios-ctrl]').forEach(btn => {
      btn.addEventListener('click', () => {
        const action = btn.getAttribute('data-ios-ctrl');
        const circle = btn.querySelector('.ios-circle');
        if (action === 'mute') {
          isMuted = !isMuted;
          circle?.classList.toggle('bds-ios-btn-active', isMuted);
        } else if (action === 'speaker') {
          isSpeakerOn = !isSpeakerOn;
          circle?.classList.toggle('bds-ios-btn-active', isSpeakerOn);
        } else if (action === 'keypad') {
          keypadOpen = !keypadOpen;
          if (gridEl) gridEl.style.display = keypadOpen ? 'none' : 'grid';
          if (padEl) padEl.style.display = keypadOpen ? 'block' : 'none';
        } else if (action === 'copy') {
          try { navigator.clipboard.writeText(phone); } catch { }
          window.showUiToast('Đã sao chép số ' + formatted, 'success');
        }
      });
    });

    screen.querySelectorAll('[data-ios-key]').forEach(kBtn => {
      kBtn.addEventListener('click', () => {
        const dEl = document.getElementById('bdsIosDialedText');
        if (dEl) dEl.textContent = (dEl.textContent + kBtn.getAttribute('data-ios-key')).slice(-14);
      });
    });
    document.getElementById('bdsIosHideKeypad')?.addEventListener('click', () => {
      keypadOpen = false;
      if (gridEl) gridEl.style.display = 'grid';
      if (padEl) padEl.style.display = 'none';
    });

    document.getElementById('bdsIosEndCallBtn').onclick = () => {
      stopRingTone();
      if (rippleEl) rippleEl.style.display = 'none';
      if (statusEl) {
        statusEl.textContent = 'Đã kết thúc cuộc gọi';
        statusEl.style.color = '#fca5a5';
      }
      if (islandEl) {
        islandEl.textContent = 'Kết thúc';
        islandEl.style.color = '#fca5a5';
      }
      setTimeout(closeIphoneCallUi, 650);
    };
  }

  // ==========================================================================
  // 4B. POPUP GỌI ĐIỆN TƯ VẤN PHONG CÁCH ZALO / MESSENGER + YÊU CẦU GỌI LẠI
  // ==========================================================================
  window.openConsultCallModal = function (opts = {}) {
    ensureHelperStyles();
    closeIphoneCallUi();
    document.getElementById('bds-consult-call-modal')?.remove();

    const phoneRaw = String(opts.phone || '').replace(/^tel:/i, '').trim();
    const formattedPhone = phoneRaw ? formatPhoneDisplay(phoneRaw) : 'Đang cập nhật SĐT';
    const name = (opts.name || 'Chuyên viên tư vấn BĐS').trim();
    const roleLabel = (opts.roleLabel || 'Môi giới BĐS').trim();
    const avatarUrl = (opts.avatarUrl || '').trim();
    const listingId = Number(opts.listingId || 0);
    const listingTitle = (opts.listingTitle || '').trim();
    const initial = name.charAt(0).toUpperCase() || 'M';

    let isMuted = false;
    let isSpeaker = false;
    let isEnded = false;
    let isConnected = false;
    let callSec = 0;
    let connectTimeout = null;
    let timerInterval = null;
    let ringInterval = null;

    // Bổ sung keyframes sóng âm nhiều vòng nếu chưa có
    if (!document.getElementById('bds-consult-call-styles')) {
      const st = document.createElement('style');
      st.id = 'bds-consult-call-styles';
      st.textContent = `
        @keyframes bdsSoundWave {
          0% { transform: scale(0.95); opacity: 0.78; }
          100% { transform: scale(1.62); opacity: 0; }
        }
        .bds-sound-wave-1 { animation: bdsSoundWave 1.8s cubic-bezier(0.22,1,0.36,1) infinite; }
        .bds-sound-wave-2 { animation: bdsSoundWave 1.8s cubic-bezier(0.22,1,0.36,1) 0.6s infinite; }
        .bds-sound-wave-3 { animation: bdsSoundWave 1.8s cubic-bezier(0.22,1,0.36,1) 1.2s infinite; }
        .bds-consult-btn-on { background: #ffffff !important; color: #0f172a !important; box-shadow: 0 0 0 3px rgba(255,255,255,0.22); }
      `;
      document.head.appendChild(st);
    }

    const backdrop = document.createElement('div');
    backdrop.id = 'bds-consult-call-modal';
    backdrop.className = 'bds-fade-in';
    backdrop.style.cssText = 'position:fixed;inset:0;z-index:10040;background:rgba(2,6,23,0.72);backdrop-filter:blur(10px);display:flex;align-items:center;justify-content:center;padding:16px;';

    const avatarInnerHtml = avatarUrl
      ? `<img src="${esc(avatarUrl)}" alt="${esc(name)}" style="width:100%;height:100%;object-fit:cover;" onerror="this.remove();"/>`
      : `<span>${esc(initial)}</span>`;

    backdrop.innerHTML = `
      <div class="bds-pop-in" style="width:100%;max-width:380px;border-radius:30px;overflow:hidden;box-shadow:0 28px 75px rgba(0,0,0,0.52);border:1px solid rgba(255,255,255,0.16);background:linear-gradient(160deg,#0f172a 0%,#1e1b4b 48%,#0f172a 100%);color:#fff;position:relative;">
        <!-- Nút đóng góc trên -->
        <button type="button" id="bdsConsultCloseX" title="Đóng" style="position:absolute;top:14px;right:14px;width:32px;height:32px;border-radius:999px;background:rgba(255,255,255,0.12);border:none;color:#cbd5e1;cursor:pointer;display:flex;align-items:center;justify-content:center;z-index:5;">
          <span class="material-symbols-outlined" style="font-size:18px;">close</span>
        </button>

        <!-- MÀN HÌNH 1: GIAO DIỆN CUỘC GỌI HIỆN ĐẠI ZALO / MESSENGER -->
        <div id="bdsConsultCallView" style="padding:30px 24px 24px;text-align:center;">
          <div style="display:inline-flex;align-items:center;gap:6px;padding:4px 12px;border-radius:999px;background:rgba(255,255,255,0.1);border:1px solid rgba(255,255,255,0.14);font-size:11px;font-weight:700;color:#bae6fd;margin-bottom:22px;">
            <span id="bdsConsultTopDot" style="width:8px;height:8px;border-radius:999px;background:#38bdf8;box-shadow:0 0 8px #38bdf8;"></span>
            <span id="bdsConsultTopLabel">Cuộc gọi tư vấn trực tuyến</span>
          </div>

          <!-- Avatar + 3 vòng sóng âm lan tỏa khi đổ chuông -->
          <div style="position:relative;width:104px;height:104px;margin:0 auto 18px;">
            <span id="bdsWave1" class="bds-sound-wave-1" style="position:absolute;inset:0;border-radius:999px;border:2px solid rgba(56,189,248,0.68);"></span>
            <span id="bdsWave2" class="bds-sound-wave-2" style="position:absolute;inset:0;border-radius:999px;border:2px solid rgba(99,102,241,0.55);"></span>
            <span id="bdsWave3" class="bds-sound-wave-3" style="position:absolute;inset:0;border-radius:999px;border:2px solid rgba(56,189,248,0.4);"></span>
            <div style="position:relative;width:104px;height:104px;border-radius:999px;overflow:hidden;background:linear-gradient(135deg,#0284c7,#4f46e5);border:3px solid rgba(255,255,255,0.3);display:flex;align-items:center;justify-content:center;font-size:38px;font-weight:900;box-shadow:0 14px 32px rgba(59,130,246,0.38);">
              ${avatarInnerHtml}
            </div>
          </div>

          <div style="font-size:21px;font-weight:800;line-height:1.25;word-break:break-word;">${esc(name)}</div>
          <div style="font-size:12px;color:#cbd5e1;margin-top:4px;font-weight:600;">${esc(roleLabel)} • ${esc(formattedPhone)}</div>

          <!-- Trạng thái & Bộ đếm thời gian -->
          <div style="margin-top:14px;min-height:46px;">
            <div id="bdsConsultStatus" style="font-size:14px;font-weight:700;color:#7dd3fc;">Đang đổ chuông...</div>
            <div id="bdsConsultTimer" style="font-family:ui-monospace,SFMono-Regular,Menlo,monospace;font-size:18px;font-weight:800;color:#4ade80;letter-spacing:1.2px;margin-top:3px;display:none;">00:00</div>
          </div>

          <!-- 3 nút điều khiển: Micro, Kết thúc (Đỏ), Loa ngoài -->
          <div style="display:flex;align-items:flex-start;justify-content:center;gap:22px;margin-top:22px;">
            <button type="button" id="bdsConsultMuteBtn" style="background:none;border:none;color:#fff;cursor:pointer;display:flex;flex-direction:column;align-items:center;gap:6px;width:74px;">
              <span class="bds-ctrl-circle" style="width:54px;height:54px;border-radius:999px;background:rgba(255,255,255,0.14);backdrop-filter:blur(8px);display:flex;align-items:center;justify-content:center;transition:all 0.2s;">
                <span class="material-symbols-outlined" id="bdsConsultMuteIcon" style="font-size:24px;">mic</span>
              </span>
              <span id="bdsConsultMuteLabel" style="font-size:11px;color:#cbd5e1;font-weight:600;">Micro: Bật</span>
            </button>

            <button type="button" id="bdsConsultEndBtn" style="background:none;border:none;color:#fff;cursor:pointer;display:flex;flex-direction:column;align-items:center;gap:6px;width:78px;">
              <span style="width:62px;height:62px;border-radius:999px;background:#ef4444;display:flex;align-items:center;justify-content:center;box-shadow:0 10px 26px rgba(239,68,68,0.52);transition:transform 0.15s;">
                <span class="material-symbols-outlined" style="font-size:29px;">call_end</span>
              </span>
              <span style="font-size:11px;color:#fecaca;font-weight:700;">Kết thúc</span>
            </button>

            <button type="button" id="bdsConsultSpeakerBtn" style="background:none;border:none;color:#fff;cursor:pointer;display:flex;flex-direction:column;align-items:center;gap:6px;width:74px;">
              <span class="bds-ctrl-circle" style="width:54px;height:54px;border-radius:999px;background:rgba(255,255,255,0.14);backdrop-filter:blur(8px);display:flex;align-items:center;justify-content:center;transition:all 0.2s;">
                <span class="material-symbols-outlined" id="bdsConsultSpeakerIcon" style="font-size:24px;">volume_down</span>
              </span>
              <span id="bdsConsultSpeakerLabel" style="font-size:11px;color:#cbd5e1;font-weight:600;">Loa ngoài</span>
            </button>
          </div>

          <!-- Nút phụ: Yêu cầu gọi lại -->
          <div style="margin-top:22px;padding-top:16px;border-top:1px solid rgba(255,255,255,0.12);">
            <button type="button" id="bdsConsultCallbackSwitchBtn" style="width:100%;padding:11px 14px;border-radius:14px;background:rgba(255,255,255,0.1);border:1px solid rgba(255,255,255,0.18);color:#e0f2fe;font-size:12px;font-weight:700;cursor:pointer;display:flex;align-items:center;justify-content:center;gap:6px;transition:background 0.2s;">
              <span class="material-symbols-outlined" style="font-size:17px;">phone_callback</span>
              <span>Yêu cầu gọi lại</span>
            </button>
          </div>
        </div>

        <!-- MÀN HÌNH 2: FORM YÊU CẦU GỌI LẠI (LƯU VÀO DANH SÁCH KHÁCH HÀNG QUAN TÂM CỦA MÔI GIỚI) -->
        <div id="bdsConsultCallbackView" style="display:none;background:#ffffff;color:#0f172a;padding:24px;">
          <div style="display:flex;align-items:center;gap:10px;padding-bottom:12px;border-bottom:1px solid #f1f5f9;">
            <div style="width:40px;height:40px;border-radius:12px;background:#eef2ff;color:#4f46e5;display:flex;align-items:center;justify-content:center;flex-shrink:0;">
              <span class="material-symbols-outlined" style="font-size:22px;">phone_callback</span>
            </div>
            <div style="padding-right:24px;">
              <div style="font-size:15px;font-weight:800;color:#0f172a;">Yêu cầu gọi lại tư vấn</div>
              <div style="font-size:11px;color:#64748b;">Gửi tới <strong>${esc(name)}</strong> • Lưu trực tiếp vào CRM</div>
            </div>
          </div>

          <form id="bdsConsultCallbackForm" style="margin-top:14px;display:flex;flex-direction:column;gap:11px;font-size:12px;">
            <div>
              <label style="display:block;font-weight:700;color:#334155;margin-bottom:4px;font-size:11px;text-transform:uppercase;">Họ và tên của bạn *</label>
              <input type="text" id="bdsCbName" required placeholder="VD: Nguyễn Minh Anh" style="width:100%;box-sizing:border-box;padding:10px 12px;border:1px solid #cbd5e1;border-radius:12px;font-size:13px;font-weight:600;outline:none;background:#f8fafc;"/>
            </div>
            <div>
              <label style="display:block;font-weight:700;color:#334155;margin-bottom:4px;font-size:11px;text-transform:uppercase;">Số điện thoại liên hệ *</label>
              <input type="tel" id="bdsCbPhone" required placeholder="VD: 0912 345 678" style="width:100%;box-sizing:border-box;padding:10px 12px;border:1px solid #cbd5e1;border-radius:12px;font-size:13px;font-weight:600;outline:none;background:#f8fafc;"/>
            </div>
            <div>
              <label style="display:block;font-weight:700;color:#334155;margin-bottom:4px;font-size:11px;text-transform:uppercase;">Lời nhắn cho môi giới</label>
              <textarea id="bdsCbNotes" rows="3" placeholder="VD: Xin gọi lại cho tôi vào khung giờ 18h-20h để tư vấn thêm về căn này..." style="width:100%;box-sizing:border-box;padding:10px 12px;border:1px solid #cbd5e1;border-radius:12px;font-size:12px;outline:none;background:#f8fafc;resize:none;"></textarea>
            </div>
            <div id="bdsCbMsg" style="display:none;padding:9px 11px;border-radius:10px;font-size:12px;font-weight:600;"></div>
            <div style="display:flex;gap:8px;margin-top:4px;">
              <button type="submit" id="bdsCbSubmitBtn" style="flex:1;padding:11px 14px;border-radius:12px;border:none;background:linear-gradient(135deg,#4f46e5,#2563eb);color:#fff;font-size:13px;font-weight:800;cursor:pointer;">
                Gửi yêu cầu gọi lại
              </button>
              <button type="button" id="bdsCbCancelBtn" style="padding:11px 14px;border-radius:12px;border:none;background:#f1f5f9;color:#475569;font-size:12px;font-weight:700;cursor:pointer;">
                Đóng
              </button>
            </div>
          </form>
        </div>
      </div>
    `;

    document.body.appendChild(backdrop);

    // Tự điền sẵn tên/SĐT nếu trang chi tiết đã có sẵn từ hồ sơ user
    const existingLeadName = document.getElementById('lead_name')?.value?.trim() || '';
    const existingLeadPhone = document.getElementById('lead_phone')?.value?.trim() || '';
    if (existingLeadName) document.getElementById('bdsCbName').value = existingLeadName;
    if (existingLeadPhone) document.getElementById('bdsCbPhone').value = existingLeadPhone;

    const cleanupTimers = () => {
      if (connectTimeout) { clearTimeout(connectTimeout); connectTimeout = null; }
      if (timerInterval) { clearInterval(timerInterval); timerInterval = null; }
      if (ringInterval) { clearInterval(ringInterval); ringInterval = null; }
      stopRingTone();
    };

    const closeModal = () => {
      cleanupTimers();
      backdrop.remove();
    };

    const statusEl = document.getElementById('bdsConsultStatus');
    const timerEl = document.getElementById('bdsConsultTimer');
    const topDot = document.getElementById('bdsConsultTopDot');
    const topLabel = document.getElementById('bdsConsultTopLabel');
    const waves = [document.getElementById('bdsWave1'), document.getElementById('bdsWave2'), document.getElementById('bdsWave3')];

    // Bắt đầu hiệu ứng đổ chuông 3 giây đầu
    playSubtleRingBeep(false);
    ringInterval = setInterval(() => {
      if (!isMuted && !isConnected && !isEnded) playSubtleRingBeep(isSpeaker);
    }, 1500);

    // Sau đúng 3 giây -> Chuyển sang "Đang kết nối" màu xanh lá và đếm 00:01, 00:02...
    connectTimeout = setTimeout(() => {
      if (isEnded) return;
      isConnected = true;
      if (ringInterval) { clearInterval(ringInterval); ringInterval = null; }
      waves.forEach(w => { if (w) w.style.borderColor = 'rgba(34,197,94,0.45)'; });
      if (topDot) { topDot.style.background = '#22c55e'; topDot.style.boxShadow = '0 0 8px #22c55e'; }
      if (topLabel) topLabel.textContent = 'Đang trò chuyện trực tuyến';
      if (statusEl) {
        statusEl.textContent = '● Đang kết nối';
        statusEl.style.color = '#4ade80';
      }
      if (timerEl) {
        timerEl.style.display = 'block';
        timerEl.textContent = '00:01';
      }
      callSec = 1;
      timerInterval = setInterval(() => {
        if (isEnded) return;
        callSec += 1;
        const mm = String(Math.floor(callSec / 60)).padStart(2, '0');
        const ss = String(callSec % 60).padStart(2, '0');
        if (timerEl) timerEl.textContent = `${mm}:${ss}`;
      }, 1000);
    }, 3000);

    // Nút Bật/Tắt Micro
    document.getElementById('bdsConsultMuteBtn').onclick = () => {
      if (isEnded) return;
      isMuted = !isMuted;
      const circle = document.querySelector('#bdsConsultMuteBtn .bds-ctrl-circle');
      const icon = document.getElementById('bdsConsultMuteIcon');
      const lbl = document.getElementById('bdsConsultMuteLabel');
      circle?.classList.toggle('bds-consult-btn-on', isMuted);
      if (icon) icon.textContent = isMuted ? 'mic_off' : 'mic';
      if (lbl) lbl.textContent = isMuted ? 'Micro: Tắt' : 'Micro: Bật';
    };

    // Nút Bật/Tắt Loa ngoài
    document.getElementById('bdsConsultSpeakerBtn').onclick = () => {
      if (isEnded) return;
      isSpeaker = !isSpeaker;
      const circle = document.querySelector('#bdsConsultSpeakerBtn .bds-ctrl-circle');
      const icon = document.getElementById('bdsConsultSpeakerIcon');
      const lbl = document.getElementById('bdsConsultSpeakerLabel');
      circle?.classList.toggle('bds-consult-btn-on', isSpeaker);
      if (icon) icon.textContent = isSpeaker ? 'volume_up' : 'volume_down';
      if (lbl) lbl.textContent = isSpeaker ? 'Loa ngoài: Bật' : 'Loa ngoài';
    };

    // Nút Kết thúc cuộc gọi (đỏ): dừng bộ đếm -> hiện "Cuộc gọi đã kết thúc" -> đóng sau 1 giây
    document.getElementById('bdsConsultEndBtn').onclick = () => {
      if (isEnded) return;
      isEnded = true;
      cleanupTimers();
      waves.forEach(w => { if (w) w.style.display = 'none'; });
      if (topDot) { topDot.style.background = '#ef4444'; topDot.style.boxShadow = 'none'; }
      if (topLabel) topLabel.textContent = 'Đã ngắt kết nối';
      if (statusEl) {
        statusEl.textContent = 'Cuộc gọi đã kết thúc';
        statusEl.style.color = '#fca5a5';
      }
      setTimeout(closeModal, 1000);
    };

    // Chuyển sang Form Yêu cầu gọi lại
    document.getElementById('bdsConsultCallbackSwitchBtn').onclick = () => {
      isEnded = true;
      cleanupTimers();
      document.getElementById('bdsConsultCallView').style.display = 'none';
      document.getElementById('bdsConsultCallbackView').style.display = 'block';
      const closeX = document.getElementById('bdsConsultCloseX');
      if (closeX) { closeX.style.background = '#f1f5f9'; closeX.style.color = '#475569'; }
      document.getElementById('bdsCbPhone')?.focus();
    };

    document.getElementById('bdsConsultCloseX').onclick = closeModal;
    document.getElementById('bdsCbCancelBtn').onclick = closeModal;
    backdrop.addEventListener('click', (e) => { if (e.target === backdrop) closeModal(); });

    // Gửi Form Yêu cầu gọi lại -> POST /api/leads lưu trực tiếp vào danh sách khách quan tâm của môi giới
    document.getElementById('bdsConsultCallbackForm').addEventListener('submit', async (e) => {
      e.preventDefault();
      const cbName = (document.getElementById('bdsCbName')?.value || '').trim();
      const cbPhone = (document.getElementById('bdsCbPhone')?.value || '').trim();
      const cbNotes = (document.getElementById('bdsCbNotes')?.value || '').trim();
      const cbMsg = document.getElementById('bdsCbMsg');
      const submitBtn = document.getElementById('bdsCbSubmitBtn');

      const showCbMsg = (txt, ok) => {
        if (!cbMsg) return;
        cbMsg.style.display = 'block';
        cbMsg.style.background = ok ? '#ecfdf5' : '#fef2f2';
        cbMsg.style.color = ok ? '#065f46' : '#b91c1c';
        cbMsg.style.border = ok ? '1px solid #a7f3d0' : '1px solid #fecaca';
        cbMsg.textContent = txt;
      };

      if (!cbName || !cbPhone) {
        showCbMsg('Vui lòng nhập đầy đủ Họ tên và Số điện thoại!', false);
        return;
      }

      submitBtn.disabled = true;
      submitBtn.textContent = 'Đang gửi yêu cầu...';

      try {
        const authToken = localStorage.getItem('accessToken') || localStorage.getItem('token') || '';
        const headers = { 'Content-Type': 'application/json' };
        if (authToken) headers['Authorization'] = 'Bearer ' + authToken;
        const emailVal = document.getElementById('lead_email')?.value?.trim() || '';
        const fullNote = `[Yêu cầu gọi lại] ${cbNotes || ('Khách yêu cầu gọi lại tư vấn BĐS ' + (listingTitle || ''))}`;

        if (listingId > 0) {
          const res = await fetch('/api/leads', {
            method: 'POST',
            headers,
            body: JSON.stringify({
              listingId,
              customerName: cbName,
              customerPhone: cbPhone,
              customerEmail: emailVal,
              notes: fullNote
            })
          });
          const data = await res.json().catch(() => ({}));
          if (res.ok) {
            showCbMsg(`✅ Đã gửi yêu cầu gọi lại cho ${name}! Thông tin của bạn đã được lưu vào danh sách khách hàng quan tâm.`, true);
            window.showUiToast('📞 Đã gửi yêu cầu gọi lại thành công!', 'success');
            setTimeout(closeModal, 1500);
          } else {
            showCbMsg('⚠️ ' + (data.message || 'Không thể gửi yêu cầu gọi lại.'), false);
          }
        } else {
          showCbMsg(`✅ Đã ghi nhận yêu cầu gọi lại cho ${name}!`, true);
          window.showUiToast('📞 Đã ghi nhận yêu cầu gọi lại!', 'success');
          setTimeout(closeModal, 1300);
        }
      } catch (err) {
        showCbMsg('❌ Lỗi kết nối máy chủ: ' + err.message, false);
      } finally {
        submitBtn.disabled = false;
        submitBtn.textContent = 'Gửi yêu cầu gọi lại';
      }
    });
  };

  // Tự động chặn mọi thẻ <a href="tel:..."> trên trang để mở thao tác gọi kiểu iPhone
  document.addEventListener('click', function (e) {
    const link = e.target && e.target.closest ? e.target.closest('a[href^="tel:"]') : null;
    if (!link) return;
    e.preventDefault();
    e.stopPropagation();
    const rawHref = link.getAttribute('href') || '';
    const phone = rawHref.replace(/^tel:/i, '').trim();
    if (!phone) return;
    let name = link.getAttribute('data-call-name') || '';
    if (!name) {
      const card = link.closest('.rounded-2xl, .rounded-xl, .bg-white');
      const heading = card?.querySelector('a[href*="user_profile.html?userId="], #fullName, h2, strong');
      if (heading) {
        const candidate = (heading.textContent || '').trim();
        if (candidate && !/^\+?\d[\d\s\-]+$/.test(candidate) && candidate.length <= 60) {
          name = candidate.replace(/^account_circle\s*/i, '').trim();
        }
      }
    }
    window.openIphoneCallSheet(phone, name);
  }, true);

  // ==========================================================================
  // 2. KHUNG XÁC NHẬN TÙY CHỈNH (Thay thế window.confirm() cho Đánh dấu đã bán/thuê, v.v.)
  // ==========================================================================
  window.openCustomConfirmModal = function (opts = {}) {
    ensureHelperStyles();
    return new Promise((resolve) => {
      document.getElementById('bds-custom-confirm-modal')?.remove();
      const tone = opts.tone || 'indigo';
      const toneMap = {
        emerald: { iconBg: '#d1fae5', iconColor: '#059669', btnBg: '#059669', btnHover: '#047857', icon: opts.icon || 'verified' },
        blue: { iconBg: '#dbeafe', iconColor: '#2563eb', btnBg: '#2563eb', btnHover: '#1d4ed8', icon: opts.icon || 'key' },
        red: { iconBg: '#fee2e2', iconColor: '#dc2626', btnBg: '#dc2626', btnHover: '#b91c1c', icon: opts.icon || 'warning' },
        amber: { iconBg: '#fef3c7', iconColor: '#d97706', btnBg: '#d97706', btnHover: '#b45309', icon: opts.icon || 'info' },
        indigo: { iconBg: '#e0e7ff', iconColor: '#4f46e5', btnBg: '#4f46e5', btnHover: '#4338ca', icon: opts.icon || 'help' }
      };
      const t = toneMap[tone] || toneMap.indigo;

      const wrap = document.createElement('div');
      wrap.id = 'bds-custom-confirm-modal';
      wrap.className = 'bds-fade-in';
      wrap.style.cssText = 'position:fixed;inset:0;z-index:10010;background:rgba(15,23,42,0.58);backdrop-filter:blur(4px);display:flex;align-items:center;justify-content:center;padding:16px;';

      wrap.innerHTML = `
        <div style="background:#fff;border-radius:24px;max-width:440px;width:100%;padding:24px;box-shadow:0 24px 60px rgba(0,0,0,0.28);border:1px solid #e2e8f0;">
          <div style="display:flex;align-items:flex-start;gap:14px;">
            <div style="width:44px;height:44px;border-radius:14px;background:${t.iconBg};color:${t.iconColor};display:flex;align-items:center;justify-content:center;flex-shrink:0;">
              <span class="material-symbols-outlined" style="font-size:24px;">${esc(t.icon)}</span>
            </div>
            <div style="flex:1;min-width:0;">
              <h3 style="margin:0;font-size:16px;font-weight:800;color:#0f172a;line-height:1.35;">${esc(opts.title || 'Xác nhận thao tác')}</h3>
              <p style="margin:8px 0 0;font-size:13px;color:#334155;line-height:1.55;">${esc(opts.message || '')}</p>
              ${opts.detail ? `<div style="margin-top:10px;padding:10px 12px;background:#f8fafc;border:1px solid #e2e8f0;border-radius:12px;font-size:12px;color:#475569;line-height:1.5;">${esc(opts.detail)}</div>` : ''}
            </div>
          </div>
          <div style="display:flex;justify-content:flex-end;gap:10px;margin-top:22px;">
            <button type="button" id="bdsConfirmCancelBtn" style="padding:10px 18px;border-radius:12px;border:1px solid #cbd5e1;background:#fff;color:#475569;font-size:13px;font-weight:700;cursor:pointer;">
              ${esc(opts.cancelText || 'Hủy')}
            </button>
            <button type="button" id="bdsConfirmOkBtn" style="padding:10px 22px;border-radius:12px;border:none;background:${t.btnBg};color:#fff;font-size:13px;font-weight:800;cursor:pointer;box-shadow:0 4px 12px rgba(0,0,0,0.14);">
              ${esc(opts.okText || 'OK')}
            </button>
          </div>
        </div>
      `;

      const done = (val) => {
        wrap.remove();
        resolve(val);
      };
      wrap.addEventListener('click', (e) => { if (e.target === wrap) done(false); });
      document.body.appendChild(wrap);
      document.getElementById('bdsConfirmCancelBtn').onclick = () => done(false);
      document.getElementById('bdsConfirmOkBtn').onclick = () => done(true);
    });
  };

  // ==========================================================================
  // 3. KHUNG NHẬP LÝ DO BẮT BUỘC / TÙY CHỌN (Dùng cho Xóa tin, Gỡ tin, Xử lý báo cáo)
  // ==========================================================================
  window.openReasonActionModal = function (opts = {}) {
    ensureHelperStyles();
    return new Promise((resolve) => {
      document.getElementById('bds-reason-action-modal')?.remove();
      const required = opts.required !== false;
      const presets = Array.isArray(opts.presets) ? opts.presets : [];
      const tone = opts.tone || 'red';
      const btnBg = tone === 'amber' ? '#d97706' : (tone === 'indigo' ? '#4f46e5' : '#dc2626');
      const iconBg = tone === 'amber' ? '#fef3c7' : (tone === 'indigo' ? '#e0e7ff' : '#fee2e2');
      const iconColor = tone === 'amber' ? '#d97706' : (tone === 'indigo' ? '#4f46e5' : '#dc2626');
      const iconName = opts.icon || (tone === 'red' ? 'delete_forever' : 'gavel');

      const wrap = document.createElement('div');
      wrap.id = 'bds-reason-action-modal';
      wrap.className = 'bds-fade-in';
      wrap.style.cssText = 'position:fixed;inset:0;z-index:10015;background:rgba(15,23,42,0.58);backdrop-filter:blur(4px);display:flex;align-items:center;justify-content:center;padding:16px;';

      wrap.innerHTML = `
        <div style="background:#fff;border-radius:24px;max-width:480px;width:100%;padding:24px;box-shadow:0 24px 60px rgba(0,0,0,0.3);border:1px solid #e2e8f0;">
          <div style="display:flex;align-items:flex-start;gap:12px;">
            <div style="width:42px;height:42px;border-radius:14px;background:${iconBg};color:${iconColor};display:flex;align-items:center;justify-content:center;flex-shrink:0;">
              <span class="material-symbols-outlined" style="font-size:24px;">${esc(iconName)}</span>
            </div>
            <div style="flex:1;min-width:0;">
              <h3 style="margin:0;font-size:16px;font-weight:800;color:#0f172a;">${esc(opts.title || 'Nhập lý do xác nhận')}</h3>
              ${opts.subtitle ? `<p style="margin:5px 0 0;font-size:12px;color:#475569;line-height:1.5;">${esc(opts.subtitle)}</p>` : ''}
            </div>
          </div>

          ${presets.length > 0 ? `
            <div style="margin-top:14px;">
              <div style="font-size:11px;font-weight:700;color:#64748b;margin-bottom:6px;">Chọn nhanh lý do phổ biến:</div>
              <div style="display:flex;flex-wrap:wrap;gap:6px;">
                ${presets.map(p => `
                  <button type="button" class="bds-preset-reason" data-reason="${esc(p)}" style="padding:5px 10px;border-radius:999px;border:1px solid #cbd5e1;background:#f8fafc;color:#334155;font-size:11px;font-weight:600;cursor:pointer;transition:all 0.15s;">
                    ${esc(p)}
                  </button>
                `).join('')}
              </div>
            </div>
          ` : ''}

          <div style="margin-top:14px;">
            <label for="bdsReasonModalInput" style="display:block;font-size:12px;font-weight:700;color:#1e293b;margin-bottom:6px;">
              ${esc(opts.label || 'Lý do thực hiện')}${required ? ' <span style="color:#dc2626;">*</span>' : ' <span style="color:#94a3b8;font-weight:500;">(không bắt buộc)</span>'}
            </label>
            <textarea id="bdsReasonModalInput" rows="3" maxlength="300" placeholder="${esc(opts.placeholder || 'Nhập lý do cụ thể...')}"
              style="width:100%;padding:10px 12px;border-radius:12px;border:1px solid #cbd5e1;font-size:13px;outline:none;resize:none;box-sizing:border-box;">${esc(opts.defaultValue || '')}</textarea>
            <div id="bdsReasonModalError" style="display:none;margin-top:6px;font-size:11px;font-weight:700;color:#dc2626;"></div>
          </div>

          <div style="display:flex;justify-content:flex-end;gap:10px;margin-top:18px;">
            <button type="button" id="bdsReasonCancelBtn" style="padding:10px 18px;border-radius:12px;border:1px solid #cbd5e1;background:#fff;color:#475569;font-size:13px;font-weight:700;cursor:pointer;">
              ${esc(opts.cancelText || 'Hủy')}
            </button>
            <button type="button" id="bdsReasonOkBtn" style="padding:10px 22px;border-radius:12px;border:none;background:${btnBg};color:#fff;font-size:13px;font-weight:800;cursor:pointer;box-shadow:0 4px 12px rgba(0,0,0,0.16);">
              ${esc(opts.okText || 'OK')}
            </button>
          </div>
        </div>
      `;

      const done = (val) => {
        wrap.remove();
        resolve(val);
      };
      wrap.addEventListener('click', (e) => { if (e.target === wrap) done(null); });
      document.body.appendChild(wrap);

      const inputEl = document.getElementById('bdsReasonModalInput');
      const errEl = document.getElementById('bdsReasonModalError');
      inputEl?.focus();

      wrap.querySelectorAll('.bds-preset-reason').forEach(btn => {
        btn.addEventListener('click', () => {
          if (inputEl) {
            inputEl.value = btn.getAttribute('data-reason') || '';
            inputEl.focus();
          }
          if (errEl) errEl.style.display = 'none';
        });
      });

      document.getElementById('bdsReasonCancelBtn').onclick = () => done(null);
      document.getElementById('bdsReasonOkBtn').onclick = () => {
        const val = (inputEl?.value || '').trim();
        if (required && !val) {
          if (errEl) {
            errEl.textContent = 'Vui lòng nhập hoặc chọn lý do trước khi xác nhận!';
            errEl.style.display = 'block';
          }
          inputEl?.focus();
          return;
        }
        done(val);
      };
    });
  };

  // ==========================================================================
  // 4. SỐ ĐẾM NHẢY TỰ ĐỘNG (COUNT-UP ANIMATION)
  // ==========================================================================
  window.animateCountUp = function (el, targetVal, opts = {}) {
    if (!el) return;
    const target = Number(targetVal) || 0;
    const prefix = opts.prefix || '';
    const suffix = opts.suffix || '';
    const duration = opts.duration || 680;
    const useLocale = opts.locale !== false;

    if (el._bdsCountRaf) cancelAnimationFrame(el._bdsCountRaf);

    const fmt = (n) => {
      const rounded = Math.round(n);
      return prefix + (useLocale ? rounded.toLocaleString('vi-VN') : String(rounded)) + suffix;
    };

    if (target <= 0) {
      el.textContent = fmt(0);
      return;
    }

    const startTime = performance.now();
    function step(now) {
      const progress = Math.min((now - startTime) / duration, 1);
      const eased = 1 - Math.pow(1 - progress, 3);
      el.textContent = fmt(target * eased);
      if (progress < 1) {
        el._bdsCountRaf = requestAnimationFrame(step);
      } else {
        el.textContent = fmt(target);
        el._bdsCountRaf = null;
      }
    }
    el._bdsCountRaf = requestAnimationFrame(step);
  };

  // ==========================================================================
  // 5. MODAL BẢN ĐỒ TƯƠNG TÁC MINI (XEM VỊ TRÍ BĐS NGAY CẠNH ĐỊA CHỈ)
  // ==========================================================================
  window.openInteractiveMapModal = function (opts = {}) {
    ensureHelperStyles();
    document.getElementById('bds-interactive-map-modal')?.remove();

    const title = opts.title || 'Vị trí Bất động sản';
    const address = (opts.address || 'Việt Nam').trim();
    const priceText = opts.priceText || '';
    const listingId = opts.listingId || null;
    const mapQuery = encodeURIComponent(address);

    const wrap = document.createElement('div');
    wrap.id = 'bds-interactive-map-modal';
    wrap.className = 'bds-fade-in';
    wrap.style.cssText = 'position:fixed;inset:0;z-index:10025;background:rgba(15,23,42,0.68);backdrop-filter:blur(5px);display:flex;align-items:center;justify-content:center;padding:16px;';

    wrap.innerHTML = `
      <div style="background:#fff;border-radius:24px;max-width:760px;width:100%;overflow:hidden;box-shadow:0 28px 70px rgba(0,0,0,0.38);border:1px solid #e2e8f0;display:flex;flex-direction:column;max-height:92vh;">
        <div style="padding:16px 20px;border-bottom:1px solid #e2e8f0;display:flex;align-items:flex-start;justify-content:space-between;gap:12px;background:linear-gradient(90deg,#eef2ff,#f8fafc);">
          <div style="min-width:0;flex:1;">
            <div style="display:flex;align-items:center;gap:6px;font-size:11px;font-weight:800;color:#4f46e5;text-transform:uppercase;letter-spacing:0.4px;">
              <span class="material-symbols-outlined" style="font-size:16px;">location_on</span>
              <span>Bản đồ vị trí bất động sản</span>
              ${priceText ? `<span style="margin-left:6px;padding:2px 8px;border-radius:999px;background:#fee2e2;color:#dc2626;font-weight:900;">${esc(priceText)}</span>` : ''}
            </div>
            <h3 style="margin:4px 0 0;font-size:15px;font-weight:800;color:#0f172a;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;">${esc(title)}</h3>
            <p style="margin:3px 0 0;font-size:12px;color:#475569;">📍 ${esc(address)}</p>
          </div>
          <button type="button" id="bdsCloseMapModalBtn" style="width:34px;height:34px;border-radius:999px;border:1px solid #cbd5e1;background:#fff;color:#475569;font-weight:800;cursor:pointer;flex-shrink:0;display:flex;align-items:center;justify-content:center;">✕</button>
        </div>

        <div style="position:relative;width:100%;height:410px;background:#e2e8f0;">
          <iframe width="100%" height="100%" style="border:0;display:block;" loading="lazy" allowfullscreen
            src="https://maps.google.com/maps?q=${mapQuery}&t=&z=16&ie=UTF8&iwloc=&output=embed"></iframe>
        </div>

        <div style="padding:12px 20px;background:#f8fafc;border-top:1px solid #e2e8f0;display:flex;flex-wrap:wrap;align-items:center;justify-content:space-between;gap:10px;">
          <div style="display:flex;align-items:center;gap:8px;flex-wrap:wrap;">
            <a href="https://www.google.com/maps/search/?api=1&query=${mapQuery}" target="_blank" rel="noopener"
              style="padding:8px 14px;border-radius:12px;background:#4f46e5;color:#fff;font-size:12px;font-weight:700;text-decoration:none;display:inline-flex;align-items:center;gap:5px;">
              <span class="material-symbols-outlined" style="font-size:16px;">directions</span> Chỉ đường trên Google Maps
            </a>
            <button type="button" id="bdsCopyMapAddrBtn" style="padding:8px 13px;border-radius:12px;background:#fff;border:1px solid #cbd5e1;color:#334155;font-size:12px;font-weight:700;cursor:pointer;display:inline-flex;align-items:center;gap:5px;">
              <span class="material-symbols-outlined" style="font-size:15px;">content_copy</span> Sao chép địa chỉ
            </button>
          </div>
          ${listingId ? `
            <a href="property_detail.html?id=${listingId}" style="padding:8px 14px;border-radius:12px;background:#ecfdf5;border:1px solid #a7f3d0;color:#047857;font-size:12px;font-weight:800;text-decoration:none;display:inline-flex;align-items:center;gap:4px;">
              Xem chi tiết BĐS <span class="material-symbols-outlined" style="font-size:15px;">arrow_forward</span>
            </a>
          ` : ''}
        </div>
      </div>
    `;

    const closeMap = () => wrap.remove();
    wrap.addEventListener('click', (e) => { if (e.target === wrap) closeMap(); });
    document.body.appendChild(wrap);
    document.getElementById('bdsCloseMapModalBtn').onclick = closeMap;
    document.getElementById('bdsCopyMapAddrBtn').onclick = () => {
      try { navigator.clipboard.writeText(address); } catch { }
      window.showUiToast('Đã sao chép địa chỉ bất động sản', 'success');
    };
  };

  // ==========================================================================
  // 6. XEM ẢNH NGAY / LIGHTBOX GALLERY TOÀN MÀN HÌNH CÓ PHÓNG TO - THU NHỎ & KÉO XEM
  // ==========================================================================
  window.openQuickGalleryLightbox = function (opts = {}) {
    ensureHelperStyles();
    document.getElementById('bds-quick-gallery-modal')?.remove();

    const imgs = (Array.isArray(opts.images) && opts.images.length > 0)
      ? opts.images.filter(Boolean)
      : ['https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=1200&q=80'];
    let idx = Math.min(Math.max(0, Number(opts.startIndex) || 0), imgs.length - 1);
    const title = opts.title || 'Bộ sưu tập hình ảnh BĐS';
    const priceText = opts.priceText || '';
    const address = opts.address || '';
    const listingId = opts.listingId || null;

    let zoomScale = 1;
    let panX = 0;
    let panY = 0;
    let isDragging = false;
    let dragStartX = 0;
    let dragStartY = 0;

    const wrap = document.createElement('div');
    wrap.id = 'bds-quick-gallery-modal';
    wrap.className = 'bds-fade-in';
    wrap.style.cssText = 'position:fixed;inset:0;z-index:10030;background:rgba(2,6,23,0.94);backdrop-filter:blur(8px);display:flex;flex-direction:column;color:#fff;user-select:none;';

    wrap.innerHTML = `
      <div style="padding:12px 18px;display:flex;align-items:center;justify-content:space-between;gap:12px;background:rgba(15,23,42,0.88);border-bottom:1px solid rgba(255,255,255,0.12);z-index:5;">
        <div style="min-width:0;flex:1;">
          <div style="display:flex;align-items:center;gap:8px;flex-wrap:wrap;">
            <span id="bdsQgCounter" style="padding:3px 10px;border-radius:999px;background:rgba(255,255,255,0.14);font-size:11px;font-weight:800;">${idx + 1} / ${imgs.length} ảnh</span>
            ${priceText ? `<span style="font-size:13px;font-weight:900;color:#fca5a5;">${esc(priceText)}</span>` : ''}
          </div>
          <div style="font-size:14px;font-weight:800;margin-top:3px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;">${esc(title)}</div>
        </div>
        <div style="display:flex;align-items:center;gap:6px;flex-shrink:0;flex-wrap:wrap;">
          <!-- Bộ nút Phóng to / Thu nhỏ / Đặt lại 100% -->
          <div style="display:inline-flex;align-items:center;gap:2px;padding:3px;border-radius:12px;background:rgba(255,255,255,0.1);border:1px solid rgba(255,255,255,0.18);">
            <button type="button" id="bdsQgZoomOut" title="Thu nhỏ (-)" style="width:30px;height:30px;border-radius:8px;background:transparent;border:none;color:#fff;font-size:18px;font-weight:800;cursor:pointer;display:flex;align-items:center;justify-content:center;transition:background 0.15s;">−</button>
            <button type="button" id="bdsQgZoomReset" title="Đặt lại 100% (Phím 0)" style="min-width:50px;height:30px;padding:0 8px;border-radius:8px;background:rgba(255,255,255,0.12);border:none;color:#e0e7ff;font-size:11px;font-weight:800;cursor:pointer;">100%</button>
            <button type="button" id="bdsQgZoomIn" title="Phóng to (+)" style="width:30px;height:30px;border-radius:8px;background:transparent;border:none;color:#fff;font-size:18px;font-weight:800;cursor:pointer;display:flex;align-items:center;justify-content:center;transition:background 0.15s;">+</button>
          </div>
          ${address ? `<button type="button" id="bdsQgOpenMap" style="padding:7px 11px;border-radius:10px;background:rgba(255,255,255,0.14);border:1px solid rgba(255,255,255,0.2);color:#fff;font-size:11px;font-weight:700;cursor:pointer;">🗺️ Bản đồ</button>` : ''}
          ${listingId ? `<a href="property_detail.html?id=${listingId}" style="padding:7px 11px;border-radius:10px;background:#4f46e5;color:#fff;font-size:11px;font-weight:700;text-decoration:none;">Chi tiết ↗</a>` : ''}
          <button type="button" id="bdsQgCloseBtn" title="Đóng (ESC)" style="width:36px;height:36px;border-radius:999px;background:rgba(239,68,68,0.86);border:none;color:#fff;font-size:17px;font-weight:800;cursor:pointer;">✕</button>
        </div>
      </div>

      <div id="bdsQgStage" style="flex:1;position:relative;display:flex;align-items:center;justify-content:center;padding:18px 58px;min-height:0;overflow:hidden;">
        ${imgs.length > 1 ? `
          <button type="button" id="bdsQgPrevBtn" style="position:absolute;left:14px;top:50%;transform:translateY(-50%);z-index:4;width:44px;height:44px;border-radius:999px;background:rgba(255,255,255,0.16);border:1px solid rgba(255,255,255,0.22);color:#fff;font-size:24px;cursor:pointer;display:flex;align-items:center;justify-content:center;">‹</button>
          <button type="button" id="bdsQgNextBtn" style="position:absolute;right:14px;top:50%;transform:translateY(-50%);z-index:4;width:44px;height:44px;border-radius:999px;background:rgba(255,255,255,0.16);border:1px solid rgba(255,255,255,0.22);color:#fff;font-size:24px;cursor:pointer;display:flex;align-items:center;justify-content:center;">›</button>
        ` : ''}
        <img id="bdsQgMainImg" src="${esc(imgs[idx])}" alt="${esc(title)}" draggable="false"
          style="max-width:100%;max-height:100%;object-fit:contain;border-radius:14px;box-shadow:0 24px 60px rgba(0,0,0,0.55);transition:transform 0.18s ease-out, opacity 0.16s ease;cursor:zoom-in;transform-origin:center center;"/>
        <div style="position:absolute;bottom:12px;left:50%;transform:translateX(-50%);z-index:4;background:rgba(15,23,42,0.72);border:1px solid rgba(255,255,255,0.14);padding:4px 12px;border-radius:999px;font-size:11px;color:#cbd5e1;pointer-events:none;">
          🔍 Bấm nút + / −, cuộn chuột hoặc nhấp đúp ảnh để phóng to / thu nhỏ
        </div>
      </div>

      ${imgs.length > 1 ? `
        <div id="bdsQgThumbs" style="padding:10px 16px 14px;background:rgba(15,23,42,0.92);border-top:1px solid rgba(255,255,255,0.1);display:flex;align-items:center;justify-content:center;gap:8px;overflow-x:auto;z-index:5;">
          ${imgs.map((src, i) => `
            <button type="button" data-qg-idx="${i}" style="padding:0;width:68px;height:48px;border-radius:9px;overflow:hidden;border:2px solid ${i === idx ? '#818cf8' : 'rgba(255,255,255,0.2)'};opacity:${i === idx ? '1' : '0.6'};cursor:pointer;flex-shrink:0;background:#1e293b;">
              <img src="${esc(src)}" style="width:100%;height:100%;object-fit:cover;display:block;"/>
            </button>
          `).join('')}
        </div>
      ` : ''}
    `;

    document.body.appendChild(wrap);
    document.body.style.overflow = 'hidden';

    const stage = document.getElementById('bdsQgStage');
    const mainImg = document.getElementById('bdsQgMainImg');
    const counterEl = document.getElementById('bdsQgCounter');
    const zoomResetBtn = document.getElementById('bdsQgZoomReset');
    const zoomOutBtn = document.getElementById('bdsQgZoomOut');
    const zoomInBtn = document.getElementById('bdsQgZoomIn');

    function applyZoomTransform(smooth = true) {
      if (!mainImg) return;
      if (zoomScale <= 1) {
        zoomScale = 1;
        panX = 0;
        panY = 0;
      }
      mainImg.style.transition = smooth ? 'transform 0.18s ease-out, opacity 0.16s ease' : 'none';
      mainImg.style.transform = `translate3d(${panX}px, ${panY}px, 0) scale(${zoomScale})`;
      mainImg.style.cursor = zoomScale > 1 ? (isDragging ? 'grabbing' : 'grab') : 'zoom-in';
      if (zoomResetBtn) zoomResetBtn.textContent = `${Math.round(zoomScale * 100)}%`;
      if (zoomOutBtn) zoomOutBtn.style.opacity = zoomScale <= 1 ? '0.45' : '1';
      if (zoomInBtn) zoomInBtn.style.opacity = zoomScale >= 3.5 ? '0.45' : '1';
    }

    function setZoom(nextScale) {
      zoomScale = Math.max(1, Math.min(3.5, Math.round(nextScale * 100) / 100));
      applyZoomTransform(true);
    }

    function showSlide(newIdx) {
      idx = (newIdx + imgs.length) % imgs.length;
      zoomScale = 1;
      panX = 0;
      panY = 0;
      if (mainImg) {
        mainImg.style.opacity = '0.25';
        setTimeout(() => {
          mainImg.src = imgs[idx];
          applyZoomTransform(false);
          mainImg.style.opacity = '1';
        }, 90);
      }
      if (counterEl) counterEl.textContent = `${idx + 1} / ${imgs.length} ảnh`;
      wrap.querySelectorAll('[data-qg-idx]').forEach(btn => {
        const i = Number(btn.getAttribute('data-qg-idx'));
        btn.style.borderColor = i === idx ? '#818cf8' : 'rgba(255,255,255,0.2)';
        btn.style.opacity = i === idx ? '1' : '0.6';
      });
    }

    applyZoomTransform(false);

    const onWheel = (e) => {
      e.preventDefault();
      const delta = e.deltaY < 0 ? 0.25 : -0.25;
      setZoom(zoomScale + delta);
    };
    stage?.addEventListener('wheel', onWheel, { passive: false });

    mainImg?.addEventListener('dblclick', (e) => {
      e.stopPropagation();
      setZoom(zoomScale > 1.05 ? 1 : 2.1);
    });

    const onMouseDown = (e) => {
      if (zoomScale <= 1 || e.button !== 0) return;
      isDragging = true;
      dragStartX = e.clientX - panX;
      dragStartY = e.clientY - panY;
      applyZoomTransform(false);
    };
    const onWinMouseMove = (e) => {
      if (!isDragging) return;
      panX = e.clientX - dragStartX;
      panY = e.clientY - dragStartY;
      applyZoomTransform(false);
    };
    const onWinMouseUp = () => {
      if (!isDragging) return;
      isDragging = false;
      applyZoomTransform(true);
    };
    mainImg?.addEventListener('mousedown', onMouseDown);
    window.addEventListener('mousemove', onWinMouseMove);
    window.addEventListener('mouseup', onWinMouseUp);

    stage?.addEventListener('click', (e) => {
      if (e.target === stage) closeQg();
    });

    const closeQg = () => {
      document.removeEventListener('keydown', onKey);
      window.removeEventListener('mousemove', onWinMouseMove);
      window.removeEventListener('mouseup', onWinMouseUp);
      document.body.style.overflow = '';
      wrap.remove();
    };
    const onKey = (e) => {
      if (e.key === 'Escape') closeQg();
      if (e.key === 'ArrowLeft' && imgs.length > 1) showSlide(idx - 1);
      if (e.key === 'ArrowRight' && imgs.length > 1) showSlide(idx + 1);
      if (e.key === '+' || e.key === '=') setZoom(zoomScale + 0.35);
      if (e.key === '-' || e.key === '_') setZoom(zoomScale - 0.35);
      if (e.key === '0') setZoom(1);
    };
    document.addEventListener('keydown', onKey);

    document.getElementById('bdsQgCloseBtn').onclick = closeQg;
    zoomInBtn.onclick = () => setZoom(zoomScale + 0.35);
    zoomOutBtn.onclick = () => setZoom(zoomScale - 0.35);
    zoomResetBtn.onclick = () => setZoom(1);
    document.getElementById('bdsQgPrevBtn')?.addEventListener('click', () => showSlide(idx - 1));
    document.getElementById('bdsQgNextBtn')?.addEventListener('click', () => showSlide(idx + 1));
    wrap.querySelectorAll('[data-qg-idx]').forEach(btn => {
      btn.onclick = () => showSlide(Number(btn.getAttribute('data-qg-idx')));
    });
    document.getElementById('bdsQgOpenMap')?.addEventListener('click', () => {
      closeQg();
      window.openInteractiveMapModal({ title, address, priceText, listingId });
    });
  };

  // ==========================================================================
  // 7. SCROLL REVEAL (XUẤT HIỆN DẦN KHI CUỘN HOẶC KHI CHUYỂN TRANG - STAGGERED 0.1s)
  // ==========================================================================
  let activeScrollObserver = null;
  window.initScrollRevealCards = function (rootSelector = '#listings', opts = {}) {
    ensureHelperStyles();
    if (activeScrollObserver) {
      activeScrollObserver.disconnect();
      activeScrollObserver = null;
    }
    const root = typeof rootSelector === 'string' ? document.querySelector(rootSelector) : rootSelector;
    if (!root) return;
    const cards = Array.from(root.querySelectorAll('.bds-scroll-reveal'));
    if (cards.length === 0) return;

    // Khi chuyển trang phân trang: chạy fade-up nối tiếp từ trên xuống ngay lập tức
    if (opts && opts.forceStagger) {
      cards.forEach((el, idx) => {
        const delayMs = Math.min(idx * 90, 560);
        el.style.transitionDelay = delayMs + 'ms';
        requestAnimationFrame(() => {
          requestAnimationFrame(() => el.classList.add('bds-revealed'));
        });
        setTimeout(() => {
          el.classList.remove('bds-scroll-reveal', 'bds-revealed');
          el.style.transitionDelay = '';
        }, 620 + delayMs);
      });
      return;
    }

    if (!('IntersectionObserver' in window)) {
      cards.forEach(c => c.classList.remove('bds-scroll-reveal'));
      return;
    }

    activeScrollObserver = new IntersectionObserver((entries) => {
      const entering = entries.filter(e => e.isIntersecting).map(e => e.target);
      entering.forEach((el, batchIdx) => {
        activeScrollObserver.unobserve(el);
        const delayMs = batchIdx * 100; // Nối tiếp nhau mỗi 0.1s
        el.style.transitionDelay = delayMs + 'ms';
        requestAnimationFrame(() => el.classList.add('bds-revealed'));
        setTimeout(() => {
          el.classList.remove('bds-scroll-reveal', 'bds-revealed');
          el.style.transitionDelay = '';
        }, 620 + delayMs);
      });
    }, { threshold: 0.06, rootMargin: '0px 0px -20px 0px' });

    cards.forEach(c => activeScrollObserver.observe(c));
  };

  // ==========================================================================
  // 8. BOTTOM NAVIGATION BAR: KÍNH MỜ + BADGE TIN ĐÃ LƯU + TIM NẢY + CHẤM TRƯỢT ACTIVE
  // ==========================================================================
  function readSavedCountFromStorage() {
    try {
      const t = localStorage.getItem('accessToken') || localStorage.getItem('token');
      let key = 'fav_listings_guest';
      if (t) {
        const b64 = t.split('.')[1]?.replace(/-/g, '+').replace(/_/g, '/');
        if (b64) {
          const p = JSON.parse(decodeURIComponent(atob(b64).split('').map(c => '%' + ('00' + c.charCodeAt(0).toString(16)).slice(-2)).join('')));
          const uid = p?.sub || p?.nameid || p?.email;
          if (uid) key = 'fav_listings_' + uid;
        }
      }
      const arr = JSON.parse(localStorage.getItem(key) || '[]');
      return Array.isArray(arr) ? arr.length : 0;
    } catch {
      return 0;
    }
  }

  window.syncBottomNavSavedBadge = function (count) {
    const num = typeof count === 'number' ? count : readSavedCountFromStorage();
    const badge = document.getElementById('bdsNavSavedBadge');
    if (!badge) return;
    if (num > 0) {
      badge.textContent = num > 99 ? '99+' : String(num);
      badge.classList.remove('hidden');
      badge.classList.remove('bds-badge-pop');
      void badge.offsetWidth;
      badge.classList.add('bds-badge-pop');
    } else {
      badge.textContent = '0';
      badge.classList.add('hidden');
    }
  };

  window.triggerBottomNavHeartPop = function (count) {
    window.syncBottomNavSavedBadge(count);
    const circle = document.getElementById('bdsNavSavedCircle');
    const icon = document.getElementById('bdsNavSavedIcon');
    [circle, icon].forEach(el => {
      if (!el) return;
      el.classList.remove('bds-nav-heartbeat');
      void el.offsetWidth;
      el.classList.add('bds-nav-heartbeat');
    });
  };

  window.updateBottomNavActive = function (activeTab, animate = true) {
    const inner = document.getElementById('bdsBottomNavInner');
    const dot = document.getElementById('bdsBottomNavDot');
    if (!inner) return;

    const prevTab = inner.dataset.activeTab;
    if (animate && prevTab && prevTab !== activeTab) {
      try { sessionStorage.setItem('bds_nav_from_tab', prevTab); } catch { }
    }
    inner.dataset.activeTab = activeTab;
    const items = inner.querySelectorAll('[data-nav-tab]');
    let activeEl = null;

    items.forEach(item => {
      const tab = item.getAttribute('data-nav-tab');
      const isAct = tab === activeTab;
      const iconEl = item.querySelector('.bds-nav-icon');
      const labelEl = item.querySelector('.bds-nav-label');
      const circleEl = item.querySelector('#bdsNavSavedCircle');

      if (tab === 'saved') {
        item.classList.toggle('text-red-600', isAct);
        item.classList.toggle('text-gray-500', !isAct);
        if (labelEl) {
          labelEl.classList.toggle('font-extrabold', isAct);
          labelEl.classList.toggle('font-semibold', !isAct);
        }
        if (circleEl) {
          circleEl.classList.toggle('bg-red-500', isAct);
          circleEl.classList.toggle('text-white', isAct);
          circleEl.classList.toggle('border-red-400', isAct);
          circleEl.classList.toggle('bg-red-50', !isAct);
          circleEl.classList.toggle('text-red-500', !isAct);
          circleEl.classList.toggle('border-red-200', !isAct);
        }
        if (isAct && animate && circleEl) {
          circleEl.classList.remove('bds-nav-heartbeat');
          void circleEl.offsetWidth;
          circleEl.classList.add('bds-nav-heartbeat');
        }
      } else {
        item.classList.toggle('text-indigo-600', isAct);
        item.classList.toggle('text-gray-500', !isAct);
        if (labelEl) {
          labelEl.classList.toggle('font-extrabold', isAct);
          labelEl.classList.toggle('font-semibold', !isAct);
        }
        if (iconEl) {
          iconEl.classList.remove('bds-nav-icon-bounce');
          if (isAct && animate) {
            void iconEl.offsetWidth;
            iconEl.classList.add('bds-nav-icon-bounce');
          } else {
            iconEl.style.transform = isAct ? 'translateY(-1px)' : '';
          }
        }
      }
      if (isAct) activeEl = item;
    });

    if (dot && activeEl) {
      const innerRect = inner.getBoundingClientRect();
      const targetRect = activeEl.getBoundingClientRect();
      const centerX = (targetRect.left - innerRect.left) + (targetRect.width / 2) - 2.5;
      if (!animate) dot.style.transition = 'none';
      dot.style.opacity = '1';
      dot.style.background = activeTab === 'saved' ? '#ef4444' : '#4f46e5';
      dot.style.boxShadow = activeTab === 'saved' ? '0 0 8px rgba(239,68,68,0.55)' : '0 0 8px rgba(79,70,229,0.5)';
      dot.style.transform = `translateX(${Math.round(centerX)}px)`;
      if (!animate) {
        void dot.offsetWidth;
        dot.style.transition = '';
      }
    }
  };

  window.initBottomNavBar = function (initialTab = 'explore') {
    ensureHelperStyles();
    window.syncBottomNavSavedBadge();
    let fromTab = null;
    try {
      fromTab = sessionStorage.getItem('bds_nav_from_tab');
      sessionStorage.removeItem('bds_nav_from_tab');
    } catch { }

    requestAnimationFrame(() => {
      if (fromTab && fromTab !== initialTab) {
        window.updateBottomNavActive(fromTab, false);
        requestAnimationFrame(() => {
          requestAnimationFrame(() => window.updateBottomNavActive(initialTab, true));
        });
      } else {
        window.updateBottomNavActive(initialTab, false);
      }
    });

    const inner = document.getElementById('bdsBottomNavInner');
    if (inner && !inner.__bdsResizeBound) {
      inner.__bdsResizeBound = true;
      window.addEventListener('resize', () => {
        const cur = inner.dataset.activeTab || initialTab;
        window.updateBottomNavActive(cur, false);
      });
    }
  };

  // ==========================================================================
  // 10. CONFETTI (PHÁO GIẤY NHẸ KHI ĐĂNG TIN / NÂNG VIP / THANH TOÁN THÀNH CÔNG)
  // ==========================================================================
  window.fireCelebrationConfetti = function (theme = 'vip') {
    const colors = theme === 'vip'
      ? ['#f59e0b', '#fbbf24', '#ef4444', '#6366f1', '#10b981']
      : ['#6366f1', '#3b82f6', '#10b981', '#f59e0b', '#ec4899'];

    if (typeof window.confetti === 'function') {
      try {
        window.confetti({
          particleCount: 75,
          spread: 72,
          origin: { y: 0.62 },
          colors
        });
        setTimeout(() => {
          window.confetti({
            particleCount: 42,
            angle: 60,
            spread: 55,
            origin: { x: 0.08, y: 0.68 },
            colors
          });
          window.confetti({
            particleCount: 42,
            angle: 120,
            spread: 55,
            origin: { x: 0.92, y: 0.68 },
            colors
          });
        }, 210);
      } catch { }
    }
  };

  // ==========================================================================
  // 11. NÚT CUỘN LÊN ĐẦU TRANG (BACK-TO-TOP MƯỢT MÀ TOÀN WEBSITE)
  // ==========================================================================
  function initBackToTopButton() {
    if (!document.body || document.getElementById('bdsBackToTopBtn')) return;
    const btn = document.createElement('button');
    btn.id = 'bdsBackToTopBtn';
    btn.type = 'button';
    btn.title = 'Cuộn lên đầu trang';
    btn.setAttribute('aria-label', 'Cuộn lên đầu trang');
    btn.innerHTML = '<svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.6" stroke-linecap="round" stroke-linejoin="round"><path d="M18 15l-6-6-6 6"/></svg>';
    Object.assign(btn.style, {
      position: 'fixed',
      right: '18px',
      bottom: '84px',
      width: '44px',
      height: '44px',
      borderRadius: '9999px',
      display: 'flex',
      alignItems: 'center',
      justifyContent: 'center',
      background: 'rgba(255, 255, 255, 0.94)',
      color: '#4f46e5',
      border: '1px solid rgba(199, 210, 254, 0.95)',
      boxShadow: '0 10px 25px -6px rgba(15, 23, 42, 0.22)',
      backdropFilter: 'blur(8px)',
      WebkitBackdropFilter: 'blur(8px)',
      cursor: 'pointer',
      zIndex: '46',
      opacity: '0',
      transform: 'translate3d(0, 14px, 0) scale(0.9)',
      pointerEvents: 'none',
      transition: 'opacity 0.26s ease, transform 0.26s cubic-bezier(0.22, 1, 0.36, 1), background-color 0.2s ease, color 0.2s ease, bottom 0.25s ease'
    });

    btn.addEventListener('mouseenter', () => {
      btn.style.background = '#4f46e5';
      btn.style.color = '#ffffff';
      btn.style.transform = 'translate3d(0, -2px, 0) scale(1.04)';
    });
    btn.addEventListener('mouseleave', () => {
      btn.style.background = 'rgba(255, 255, 255, 0.94)';
      btn.style.color = '#4f46e5';
      btn.style.transform = window.scrollY > 340 ? 'translate3d(0, 0, 0) scale(1)' : 'translate3d(0, 14px, 0) scale(0.9)';
    });
    btn.addEventListener('click', () => {
      window.scrollTo({ top: 0, behavior: 'smooth' });
    });

    document.body.appendChild(btn);

    const updateBtnState = () => {
      const show = window.scrollY > 340;
      const compareBar = document.getElementById('floatingCompareBar');
      const compareVisible = Boolean(compareBar && compareBar.classList.contains('translate-y-0'));
      btn.style.bottom = compareVisible ? '152px' : '84px';
      btn.style.opacity = show ? '1' : '0';
      btn.style.pointerEvents = show ? 'auto' : 'none';
      if (!btn.matches(':hover')) {
        btn.style.transform = show ? 'translate3d(0, 0, 0) scale(1)' : 'translate3d(0, 14px, 0) scale(0.9)';
      }
    };

    window.addEventListener('scroll', updateBtnState, { passive: true });
    const compareBarEl = document.getElementById('floatingCompareBar');
    if (compareBarEl && typeof MutationObserver !== 'undefined') {
      new MutationObserver(updateBtnState).observe(compareBarEl, { attributes: true, attributeFilter: ['class'] });
    }
    updateBtnState();
  }

  // ==========================================================================
  // 8. MODAL NÂNG CẤP TIN NỔI BẬT / VIP (2 HẠNG GỌN: 0 = THƯỜNG, 1 = NỔI BẬT)
  // ==========================================================================
  window.openFeaturedUpgradeModal = function (opts = {}) {
    ensureHelperStyles();
    document.getElementById('bds-featured-upgrade-modal')?.remove();

    const listingId = opts.id;
    const listingTitle = opts.title || ('Tin #BDS-' + listingId);
    const isCurrentlyVip = Boolean(opts.isVip);
    const vipExpiresAt = opts.vipExpiresAt || null;
    const authToken = opts.token || localStorage.getItem('accessToken') || '';
    const onSuccess = typeof opts.onSuccess === 'function' ? opts.onSuccess : () => { };

    const pricing = {
      7: { days: 7, wallet: 150000, pushes: 10, tag: 'Chuẩn' },
      15: { days: 15, wallet: 270000, pushes: 18, tag: 'Tiết kiệm 16%' },
      30: { days: 30, wallet: 450000, pushes: 30, tag: 'Tiết kiệm 30%' }
    };

    let selectedDays = 7;
    let payMode = 'pushes'; // 'pushes' | 'wallet'
    let userPushes = null;
    let userTotalBal = null;
    let submitting = false;

    const parseUtc = (iso) => {
      if (!iso) return null;
      const s = String(iso).trim();
      const d = new Date(/(Z|[+-]\d{2}:\d{2})$/i.test(s) ? s : s + 'Z');
      return isNaN(d.getTime()) ? null : d;
    };
    const curVipExpObj = parseUtc(vipExpiresAt);
    const curVipNote = (isCurrentlyVip && curVipExpObj && curVipExpObj.getTime() > Date.now())
      ? `<div style="margin-top:10px;padding:8px 12px;border-radius:12px;background:#fffbeb;border:1px solid #fcd34d;color:#92400e;font-size:12px;font-weight:600;">⭐ Tin đang ở hạng Nổi bật đến <b>${esc(curVipExpObj.toLocaleString('vi-VN'))}</b> — mua thêm sẽ cộng dồn thời hạn.</div>`
      : '';

    const wrap = document.createElement('div');
    wrap.id = 'bds-featured-upgrade-modal';
    wrap.className = 'bds-fade-in';
    wrap.style.cssText = 'position:fixed;inset:0;z-index:10015;background:rgba(15,23,42,0.58);backdrop-filter:blur(4px);display:flex;align-items:center;justify-content:center;padding:16px;';

    wrap.innerHTML = `
      <div style="background:#fff;border-radius:24px;max-width:480px;width:100%;padding:24px;box-shadow:0 24px 60px rgba(0,0,0,0.28);border:1px solid #e2e8f0;max-height:92vh;overflow-y:auto;">
        <div style="display:flex;align-items:flex-start;justify-content:space-between;gap:12px;padding-bottom:12px;border-bottom:1px solid #f1f5f9;">
          <div>
            <h3 style="margin:0;font-size:16px;font-weight:800;color:#0f172a;display:flex;align-items:center;gap:6px;">
              <span>⭐</span> Nâng cấp Tin Nổi bật (VIP)
            </h3>
            <p style="margin:4px 0 0;font-size:12px;color:#64748b;line-height:1.45;">Hiển thị ưu tiên trên đầu danh sách (trên nhóm Tin Thường) kèm viền sáng & nhãn Tin Nổi bật.</p>
          </div>
          <button type="button" id="bdsVipCloseX" style="background:none;border:none;color:#94a3b8;cursor:pointer;font-size:20px;line-height:1;padding:2px 6px;">✕</button>
        </div>

        <div style="margin-top:12px;padding:10px 12px;border-radius:12px;background:#f8fafc;border:1px solid #e2e8f0;font-size:12px;color:#1e293b;font-weight:700;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;">
          #BDS-${esc(listingId)} • ${esc(listingTitle)}
        </div>
        ${curVipNote}

        <div style="margin-top:16px;">
          <div style="font-size:11px;font-weight:800;text-transform:uppercase;color:#475569;margin-bottom:8px;">1. Chọn thời hạn hiển thị Nổi bật</div>
          <div style="display:grid;grid-template-columns:repeat(3,1fr);gap:8px;" id="bdsVipDurationGrid">
            ${[7, 15, 30].map(d => {
      const p = pricing[d];
      return `
                <button type="button" data-days="${d}" class="bds-vip-dur-btn ${d === 7 ? 'bds-vip-sheen-soft' : ''}" style="padding:10px 8px;border-radius:14px;border:2px solid ${d === 7 ? '#d97706' : '#e2e8f0'};background:${d === 7 ? '#fffbeb' : '#fff'};cursor:pointer;text-align:center;transition:all 0.15s;">
                  <div style="font-size:13px;font-weight:800;color:#0f172a;">${d} ngày</div>
                  <div style="font-size:12px;font-weight:800;color:#b45309;margin-top:2px;">${p.wallet.toLocaleString('vi-VN')} đ</div>
                  <div style="font-size:11px;color:#64748b;margin-top:1px;">hoặc ${p.pushes} lượt</div>
                </button>
              `;
    }).join('')}
          </div>
        </div>

        <div style="margin-top:16px;">
          <div style="font-size:11px;font-weight:800;text-transform:uppercase;color:#475569;margin-bottom:8px;">2. Chọn phương thức thanh toán</div>
          <div style="display:grid;grid-template-columns:1fr 1fr;gap:8px;">
            <button type="button" id="bdsVipPayPushes" style="padding:10px 12px;border-radius:14px;border:2px solid #4f46e5;background:#eef2ff;cursor:pointer;text-align:left;transition:all 0.15s;">
              <div style="font-size:12px;font-weight:800;color:#312e81;">🚀 Quy đổi Lượt đẩy</div>
              <div id="bdsVipAvailPushes" style="font-size:11px;color:#4338ca;margin-top:2px;">Đang tải số lượt...</div>
            </button>
            <button type="button" id="bdsVipPayWallet" style="padding:10px 12px;border-radius:14px;border:2px solid #e2e8f0;background:#fff;cursor:pointer;text-align:left;transition:all 0.15s;">
              <div style="font-size:12px;font-weight:800;color:#0f172a;">💳 Trừ Số dư Ví BĐS</div>
              <div id="bdsVipAvailWallet" style="font-size:11px;color:#64748b;margin-top:2px;">Đang tải số dư...</div>
            </button>
          </div>
        </div>

        <div id="bdsVipSummaryBox" style="margin-top:14px;padding:12px 14px;border-radius:14px;background:#f8fafc;border:1px solid #cbd5e1;font-size:12px;color:#334155;line-height:1.5;"></div>
        <div id="bdsVipErrBox" style="display:none;margin-top:10px;padding:10px 12px;border-radius:12px;background:#fef2f2;border:1px solid #fecaca;color:#b91c1c;font-size:12px;font-weight:700;"></div>

        <div style="display:flex;justify-content:flex-end;gap:10px;margin-top:18px;padding-top:14px;border-top:1px solid #f1f5f9;">
          <button type="button" id="bdsVipCancelBtn" style="padding:10px 18px;border-radius:12px;border:1px solid #cbd5e1;background:#fff;color:#475569;font-size:13px;font-weight:700;cursor:pointer;">Hủy</button>
          <button type="button" id="bdsVipSubmitBtn" class="bds-vip-sheen-soft" style="padding:10px 20px;border-radius:12px;border:none;background:linear-gradient(135deg,#f59e0b,#d97706);color:#fff;font-size:13px;font-weight:800;cursor:pointer;box-shadow:0 4px 14px rgba(217,119,6,0.32);">⭐ Xác nhận nâng cấp</button>
        </div>
      </div>
    `;

    document.body.appendChild(wrap);

    const closeModal = () => wrap.remove();
    wrap.addEventListener('click', (e) => { if (e.target === wrap && !submitting) closeModal(); });
    wrap.querySelector('#bdsVipCloseX').onclick = () => { if (!submitting) closeModal(); };
    wrap.querySelector('#bdsVipCancelBtn').onclick = () => { if (!submitting) closeModal(); };

    const updateUI = () => {
      const p = pricing[selectedDays];
      wrap.querySelectorAll('.bds-vip-dur-btn').forEach(btn => {
        const d = Number(btn.getAttribute('data-days'));
        const active = d === selectedDays;
        btn.style.borderColor = active ? '#d97706' : '#e2e8f0';
        btn.style.background = active ? '#fffbeb' : '#fff';
        btn.classList.toggle('bds-vip-sheen-soft', active);
      });
      const btnP = wrap.querySelector('#bdsVipPayPushes');
      const btnW = wrap.querySelector('#bdsVipPayWallet');
      btnP.style.borderColor = payMode === 'pushes' ? '#4f46e5' : '#e2e8f0';
      btnP.style.background = payMode === 'pushes' ? '#eef2ff' : '#fff';
      btnW.style.borderColor = payMode === 'wallet' ? '#059669' : '#e2e8f0';
      btnW.style.background = payMode === 'wallet' ? '#ecfdf5' : '#fff';

      const sumEl = wrap.querySelector('#bdsVipSummaryBox');
      if (payMode === 'pushes') {
        const enough = userPushes === null || userPushes >= p.pushes;
        sumEl.innerHTML = `Chi phí quy đổi: <strong style="color:#4338ca;">${p.pushes} lượt đẩy</strong> • Hiệu lực <strong>${p.days} ngày</strong> (tự động đưa lên Top 1 nhóm Tin Nổi bật; hết hạn tự về Tin Thường).${!enough ? '<div style="margin-top:4px;color:#b45309;font-weight:700;">⚠️ Số lượt đẩy hiện tại chưa đủ — bạn có thể chuyển sang trừ Ví BĐS.</div>' : ''}`;
      } else {
        const enough = userTotalBal === null || userTotalBal >= p.wallet;
        sumEl.innerHTML = `Chi phí Ví BĐS: <strong style="color:#047857;">${p.wallet.toLocaleString('vi-VN')} đ</strong> (ưu tiên trừ TK Khuyến mãi trước) • Hiệu lực <strong>${p.days} ngày</strong>.${!enough ? '<div style="margin-top:4px;color:#b91c1c;font-weight:700;">⚠️ Số dư Ví chưa đủ — vui lòng nạp thêm tại Hồ sơ cá nhân.</div>' : ''}`;
      }
      wrap.querySelector('#bdsVipErrBox').style.display = 'none';
    };

    wrap.querySelectorAll('.bds-vip-dur-btn').forEach(btn => {
      btn.onclick = () => {
        selectedDays = Number(btn.getAttribute('data-days'));
        updateUI();
      };
    });
    wrap.querySelector('#bdsVipPayPushes').onclick = () => { payMode = 'pushes'; updateUI(); };
    wrap.querySelector('#bdsVipPayWallet').onclick = () => { payMode = 'wallet'; updateUI(); };

    updateUI();

    if (authToken) {
      fetch('/api/subscriptions/my-status', { headers: { 'Authorization': 'Bearer ' + authToken } })
        .then(r => r.ok ? r.json() : null)
        .then(s => {
          if (!s) return;
          userPushes = Number(s.remainingPushes || 0);
          userTotalBal = Number(s.totalBalance !== undefined ? s.totalBalance : ((s.walletBalance || 0) + (s.promoBalance || 0)));
          const pEl = wrap.querySelector('#bdsVipAvailPushes');
          const wEl = wrap.querySelector('#bdsVipAvailWallet');
          if (pEl) pEl.textContent = `Hiện có: ${userPushes} lượt`;
          if (wEl) wEl.textContent = `Số dư: ${userTotalBal.toLocaleString('vi-VN')} đ`;
          if (userPushes < pricing[selectedDays].pushes && userTotalBal >= pricing[selectedDays].wallet) {
            payMode = 'wallet';
          }
          updateUI();
        })
        .catch(() => { });
    }

    wrap.querySelector('#bdsVipSubmitBtn').onclick = async () => {
      if (submitting) return;
      submitting = true;
      const btn = wrap.querySelector('#bdsVipSubmitBtn');
      const errEl = wrap.querySelector('#bdsVipErrBox');
      btn.disabled = true;
      btn.textContent = 'Đang xử lý...';
      errEl.style.display = 'none';

      try {
        const res = await fetch('/api/listings/' + listingId + '/upgrade-vip', {
          method: 'PUT',
          headers: { 'Content-Type': 'application/json', 'Authorization': 'Bearer ' + authToken },
          body: JSON.stringify({ vipTier: 1, days: selectedDays, useWallet: payMode === 'wallet' })
        });
        const data = await res.json().catch(() => ({}));
        if (res.ok) {
          closeModal();
          if (typeof window.showUiToast === 'function') window.showUiToast(data.message || '⭐ Nâng cấp Tin Nổi bật thành công!', 'success');
          if (typeof window.fireCelebrationConfetti === 'function') window.fireCelebrationConfetti('vip');
          onSuccess(data);
        } else {
          errEl.textContent = '⚠️ ' + (data.message || 'Không thể nâng cấp Tin Nổi bật.');
          errEl.style.display = 'block';
          if (data.code === 'OUT_OF_PUSHES' && data.canPayWithWallet) {
            payMode = 'wallet';
            updateUI();
            errEl.textContent = '⚠️ ' + data.message + ' Đã tự động chuyển sang Ví BĐS — bấm Xác nhận lại để thanh toán.';
            errEl.style.display = 'block';
          }
        }
      } catch {
        errEl.textContent = '⚠️ Lỗi kết nối máy chủ khi nâng cấp Tin Nổi bật.';
        errEl.style.display = 'block';
      } finally {
        submitting = false;
        if (document.body.contains(btn)) {
          btn.disabled = false;
          btn.textContent = '⭐ Xác nhận nâng cấp';
        }
      }
    };
  };

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', () => { ensureHelperStyles(); initBackToTopButton(); }, { once: true });
  } else {
    ensureHelperStyles();
    initBackToTopButton();
  }
})();
