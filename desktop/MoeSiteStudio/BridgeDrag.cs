namespace MoeSiteStudio;

/// <summary>
/// 注入到预览网页的「直接拖拽 / 缩放」脚本（仅编辑器预览生效，导出产物不包含它）：
/// - 直接按住页面里的组件拖动即可调整上下顺序（跟随光标的组件副本 + 蓝色插入线 + 靠近窗口边缘自动滚动）
/// - 悬停 / 选中组件时显示缩放手柄：左右边调整最大宽度、底边调整最小高度、右下角同时调整宽高
/// 通过 window.__wbDrag（Bridge.Js 暴露）与宿主通信：moveblock / resizeblock。
/// </summary>
public static class BridgeDrag
{
    public const string Js = """
(function () {
  if (window.__wbDragBridge) return;
  window.__wbDragBridge = true;

  function send(obj) {
    try { var h = window.__wbDrag; if (h && h.send) h.send(obj); } catch (e) {}
  }
  function flush() {
    try { var h = window.__wbDrag; if (h && h.flush) h.flush(); } catch (e) {}
  }
  function highlight(id) {
    try { var h = window.__wbDrag; if (h && h.highlight) h.highlight(id); } catch (e) {}
  }
  function sectionOf(el) {
    try { return el && el.closest ? el.closest('section.block[data-block-id]') : null; } catch (e) { return null; }
  }
  function clamp(v, a, b) { return Math.max(a, Math.min(b, v)); }

  var CSS =
    'body.wb-dragging,body.wb-dragging *{user-select:none !important;-webkit-user-select:none !important;}' +
    'body.wb-dragging{cursor:grabbing !important;}' +
    'section.block.wb-drag-source{opacity:.32 !important;outline:2px dashed #3dbbd9 !important;outline-offset:8px;}' +
    '#__wb-overlay{position:fixed;left:0;top:0;width:0;height:0;z-index:2147483000;pointer-events:none;}' +
    '.wb-handle{position:fixed;pointer-events:auto;touch-action:none;z-index:2147483000;box-sizing:border-box;}' +
    '.wb-handle.wb-e,.wb-handle.wb-w{width:10px;height:48px;border-radius:6px;background:#1c98b8;border:2px solid #fff;box-shadow:0 2px 10px rgba(20,40,60,.32);cursor:ew-resize;transform:translate(-50%,-50%);}' +
    '.wb-handle.wb-s{width:48px;height:10px;border-radius:6px;background:#1c98b8;border:2px solid #fff;box-shadow:0 2px 10px rgba(20,40,60,.32);cursor:ns-resize;transform:translate(-50%,-50%);}' +
    '.wb-handle.wb-se{width:16px;height:16px;border-radius:5px;background:linear-gradient(135deg,#35b7d8,#6b90f8);border:2px solid #fff;box-shadow:0 2px 10px rgba(20,40,60,.34);cursor:nwse-resize;transform:translate(-50%,-50%);}' +
    '.wb-handle:hover{filter:brightness(1.12);}' +
    '.wb-ghost{position:fixed !important;z-index:2147482000 !important;pointer-events:none !important;opacity:.88 !important;margin:0 !important;max-width:none !important;min-height:0 !important;box-shadow:0 22px 56px rgba(20,40,60,.32) !important;border-radius:10px !important;overflow:hidden !important;transform:rotate(-.6deg);}' +
    '.wb-badge{position:fixed;pointer-events:none;z-index:2147483000;background:rgba(22,52,66,.88);color:#fff;font:600 11px/1.2 "Microsoft YaHei UI","Segoe UI",sans-serif;padding:3px 9px;border-radius:999px;box-shadow:0 2px 8px rgba(20,40,60,.24);white-space:nowrap;}' +
    '.wb-size-tip{position:fixed;pointer-events:none;z-index:2147483001;background:#1c98b8;color:#fff;font:600 11px/1.2 "Microsoft YaHei UI","Segoe UI",sans-serif;padding:4px 10px;border-radius:999px;box-shadow:0 3px 12px rgba(20,40,60,.3);white-space:nowrap;}' +
    '.wb-dropline{position:fixed;pointer-events:none;z-index:2147482500;height:4px;border-radius:2px;background:linear-gradient(90deg,#35b7d8,#6b90f8);box-shadow:0 0 0 2px rgba(255,255,255,.9),0 4px 14px rgba(20,40,60,.3);}';

  function ensureStyle() {
    try {
      if (document.getElementById('__wb-drag-style')) return;
      var root = document.head || document.documentElement;
      if (!root) return;
      var st = document.createElement('style');
      st.id = '__wb-drag-style';
      st.textContent = CSS;
      root.appendChild(st);
    } catch (e) {}
  }
  ensureStyle();
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', ensureStyle);

  var overlay = null, handles = {}, badge = null, tip = null, dropLine = null;

  function ensureOverlay() {
    if (overlay || !document.body) return overlay;
    overlay = document.createElement('div');
    overlay.id = '__wb-overlay';
    ['e', 'w', 's', 'se'].forEach(function (k) {
      var d = document.createElement('div');
      d.className = 'wb-handle wb-' + k;
      d.setAttribute('data-wb-handle', k);
      d.style.display = 'none';
      d.addEventListener('pointerdown', function (ev) { startResize(ev, k, d); }, true);
      overlay.appendChild(d);
      handles[k] = d;
    });
    badge = document.createElement('div');
    badge.className = 'wb-badge';
    badge.textContent = window.__wbEn ? '⠿ Drag to move' : '⠿ 拖动移动';
    badge.style.display = 'none';
    overlay.appendChild(badge);
    tip = document.createElement('div');
    tip.className = 'wb-size-tip';
    tip.style.display = 'none';
    overlay.appendChild(tip);
    dropLine = document.createElement('div');
    dropLine.className = 'wb-dropline';
    dropLine.style.display = 'none';
    overlay.appendChild(dropLine);
    document.body.appendChild(overlay);
    return overlay;
  }

  var hoverSec = null, activeSec = null, resizing = null, moving = null, press = null;
  var rafPending = false;

  function setHandlesVisible(v) {
    var d = v ? '' : 'none';
    for (var k in handles) if (handles[k]) handles[k].style.display = d;
    if (badge) badge.style.display = d;
  }
  function resizeTargetOf(sec) {
    if (!sec) return null;
    if (sec.getAttribute('data-block-type') === 'button') {
      var b = null;
      try { b = sec.querySelector('.btn'); } catch (e) {}
      if (b) return b;
    }
    return sec;
  }
  function placeHandles(sec) {
    if (!ensureOverlay() || !sec) return;
    var target = resizeTargetOf(sec) || sec;
    var r = target.getBoundingClientRect();
    if (r.bottom < -30 || r.top > window.innerHeight + 30) { setHandlesVisible(false); return; }
    activeSec = sec;
    setHandlesVisible(true);
    var mx = r.left + r.width / 2, my = r.top + r.height / 2;
    handles.e.style.left = r.right + 'px'; handles.e.style.top = my + 'px';
    handles.w.style.left = r.left + 'px'; handles.w.style.top = my + 'px';
    handles.s.style.left = mx + 'px'; handles.s.style.top = r.bottom + 'px';
    handles.se.style.left = r.right + 'px'; handles.se.style.top = r.bottom + 'px';
    var forId = sec.getAttribute('data-block-id') || '';
    for (var hk in handles) if (handles[hk]) handles[hk].setAttribute('data-for', forId);
    badge.style.left = Math.max(6, r.left + 8) + 'px';
    badge.style.top = Math.max(6, r.top + 8) + 'px';
  }
  function scheduleHandles() {
    if (rafPending) return;
    rafPending = true;
    window.requestAnimationFrame(function () {
      rafPending = false;
      if (resizing || moving) return;
      var sel = null;
      try { sel = document.querySelector('section.block.wb-selected'); } catch (e) {}
      var target = hoverSec || sel;
      if (!target || !document.body || !document.body.contains(target)) { setHandlesVisible(false); return; }
      placeHandles(target);
    });
  }
  function showSizeTip(w, h, x, y) {
    if (!tip) return;
    tip.textContent = window.__wbEn ? ('W ' + Math.round(w) + 'px · H ' + Math.round(h) + 'px') : ('宽 ' + Math.round(w) + 'px · 高 ' + Math.round(h) + 'px');
    tip.style.display = '';
    tip.style.left = clamp(x + 16, 8, window.innerWidth - 160) + 'px';
    tip.style.top = clamp(y + 18, 8, window.innerHeight - 36) + 'px';
  }
  document.addEventListener('pointermove', function (ev) {
    if (resizing || moving) return;
    if (ev.pointerType === 'touch') return;
    if (ev.target && ev.target.closest && ev.target.closest('.wb-handle')) return;
    var s = sectionOf(ev.target);
    if (s !== hoverSec) { hoverSec = s; scheduleHandles(); }
    else if (s) scheduleHandles();
  }, true);
  // 注意：本脚本在「文档创建瞬间」执行，此时 document.documentElement 可能还是 null，
  // 必须判空并推迟到 DOMContentLoaded，否则后续监听器（拖动 / 缩放）都不会注册。
  function onDocLeave() { hoverSec = null; scheduleHandles(); }
  if (document.documentElement) {
    document.documentElement.addEventListener('mouseleave', onDocLeave);
  } else {
    document.addEventListener('DOMContentLoaded', function () {
      try { document.documentElement.addEventListener('mouseleave', onDocLeave); } catch (e) {}
    });
  }
  window.addEventListener('scroll', scheduleHandles, true);
  window.addEventListener('resize', scheduleHandles);
  document.addEventListener('click', function () { window.setTimeout(scheduleHandles, 0); }, true);
  document.addEventListener('keydown', function (ev) { if (ev.key === 'Escape') cancelAll(); }, true);

  function suppressNextClick() {
    window.__wbSuppressClick = true;
    window.setTimeout(function () { window.__wbSuppressClick = false; }, 380);
  }

  function contentWidth(sec) {
    try {
      var p = sec.parentElement;
      if (!p) return sec.getBoundingClientRect().width;
      var cs = window.getComputedStyle(p);
      var w = p.clientWidth - (parseFloat(cs.paddingLeft) || 0) - (parseFloat(cs.paddingRight) || 0);
      return w > 80 ? w : sec.getBoundingClientRect().width;
    } catch (e) { return sec.getBoundingClientRect().width; }
  }

  // ---------- 拖动缩放手柄（宽度 → boxMaxWidth，高度 → boxMinHeight） ----------
  function startResize(ev, mode, handleEl) {
    if (ev.button !== undefined && ev.button !== 0) return;
    ev.preventDefault();
    ev.stopPropagation();
    var forId = handleEl && handleEl.getAttribute ? handleEl.getAttribute('data-for') : '';
    var sec = null;
    if (forId) {
      try { sec = document.querySelector('section.block[data-block-id="' + forId.replace(/"/g, '') + '"]'); } catch (e) {}
    }
    if (!sec) sec = activeSec;
    if (!sec) { ensureOverlay(); try { sec = document.querySelector('section.block.wb-selected'); } catch (e) {} }
    if (!sec) return;
    flush();
    if (ev.isTrusted !== false) { try { handleEl.setPointerCapture(ev.pointerId); } catch (e) {} }
    var target = resizeTargetOf(sec) || sec;
    var isButton = sec.getAttribute('data-block-type') === 'button' && target !== sec;
    var r = target.getBoundingClientRect();
    var id = sec.getAttribute('data-block-id') || '';
    var natural = 24;
    if (!isButton) {
      var oldMin = sec.style.minHeight;
      sec.style.minHeight = '';
      natural = Math.max(40, Math.round(sec.getBoundingClientRect().height));
      sec.style.minHeight = oldMin;
    }
    resizing = {
      id: id, mode: mode, handleEl: handleEl, section: sec, target: target, isButton: isButton,
      startX: ev.clientX, startY: ev.clientY, startW: r.width, startH: r.height,
      naturalH: natural, containerW: Math.max(200, contentWidth(sec)),
      curMax: undefined, curMin: undefined, curW: Math.round(r.width), curH: Math.round(r.height)
    };
    hoverSec = sec;
    highlight(id);
    send({ type: 'select', id: id });
    suppressNextClick();
    showSizeTip(r.width, r.height, ev.clientX, ev.clientY);
    window.addEventListener('pointermove', onResizeMove, true);
    window.addEventListener('pointerup', finishResize, true);
    window.addEventListener('pointercancel', finishResize, true);
  }

  function onResizeMove(ev) {
    if (!resizing) return;
    // 防止鼠标在窗口外松开 / 指针捕获丢失后仍处于缩放状态
    if (ev.pointerType === 'mouse' && ev.buttons === 0) { finishResize(ev); return; }
    ev.preventDefault();
    var st = resizing;
    var dx = ev.clientX - st.startX;
    var dy = ev.clientY - st.startY;
    var sec = st.section;
    if (st.isButton) {
      // 按钮区块：直接调整按钮本身的宽高（不改变外围 section 的框）
      var bw = st.startW, bh = st.startH;
      if (st.mode === 'e' || st.mode === 'se') { bw = st.startW + dx; }
      else if (st.mode === 'w') { bw = st.startW - dx; }
      if (st.mode === 'e' || st.mode === 'w' || st.mode === 'se') {
        bw = Math.round(clamp(bw, 60, st.containerW));
        st.target.style.width = bw + 'px';
        st.curMax = bw;
      }
      if (st.mode === 's' || st.mode === 'se') {
        bh = Math.round(clamp(st.startH + dy, 24, 300));
        st.target.style.height = bh + 'px';
        st.curMin = bh;
      }
      var br = st.target.getBoundingClientRect();
      st.curW = Math.round(br.width);
      st.curH = Math.round(br.height);
      placeHandles(sec);
      showSizeTip(st.curW, st.curH, ev.clientX, ev.clientY);
      return;
    }
    var w = st.startW, h = st.startH;
    var widthChanged = false, heightChanged = false;
    if (st.mode === 'e') { w = st.startW + dx * 2; widthChanged = true; }
    else if (st.mode === 'w') { w = st.startW - dx * 2; widthChanged = true; }
    else if (st.mode === 's') { h = st.startH + dy; heightChanged = true; }
    else if (st.mode === 'se') { w = st.startW + dx * 2; h = st.startH + dy; widthChanged = true; heightChanged = true; }
    if (widthChanged) {
      w = Math.round(clamp(w, 200, st.containerW));
      if (w >= st.containerW - 4) {
        sec.style.maxWidth = ''; sec.style.width = ''; sec.style.marginLeft = ''; sec.style.marginRight = '';
        st.curMax = 0;
      } else {
        sec.style.width = '100%'; sec.style.maxWidth = w + 'px'; sec.style.marginLeft = 'auto'; sec.style.marginRight = 'auto';
        st.curMax = w;
      }
    }
    if (heightChanged) {
      h = Math.round(clamp(h, st.naturalH, 1200));
      if (h <= st.naturalH + 1) { sec.style.minHeight = ''; st.curMin = 0; }
      else { sec.style.minHeight = h + 'px'; st.curMin = h; }
    }
    var nr = sec.getBoundingClientRect();
    st.curW = Math.round(nr.width);
    st.curH = Math.round(nr.height);
    placeHandles(sec);
    showSizeTip(st.curW, st.curH, ev.clientX, ev.clientY);
  }

  function finishResize(ev) {
    if (!resizing) return;
    var st = resizing;
    resizing = null;
    window.removeEventListener('pointermove', onResizeMove, true);
    window.removeEventListener('pointerup', finishResize, true);
    window.removeEventListener('pointercancel', finishResize, true);
    try { if (st.handleEl && st.handleEl.releasePointerCapture) st.handleEl.releasePointerCapture(ev.pointerId); } catch (e) {}
    if (tip) tip.style.display = 'none';
    suppressNextClick();
    var any = false;
    var payload = { type: 'resizeblock', id: st.id };
    if (st.curMax !== undefined) { payload.maxWidth = st.curMax; any = true; }
    if (st.curMin !== undefined) { payload.minHeight = st.curMin; any = true; }
    if (any && !(ev && ev.type === 'pointercancel')) send(payload);
    scheduleHandles();
  }

  // ---------- 直接拖动组件排序 ----------
  document.addEventListener('pointerdown', function (ev) {
    if (resizing || moving) return;
    if (ev.button !== undefined && ev.button !== 0) return;
    if (ev.pointerType === 'touch' && ev.isPrimary === false) return;
    var t = ev.target;
    if (t && t.closest && t.closest('.wb-handle, #__wb-overlay, [contenteditable="true"]')) return;
    var sec = sectionOf(t);
    if (!sec) return;
    press = { id: sec.getAttribute('data-block-id') || '', x: ev.clientX, y: ev.clientY, section: sec, free: sec.getAttribute('data-free') === '1' };
  }, true);
  window.addEventListener('pointermove', onPressMove, true);
  window.addEventListener('pointerup', onPressUp, true);
  window.addEventListener('pointercancel', onPressUp, true);

  function onPressMove(ev) {
    if (resizing) return;
    // 鼠标已经松开（例如在窗口外松手）时退出拖动 / 待拖动状态
    if (ev.pointerType === 'mouse' && ev.buttons === 0) {
      if (moving) { onPressUp(ev); return; }
      press = null;
      return;
    }
    if (moving) { moveDrag(ev); return; }
    if (!press) return;
    var dx = ev.clientX - press.x, dy = ev.clientY - press.y;
    if (Math.abs(dx) < 6 && Math.abs(dy) < 6) return;
    startMove(ev);
  }

  function startMove(ev) {
    var pr = press;
    press = null;
    if (!pr || !pr.section || !document.body.contains(pr.section)) return;
    ensureOverlay();
    var sec = pr.section;
    flush();
    if (pr.free) {
      // 「不对齐」自由位置模式：直接移动组件本身（transform translate），不影响其它组件排版
      var baseX = 0, baseY = 0;
      var tf = sec.style.transform || '';
      var tm = /translate\(\s*(-?\d+(?:\.\d+)?)px\s*,\s*(-?\d+(?:\.\d+)?)px\s*\)/.exec(tf);
      if (tm) { baseX = parseFloat(tm[1]) || 0; baseY = parseFloat(tm[2]) || 0; }
      hoverSec = sec;
      setHandlesVisible(false);
      if (tip) tip.style.display = 'none';
      document.body.classList.add('wb-dragging');
      sec.classList.add('wb-free-moving');
      moving = {
        free: true, id: pr.id, section: sec, ghost: null,
        startX: ev.clientX, startY: ev.clientY, baseX: baseX, baseY: baseY, x: Math.round(baseX), y: Math.round(baseY),
        lastX: ev.clientX, lastY: ev.clientY, targetIndex: -1, scrollDir: 0, raf: 0
      };
      highlight(pr.id);
      send({ type: 'select', id: pr.id });
      suppressNextClick();
      moveDrag(ev);
      return;
    }
    var rect = sec.getBoundingClientRect();
    var ghost = sec.cloneNode(true);
    ghost.classList.remove('wb-selected', 'wb-drag-source');
    ghost.classList.add('wb-ghost');
    ghost.removeAttribute('data-block-id');
    ghost.style.left = rect.left + 'px';
    ghost.style.top = rect.top + 'px';
    ghost.style.width = rect.width + 'px';
    ghost.style.height = rect.height + 'px';
    if (overlay) overlay.appendChild(ghost);
    else { ghost.style.position = 'fixed'; ghost.style.zIndex = '2147482000'; document.body.appendChild(ghost); }
    sec.classList.add('wb-drag-source');
    hoverSec = sec;
    setHandlesVisible(false);
    if (tip) tip.style.display = 'none';
    moving = {
      id: pr.id, section: sec, ghost: ghost,
      offsetX: pr.x - rect.left, offsetY: pr.y - rect.top,
      containerLeft: rect.left, containerWidth: rect.width,
      lastX: ev.clientX, lastY: ev.clientY, targetIndex: -1, scrollDir: 0, raf: 0
    };
    document.body.classList.add('wb-dragging');
    highlight(pr.id);
    send({ type: 'select', id: pr.id });
    suppressNextClick();
    moveDrag(ev);
    moving.raf = window.requestAnimationFrame(autoScrollStep);
  }

  function moveDrag(ev) {
    if (!moving) return;
    if (ev.preventDefault) ev.preventDefault();
    if (moving.free) {
      moving.lastX = ev.clientX;
      moving.lastY = ev.clientY;
      moving.x = Math.round(clamp(moving.baseX + (ev.clientX - moving.startX), -2000, 2000));
      moving.y = Math.round(clamp(moving.baseY + (ev.clientY - moving.startY), -2000, 2000));
      var fs = moving.section.style;
      fs.transform = 'translate(' + moving.x + 'px,' + moving.y + 'px)';
      fs.position = 'relative';
      fs.zIndex = '2';
      if (tip) {
        tip.textContent = (window.__wbEnglish ? 'X ' : 'X ') + moving.x + 'px · Y ' + moving.y + 'px';
        tip.style.display = '';
        tip.style.left = clamp(ev.clientX + 16, 8, window.innerWidth - 160) + 'px';
        tip.style.top = clamp(ev.clientY + 18, 8, window.innerHeight - 36) + 'px';
      }
      return;
    }
    moving.lastX = ev.clientX;
    moving.lastY = ev.clientY;
    moving.ghost.style.left = (ev.clientX - moving.offsetX) + 'px';
    moving.ghost.style.top = (ev.clientY - moving.offsetY) + 'px';
    var edge = 70;
    moving.scrollDir = ev.clientY < edge ? -1 : (ev.clientY > window.innerHeight - edge ? 1 : 0);
    updateDropTarget(ev.clientY);
  }

  function autoScrollStep() {
    if (!moving) return;
    if (moving.scrollDir !== 0) {
      window.scrollBy(0, moving.scrollDir * 14);
      moving.ghost.style.left = (moving.lastX - moving.offsetX) + 'px';
      moving.ghost.style.top = (moving.lastY - moving.offsetY) + 'px';
      updateDropTarget(moving.lastY);
    }
    moving.raf = window.requestAnimationFrame(autoScrollStep);
  }

  function updateDropTarget(y) {
    if (!moving || !dropLine) return;
    var secs = [];
    try { secs = Array.prototype.slice.call(document.querySelectorAll('section.block[data-block-id]')); } catch (e) {}
    var remain = secs.filter(function (s) { return s !== moving.section; });
    var idx = 0;
    for (var i = 0; i < remain.length; i++) {
      var r = remain[i].getBoundingClientRect();
      if (y > r.top + r.height / 2) idx = i + 1;
    }
    moving.targetIndex = idx;
    var lineY;
    if (remain.length === 0) lineY = y;
    else if (idx <= 0) lineY = remain[0].getBoundingClientRect().top - 8;
    else if (idx >= remain.length) lineY = remain[remain.length - 1].getBoundingClientRect().bottom + 8;
    else {
      var a = remain[idx - 1].getBoundingClientRect();
      var b = remain[idx].getBoundingClientRect();
      lineY = (a.bottom + b.top) / 2;
    }
    lineY = clamp(lineY, 6, window.innerHeight - 6);
    dropLine.style.display = '';
    dropLine.style.left = moving.containerLeft + 'px';
    dropLine.style.width = moving.containerWidth + 'px';
    dropLine.style.top = (lineY - 2) + 'px';
  }

  function onPressUp(ev) {
    if (resizing) return;
    if (moving) {
      var mv = moving;
      moving = null;
      if (mv.raf) window.cancelAnimationFrame(mv.raf);
      if (mv.free) {
        document.body.classList.remove('wb-dragging');
        try { mv.section.classList.remove('wb-free-moving'); } catch (e) {}
        if (tip) tip.style.display = 'none';
        suppressNextClick();
        if (!(ev && ev.type === 'pointercancel')) send({ type: 'freeblock', id: mv.id, x: mv.x, y: mv.y });
        else { mv.section.style.transform = 'translate(' + mv.baseX + 'px,' + mv.baseY + 'px)'; }
        highlight(mv.id);
        scheduleHandles();
        return;
      }
      try {
        var g = mv.ghost;
        if (g && g.parentNode) g.parentNode.removeChild(g);
      } catch (e) {}
      try { mv.section.classList.remove('wb-drag-source'); } catch (e) {}
      document.body.classList.remove('wb-dragging');
      if (dropLine) dropLine.style.display = 'none';
      suppressNextClick();
      if (!(ev && ev.type === 'pointercancel') && mv.targetIndex >= 0) {
        send({ type: 'moveblock', id: mv.id, index: mv.targetIndex });
      }
      highlight(mv.id);
      scheduleHandles();
      return;
    }
    press = null;
  }

  function cancelAll() {
    press = null;
    if (resizing) finishResize({ type: 'pointercancel' });
    if (moving) onPressUp({ type: 'pointercancel' });
  }

})();
""";
}
