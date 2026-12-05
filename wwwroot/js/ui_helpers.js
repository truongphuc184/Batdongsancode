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
      .bds-ios-sheet-anim { animation: bdsSlideUpSheet 0.24s cubic-bezier(0.22, 1, 0.36, 1) forwards; }
      .bds-fade-in { animation: bdsFadeIn 0.2s ease-out forwards; }
      .bds-call-ripple { animation: bdsCallRipple 1.8s cubic-bezier(0.2, 0.6, 0.4, 1) infinite; }
      .bds-ios-btn-active { background: #ffffff !important; color: #111827 !important; }
    `;
    document.head.appendChild(style);
  }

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
      try { activeAudioCtx.close(); } catch {}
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
    } catch {}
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
      } catch {}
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
            ${['1','2','3','4','5','6','7','8','9','*','0','#'].map(k => `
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
          try { navigator.clipboard.writeText(phone); } catch {}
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
})();
