namespace MoeSiteStudio;

/// <summary>
/// 注入到预览网页里的「编辑桥」脚本（只在 .NET 编辑器的 WebView2 预览中生效，导出产物不包含它）。
/// 负责：单击选中区块 / 单击文字直接内联编辑 / 双击通知打开顶部标签页详细设置。
/// 通过 window.chrome.webview.postMessage 与 .NET 宿主通信。
/// </summary>
public static class Bridge
{
    public const string Js = """
(function () {
  if (window.__wbBridge) return;
  window.__wbBridge = true;

  // 该脚本在「文档创建瞬间」执行：此时 document.documentElement 可能还是 null，
  // 且 window.chrome.webview 也需要延迟获取，所以这里全部做容错处理，
  // 绝不能因为早期 DOM / 宿主对象未就绪而中断，否则后面的监听器都会注册失败。
  var api = null;
  function send(obj) {
    try {
      if (!api) api = window.chrome && window.chrome.webview;
      if (api && api.postMessage) api.postMessage(JSON.stringify(obj));
    } catch (e) {}
  }

  var CSS =
    'section.block{transition:outline-color .12s ease;border-radius:10px;cursor:pointer;}' +
    'section.block:hover{outline:2px dashed rgba(61,187,217,.8);outline-offset:8px;}' +
    'section.block.wb-selected{outline:2px solid #1c98b8;outline-offset:10px;}' +
    'section.block[data-block-type="button"]:hover,section.block[data-block-type="button"].wb-selected{outline:none !important;}' +
    'section.block[data-block-type="button"]:hover .btn{outline:2px dashed rgba(61,187,217,.8);outline-offset:8px;}' +
    'section.block[data-block-type="button"].wb-selected .btn{outline:2px solid #1c98b8;outline-offset:9px;}' +
    'section.block[data-block-type="effect"].effect-fixed{min-height:42px;display:flex;align-items:center;justify-content:center;}' +
    'section.block[data-block-type="effect"].effect-fixed::before{content:"✨ 特效";font-size:12px;font-weight:700;color:rgba(61,187,217,.75);letter-spacing:.05em;}' +
    '[contenteditable="true"]{outline:2px solid #3dbbd9;outline-offset:5px;cursor:text;}' +
    'a{-webkit-user-drag:none;}' +
    '.wb-addghost{position:fixed;pointer-events:none;z-index:2147483002;background:linear-gradient(135deg,#35b7d8,#6b90f8);color:#fff;font:700 12px/1.2 "Microsoft YaHei UI","Segoe UI",sans-serif;padding:7px 13px;border-radius:999px;box-shadow:0 10px 28px rgba(20,40,60,.35);opacity:0;transform:translateY(6px) scale(.86);transition:opacity .16s ease,transform .18s cubic-bezier(.2,.8,.2,1);white-space:nowrap;}' +
    '.wb-addghost.wb-show{opacity:1;transform:translateY(0) scale(1);animation:wbAddPulse 1.1s ease-in-out infinite;}' +
    '@keyframes wbAddPulse{0%,100%{box-shadow:0 10px 28px rgba(20,40,60,.35),0 0 0 0 rgba(61,187,217,.35);}50%{box-shadow:0 12px 32px rgba(20,40,60,.4),0 0 0 8px rgba(61,187,217,0);}}' +
    '.wb-addline{position:fixed;pointer-events:none;z-index:2147482999;height:4px;border-radius:2px;background:linear-gradient(90deg,#35b7d8,#6b90f8);box-shadow:0 0 0 2px rgba(255,255,255,.85);opacity:0;transition:opacity .16s ease;}' +
    '.wb-addline.wb-show{opacity:1;animation:wbAddLine 1s ease-in-out infinite;}' +
    '@keyframes wbAddLine{0%,100%{transform:scaleX(.96);}50%{transform:scaleX(1);}}' +
    '.wb-added{animation:wbAddedPop .5s cubic-bezier(.2,.8,.2,1) both;}' +
    '@keyframes wbAddedPop{0%{opacity:0;transform:translateY(18px) scale(.94);}55%{opacity:1;transform:translateY(-3px) scale(1.015);}100%{opacity:1;transform:none;}}';
  function ensureStyle() {
    try {
      if (document.getElementById('__wb-style')) return;
      var root = document.head || document.documentElement;
      if (!root) return;
      var style = document.createElement('style');
      style.id = '__wb-style';
      style.textContent = CSS;
      root.appendChild(style);
    } catch (e) {}
  }
  ensureStyle();
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', ensureStyle);

  var map = [
    ['.heading', 'text'], ['.paragraph', 'text'], ['.btn-label', 'label'],
    ['.card-title', 'title'], ['.card-text', 'text'], ['.card-link-label', 'linkLabel'],
    ['.image-caption', 'caption']
  ];
  var editing = null;
  var selectedId = null;

  function sectionOf(el) {
    try { return el && el.closest ? el.closest('section.block[data-block-id]') : null; } catch (e) { return null; }
  }
  function textOf(el) {
    if (!el || !el.closest) return null;
    for (var i = 0; i < map.length; i++) {
      var t = el.closest(map[i][0]);
      if (t && sectionOf(t)) return { el: t, prop: map[i][1] };
    }
    return null;
  }
  function val(el) { return (el.innerText || '').replace(/\u00a0/g, ' ').replace(/\n+$/, ''); }
  function flush(commit) {
    if (!editing) return;
    var cur = editing;
    editing = null;
    if (cur.timer) { clearTimeout(cur.timer); cur.timer = null; }
    try { cur.el.removeAttribute('contenteditable'); } catch (e) {}
    send({ type: commit ? 'text' : 'text-cancel', id: cur.id, prop: cur.prop, value: commit ? val(cur.el) : '', done: true });
  }
  function highlight(id) {
    selectedId = id || null;
    var olds = document.querySelectorAll('section.block.wb-selected');
    for (var i = 0; i < olds.length; i++) olds[i].classList.remove('wb-selected');
    if (!id) return;
    var secs = document.querySelectorAll('section.block[data-block-id]');
    for (var j = 0; j < secs.length; j++) {
      if (secs[j].getAttribute('data-block-id') === id) secs[j].classList.add('wb-selected');
    }
  }

  window.__wbSelect = function (id) { flush(true); highlight(id || null); };
  window.__wbScrollY = function () { return window.scrollY || 0; };
  // 供预览拖拽 / 缩放脚本（BridgeDrag.Js）复用的最小接口
  window.__wbDrag = {
    send: send,
    flush: function () { flush(true); },
    highlight: highlight,
    sectionOf: sectionOf
  };

  // 拖拽添加组件时的浮层动画：跟随指针的气泡 + 页面末尾的插入线
  var dragGhost = null, dragLine = null, dragActive = false, dragLastY = 0, dragRaf = 0;
  function ensureDragUi() {
    if (!document.body) return;
    if (!dragGhost) {
      dragGhost = document.createElement('div');
      dragGhost.className = 'wb-addghost';
      dragGhost.textContent = window.__wbEn ? '＋ Drop to add block' : '＋ 松手添加组件';
      document.body.appendChild(dragGhost);
    }
    if (!dragLine) {
      dragLine = document.createElement('div');
      dragLine.className = 'wb-addline';
      document.body.appendChild(dragLine);
    }
  }
  function updateAddLine() {
    try {
      if (!dragLine) return;
      var left = 24, width = Math.max(120, window.innerWidth - 48), top = window.innerHeight - 80;
      var container = document.querySelector('main .container') || document.querySelector('main');
      if (container) {
        var cr = container.getBoundingClientRect();
        left = Math.max(8, cr.left);
        width = Math.max(120, Math.min(cr.width, window.innerWidth - 16));
      }
      var secs = document.querySelectorAll('section.block[data-block-id]');
      if (secs.length > 0) top = secs[secs.length - 1].getBoundingClientRect().bottom + 10;
      top = Math.max(16, Math.min(window.innerHeight - 16, top));
      dragLine.style.left = left + 'px';
      dragLine.style.width = width + 'px';
      dragLine.style.top = top + 'px';
    } catch (e) {}
  }
  function dragAutoScroll() {
    if (!dragActive) return;
    var edge = 70;
    if (dragLastY < edge) window.scrollBy(0, -12);
    else if (dragLastY > window.innerHeight - edge) window.scrollBy(0, 12);
    updateAddLine();
    dragRaf = window.requestAnimationFrame(dragAutoScroll);
  }
  function showAddDrag(x, y) {
    ensureDragUi();
    if (!dragGhost) return;
    dragLastY = y;
    dragGhost.style.left = Math.max(8, Math.min(window.innerWidth - 170, x + 18)) + 'px';
    dragGhost.style.top = Math.max(8, Math.min(window.innerHeight - 46, y + 20)) + 'px';
    if (!dragActive) {
      dragActive = true;
      dragGhost.classList.add('wb-show');
      if (dragLine) dragLine.classList.add('wb-show');
      dragRaf = window.requestAnimationFrame(dragAutoScroll);
    }
    updateAddLine();
  }
  function hideAddDrag() {
    dragActive = false;
    if (dragRaf) { try { window.cancelAnimationFrame(dragRaf); } catch (e) {} dragRaf = 0; }
    if (dragGhost) dragGhost.classList.remove('wb-show');
    if (dragLine) dragLine.classList.remove('wb-show');
  }

  // 新添加的区块入场动画（宿主在 URL 里带 &added=区块ID）
  function setupAddedBlock() {
    try {
      var params = new URLSearchParams(window.location.search);
      var added = params.get('added');
      if (!added) return;
      var secs = document.querySelectorAll('section.block[data-block-id]');
      for (var i = 0; i < secs.length; i++) {
        if (secs[i].getAttribute('data-block-id') === added) {
          secs[i].classList.add('wb-added');
          highlight(added);
          try {
            var r = secs[i].getBoundingClientRect();
            if (r.bottom > window.innerHeight || r.top < 0) secs[i].scrollIntoView({ block: 'nearest', behavior: 'smooth' });
          } catch (e) {}
          break;
        }
      }
      params.delete('added');
      var qs = params.toString();
      try { history.replaceState(null, '', window.location.pathname + (qs ? '?' + qs : '') + window.location.hash); } catch (e) {}
    } catch (e) {}
  }
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', setupAddedBlock);
  else setupAddedBlock();

  // 从组件库直接拖到预览页面上：宿主在 DataObject 里放了一份 text/plain 标记「moesite-add:<区块类型>」
  function hasPlainText(types) {
    if (!types) return false;
    for (var i = 0; i < types.length; i++) {
      if (types[i] === 'text/plain' || types[i] === 'Text') return true;
    }
    return false;
  }
  document.addEventListener('dragover', function (ev) {
    try {
      if (hasPlainText(ev.dataTransfer && ev.dataTransfer.types)) {
        ev.preventDefault();
        if (ev.dataTransfer) ev.dataTransfer.dropEffect = 'copy';
        showAddDrag(ev.clientX, ev.clientY);
      }
    } catch (e) {}
  }, true);
  document.addEventListener('dragleave', function (ev) {
    try { if (!ev.relatedTarget) hideAddDrag(); } catch (e) {}
  }, true);
  document.addEventListener('drop', function (ev) {
    try {
      hideAddDrag();
      var raw = (ev.dataTransfer && ev.dataTransfer.getData('text/plain')) || '';
      if (raw.indexOf('moesite-add:') === 0) {
        ev.preventDefault();
        ev.stopPropagation();
        send({ type: 'addblock', value: raw.substring(12) });
      }
    } catch (e) {}
  }, true);

  document.addEventListener('click', function (ev) {
    // 预览拖拽 / 缩放刚结束：吞掉这次 click，避免误触发选中或进入文字编辑
    if (window.__wbSuppressClick) {
      window.__wbSuppressClick = false;
      ev.preventDefault();
      ev.stopPropagation();
      return;
    }
    if (ev.target && ev.target.closest && ev.target.closest('.wb-handle, .wb-ghost, .wb-badge, .wb-size-tip, #__wb-overlay')) return;
    var a = ev.target && ev.target.closest ? ev.target.closest('a') : null;
    if (a) ev.preventDefault();
    var sec = sectionOf(ev.target);
    if (!sec) { flush(true); highlight(null); send({ type: 'select', id: '' }); return; }
    var id = sec.getAttribute('data-block-id') || '';
    var t = textOf(ev.target);
    if (t) {
      if (editing && editing.el === t.el) { return; }
      flush(true);
      highlight(id);
      send({ type: 'select', id: id });
      editing = { el: t.el, prop: t.prop, id: id, timer: null };
      t.el.setAttribute('contenteditable', 'true');
      try { t.el.focus(); } catch (e) {}
      ev.preventDefault();
      return;
    }
    flush(true);
    highlight(id);
    send({ type: 'select', id: id });
  }, true);

  document.addEventListener('dblclick', function (ev) {
    if (window.__wbSuppressClick) {
      window.__wbSuppressClick = false;
      ev.preventDefault();
      ev.stopPropagation();
      return;
    }
    if (ev.target && ev.target.closest && ev.target.closest('.wb-handle, .wb-ghost, .wb-badge, .wb-size-tip, #__wb-overlay')) return;
    var sec = sectionOf(ev.target);
    if (!sec) return;
    ev.preventDefault();
    flush(true);
    var id = sec.getAttribute('data-block-id') || '';
    highlight(id);
    send({ type: 'select', id: id });
    send({ type: 'open', id: id });
  }, true);

  document.addEventListener('input', function (ev) {
    if (!editing || ev.target !== editing.el) return;
    if (editing.timer) clearTimeout(editing.timer);
    editing.timer = setTimeout(function () {
      if (!editing) return;
      editing.timer = null;
      send({ type: 'text', id: editing.id, prop: editing.prop, value: val(editing.el), done: false });
    }, 260);
  }, true);

  document.addEventListener('keydown', function (ev) {
    // 选中组件后按 Delete 键删除（正在内联编辑文字或输入框里时不触发）
    if ((ev.key === 'Delete' || ev.key === 'Del') && !editing) {
      var t = ev.target;
      var tag = t && t.tagName ? t.tagName.toUpperCase() : '';
      if (tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT' || (t && t.isContentEditable)) return;
      if (!selectedId) return;
      ev.preventDefault();
      ev.stopPropagation();
      send({ type: 'deleteblock', id: selectedId });
      return;
    }
    if (!editing) return;
    if (ev.key === 'Escape') {
      ev.preventDefault();
      var keepId = editing.id;
      flush(false);
      highlight(keepId);
      send({ type: 'select', id: keepId });
      try { if (document.activeElement && document.activeElement.blur) document.activeElement.blur(); } catch (e) {}
    }
  }, true);

  document.addEventListener('focusout', function (ev) {
    if (!editing) return;
    if (ev.target === editing.el) {
      var el = ev.target;
      setTimeout(function () { if (editing && editing.el === el) flush(true); }, 60);
    }
  }, true);
})();
""";
}
