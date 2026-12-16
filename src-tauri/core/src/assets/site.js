/* ============================================================
   萌站工坊 · 导出网站脚本
   功能：装饰动效（花瓣 / 星光）、区块入场动画、预览 iframe 的滚动位置记忆
   纯原生 JS，无任何外部依赖
   ============================================================ */
(function () {
  'use strict';

  var doc = document.documentElement;
  doc.classList.add('js-anim');

  var inFrame = false;
  try {
    inFrame = window.self !== window.top;
  } catch (e) {
    inFrame = true;
  }

  var reduceMotion = false;
  try {
    reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  } catch (e) {
    reduceMotion = false;
  }

  /* ---------- 粒子填充：飘落花瓣 / 闪烁星光 ---------- */
  function fillParticles(layer, mode) {
    if (!layer) return;
    var count = mode === 'stars' ? 26 : 14;
    var frag = document.createDocumentFragment();
    for (var i = 0; i < count; i++) {
      var el = document.createElement('span');
      if (mode === 'stars') {
        el.className = 'fx-star' + (i % 3 === 0 ? ' alt' : '');
        el.style.left = (Math.random() * 100).toFixed(2) + '%';
        el.style.top = (Math.random() * 100).toFixed(2) + '%';
        el.style.setProperty('--s', (6 + Math.random() * 12).toFixed(1) + 'px');
        el.style.setProperty('--d', (2.6 + Math.random() * 3.4).toFixed(2) + 's');
        el.style.setProperty('--dl', (-Math.random() * 5).toFixed(2) + 's');
      } else {
        el.className = 'fx-petal';
        el.style.left = (Math.random() * 100).toFixed(2) + '%';
        el.style.setProperty('--s', (9 + Math.random() * 11).toFixed(1) + 'px');
        el.style.setProperty('--d', (9 + Math.random() * 10).toFixed(2) + 's');
        el.style.setProperty('--dl', (-Math.random() * 16).toFixed(2) + 's');
        el.style.setProperty('--drift', (-80 + Math.random() * 180).toFixed(0) + 'px');
        el.style.opacity = (0.4 + Math.random() * 0.45).toFixed(2);
      }
      frag.appendChild(el);
    }
    layer.appendChild(frag);
  }

  /* ---------- 站点装饰层：飘落花瓣 / 闪烁星光 ---------- */
  function buildFx() {
    var layer = document.getElementById('fx-layer');
    if (!layer) return;
    var mode = layer.getAttribute('data-fx') || 'none';
    if (mode === 'none' || reduceMotion) return;
    fillParticles(layer, mode);
  }

  /* ---------- 效果库区块特效 ---------- */
  function setupEffects() {
    var els = document.querySelectorAll('[data-fx-effect]');
    for (var i = 0; i < els.length; i++) {
      var el = els[i];
      var kind = el.getAttribute('data-fx-effect');
      if (kind === 'typewriter') {
        var textEl = el.querySelector('.fx-type-text');
        if (!textEl) continue;
        var s = textEl.textContent || '';
        var units = 0;
        for (var c = 0; c < s.length; c++) {
          units += s.charCodeAt(c) > 255 ? 2 : 1;
        }
        textEl.style.setProperty('--fx-units', String(Math.max(1, units)));
        el.classList.add('is-typing');
      } else if (kind === 'custom') {
        var cfg = fxParseConfig(el.getAttribute('data-fx-config') || '');
        if (cfg) fxCustomRun(el, cfg, null, true);
      } else if (kind === 'petals' || kind === 'stars') {
        if (!reduceMotion) fillParticles(el, kind);
      } else if (kind === 'cursor-glow') {
        if (reduceMotion) continue;
        (function (glow) {
          glow.classList.add('is-on');
          var raf = 0;
          var tx = 0;
          var ty = 0;
          document.addEventListener(
            'pointermove',
            function (ev) {
              tx = ev.clientX;
              ty = ev.clientY;
              if (raf) return;
              raf = window.requestAnimationFrame(function () {
                raf = 0;
                glow.style.transform = 'translate3d(' + tx + 'px,' + ty + 'px,0)';
              });
            },
            { passive: true }
          );
        })(el);
      }
    }
  }

  /* ---------- 按钮交互：可视化点击逻辑 / 点击动画 ---------- */
  function fxFind(sel) {
    if (!sel) return null;
    try {
      return document.querySelector(sel);
    } catch (e) {
      return null;
    }
  }

  function fxShowToast(msg) {
    try {
      var t = document.createElement('div');
      t.className = 'fx-toast';
      t.textContent = msg || '';
      document.body.appendChild(t);
      window.requestAnimationFrame(function () {
        t.classList.add('is-show');
      });
      window.setTimeout(function () {
        t.classList.remove('is-show');
      }, 1700);
      window.setTimeout(function () {
        if (t.parentNode) t.parentNode.removeChild(t);
      }, 2100);
    } catch (e) {}
  }

  function fxCopyText(text) {
    var value = text || '';
    function fallback() {
      try {
        var ta = document.createElement('textarea');
        ta.value = value;
        ta.style.position = 'fixed';
        ta.style.opacity = '0';
        ta.style.left = '-9999px';
        document.body.appendChild(ta);
        ta.select();
        var ok = document.execCommand('copy');
        document.body.removeChild(ta);
        fxShowToast(ok ? '已复制：' + value : '复制失败，请手动复制');
      } catch (e) {
        fxShowToast('复制失败，请手动复制');
      }
    }
    try {
      if (navigator.clipboard && navigator.clipboard.writeText) {
        navigator.clipboard.writeText(value).then(
          function () {
            fxShowToast('已复制：' + value);
          },
          fallback
        );
        return;
      }
    } catch (e) {}
    fallback();
  }

  function fxBurst(btn, kind, color, ev) {
    if (reduceMotion) return;
    try {
      var r = btn.getBoundingClientRect();
      var cx = ev && ev.clientX ? ev.clientX : r.left + r.width / 2;
      var cy = ev && ev.clientY ? ev.clientY : r.top + r.height / 2;
      var cs = window.getComputedStyle(document.documentElement);
      var primary = (cs.getPropertyValue('--primary') || '#ff6fa5').trim() || '#ff6fa5';
      var accent = (cs.getPropertyValue('--accent') || '#8b7cf5').trim() || '#8b7cf5';
      var palette = color
        ? [color, primary, accent, '#ffb703', '#ff6fa5']
        : [primary, accent, '#ffb703', '#ff6fa5', '#6f8cff'];
      var wrap = document.createElement('div');
      wrap.className = 'fx-burst fx-burst-' + kind;
      wrap.style.left = cx + 'px';
      wrap.style.top = cy + 'px';
      var count = kind === 'confetti' ? 22 : 14;
      for (var i = 0; i < count; i++) {
        var p = document.createElement('span');
        p.className = 'fx-burst-particle';
        if (kind === 'hearts') p.textContent = i % 2 ? '♥' : '♡';
        var angle = -Math.PI / 2 + (Math.random() - 0.5) * (kind === 'confetti' ? 2.6 : 2.0);
        var dist = 55 + Math.random() * 95;
        var dx = Math.cos(angle) * dist;
        var dy = Math.sin(angle) * dist + (kind === 'confetti' ? 55 : 24);
        p.style.setProperty('--fx-dx', dx.toFixed(1) + 'px');
        p.style.setProperty('--fx-dy', dy.toFixed(1) + 'px');
        p.style.setProperty('--fx-rot', ((Math.random() * 540 - 270) | 0) + 'deg');
        p.style.setProperty('--fx-delay', (Math.random() * 0.08).toFixed(2) + 's');
        p.style.setProperty('--fx-color', palette[(Math.random() * palette.length) | 0]);
        if (kind === 'confetti') {
          p.style.width = (6 + Math.random() * 6).toFixed(0) + 'px';
          p.style.height = (8 + Math.random() * 8).toFixed(0) + 'px';
          if (Math.random() > 0.5) p.style.borderRadius = '50%';
        } else if (kind === 'hearts') {
          p.style.setProperty('--fx-size', (13 + Math.random() * 10).toFixed(0) + 'px');
        }
        wrap.appendChild(p);
      }
      document.body.appendChild(wrap);
      window.setTimeout(function () {
        if (wrap.parentNode) wrap.parentNode.removeChild(wrap);
      }, 1600);
    } catch (e) {}
  }

  function fxButtonAnim(btn, kind, color, ev) {
    if (!kind || kind === 'none' || reduceMotion) return;
    if (kind === 'ripple') {
      try {
        var r = btn.getBoundingClientRect();
        var x = ev && ev.clientX ? ev.clientX : r.left + r.width / 2;
        var y = ev && ev.clientY ? ev.clientY : r.top + r.height / 2;
        var rip = document.createElement('span');
        rip.className = 'fx-ripple';
        rip.style.left = x + 'px';
        rip.style.top = y + 'px';
        if (color) rip.style.setProperty('--fx-color', color);
        document.body.appendChild(rip);
        window.setTimeout(function () {
          if (rip.parentNode) rip.parentNode.removeChild(rip);
        }, 760);
      } catch (e) {}
      return;
    }
    if (kind === 'confetti' || kind === 'hearts' || kind === 'stars') {
      fxBurst(btn, kind, color, ev);
      return;
    }
    var cls = 'fx-btn-' + kind;
    var all = ['fx-btn-bounce', 'fx-btn-shake', 'fx-btn-pulse', 'fx-btn-spin', 'fx-btn-swing'];
    try {
      all.forEach(function (c) {
        btn.classList.remove(c);
      });
      void btn.offsetWidth;
      btn.classList.add(cls);
      window.setTimeout(function () {
        btn.classList.remove(cls);
      }, 950);
    } catch (e) {}
  }

  /* ---------- 按钮本体运动（颜色 / 大小 / 位置，可组合） ---------- */
  function fxButtonMotion(btn) {
    if (!btn || reduceMotion) return;
    var color = btn.getAttribute('data-motion-color') || '';
    var scale = parseInt(btn.getAttribute('data-motion-scale') || '0', 10);
    var scaleMs = parseInt(btn.getAttribute('data-motion-scale-ms') || '500', 10);
    var move = btn.getAttribute('data-motion-move') || '';
    var dist = parseInt(btn.getAttribute('data-motion-distance') || '12', 10);
    var moveMs = parseInt(btn.getAttribute('data-motion-move-ms') || '500', 10);
    if (color) {
      try {
        var colorMs = parseInt(btn.getAttribute('data-motion-color-ms') || '650', 10);
        var r = btn.getBoundingClientRect();
        var cs = window.getComputedStyle(btn);
        var tint = document.createElement('div');
        tint.className = 'fx-btn-tint';
        tint.style.left = r.left + 'px';
        tint.style.top = r.top + 'px';
        tint.style.width = r.width + 'px';
        tint.style.height = r.height + 'px';
        tint.style.borderRadius = cs.borderRadius || '12px';
        tint.style.background = color;
        document.body.appendChild(tint);
        var dur = Math.max(150, colorMs || 650);
        if (tint.animate) {
          tint.animate(
            [
              { opacity: 0 },
              { opacity: 0.68, offset: 0.35 },
              { opacity: 0.3, offset: 0.65 },
              { opacity: 0 },
            ],
            { duration: dur, easing: 'ease-out' }
          );
        } else {
          tint.style.transition = 'opacity ' + dur + 'ms ease';
          tint.style.opacity = '0.5';
        }
        window.setTimeout(function () {
          if (tint.parentNode) tint.parentNode.removeChild(tint);
        }, dur + 120);
      } catch (e) {}
    }
    if (!scale && !move) return;
    try {
      if (!btn.animate) return;
      var factor = scale ? 1 + Math.max(0, Math.min(50, scale - 100)) / 100 : 1;
      var sDur = Math.max(100, scaleMs);
      var mDur = Math.max(100, moveMs);
      var total = Math.max(scale ? sDur : 0, move ? mDur : 0);
      if (total <= 0) return;
      var frames = [];
      var steps = 16;
      for (var i = 0; i <= steps; i++) {
        var t = i / steps;
        var sc = 1;
        var mx = 0;
        var my = 0;
        if (scale) {
          var ps = Math.min(1, (t * total) / sDur);
          sc = 1 + (factor - 1) * Math.sin(Math.PI * ps);
        }
        if (move) {
          var pm = Math.min(1, (t * total) / mDur);
          var amp = Math.sin(Math.PI * pm);
          if (move === 'shake') {
            mx = Math.sin(pm * Math.PI * 4) * (1 - pm * 0.2) * dist;
          } else if (move === 'up') {
            my = -amp * dist;
          } else if (move === 'down') {
            my = amp * dist;
          } else if (move === 'left') {
            mx = -amp * dist;
          } else if (move === 'right') {
            mx = amp * dist;
          } else {
            my = -Math.abs(Math.sin(Math.PI * pm)) * dist;
          }
        }
        frames.push({
          transform: 'translate(' + mx.toFixed(2) + 'px,' + my.toFixed(2) + 'px) scale(' + sc.toFixed(3) + ')',
        });
      }
      btn.animate(frames, { duration: total, easing: 'ease-out' });
    } catch (e) {}
  }

  /* ---------- 站点积木逻辑运行时（MoeSite.*）：与 WPF 积木编辑器编译出的代码配套 ---------- */
  function fxFindIn(el, sel) {
    if (!sel) return null;
    try {
      if (el && el.querySelector) {
        var inner = el.querySelector(sel);
        if (inner) return inner;
      }
      return document.querySelector(sel);
    } catch (e) {
      return null;
    }
  }

  function fxMotionColor(el, color, ms) {
    if (!el || !color || reduceMotion) return;
    try {
      var dur = Math.max(150, parseInt(ms || '650', 10) || 650);
      var r = el.getBoundingClientRect();
      var cs = window.getComputedStyle(el);
      var tint = document.createElement('div');
      tint.className = 'fx-btn-tint';
      tint.style.left = r.left + 'px';
      tint.style.top = r.top + 'px';
      tint.style.width = r.width + 'px';
      tint.style.height = r.height + 'px';
      tint.style.borderRadius = cs.borderRadius || '12px';
      tint.style.background = color;
      document.body.appendChild(tint);
      if (tint.animate) {
        tint.animate(
          [
            { opacity: 0 },
            { opacity: 0.68, offset: 0.35 },
            { opacity: 0.3, offset: 0.65 },
            { opacity: 0 },
          ],
          { duration: dur, easing: 'ease-out' }
        );
      } else {
        tint.style.transition = 'opacity ' + dur + 'ms ease';
        tint.style.opacity = '0.5';
      }
      window.setTimeout(function () {
        if (tint.parentNode) tint.parentNode.removeChild(tint);
      }, dur + 120);
    } catch (e) {}
  }

  function fxMotionTransform(el, scale, scaleMs, move, dist, moveMs) {
    if (!el || reduceMotion) return;
    try {
      if (!el.animate) return;
      var factor = scale ? 1 + Math.max(0, Math.min(60, scale - 100)) / 100 : 1;
      var sDur = Math.max(100, parseInt(scaleMs || '500', 10) || 500);
      var mDur = Math.max(100, parseInt(moveMs || '500', 10) || 500);
      var total = Math.max(scale ? sDur : 0, move ? mDur : 0);
      if (total <= 0) return;
      var d = Math.max(2, Math.min(80, parseInt(dist || '12', 10) || 12));
      var frames = [];
      var steps = 16;
      for (var i = 0; i <= steps; i++) {
        var t = i / steps;
        var sc = 1;
        var mx = 0;
        var my = 0;
        if (scale) {
          var ps = Math.min(1, (t * total) / sDur);
          sc = 1 + (factor - 1) * Math.sin(Math.PI * ps);
        }
        if (move) {
          var pm = Math.min(1, (t * total) / mDur);
          var amp = Math.sin(Math.PI * pm);
          if (move === 'shake') mx = Math.sin(pm * Math.PI * 4) * (1 - pm * 0.2) * d;
          else if (move === 'up') my = -amp * d;
          else if (move === 'down') my = amp * d;
          else if (move === 'left') mx = -amp * d;
          else if (move === 'right') mx = amp * d;
          else my = -Math.abs(Math.sin(Math.PI * pm)) * d;
        }
        frames.push({
          transform: 'translate(' + mx.toFixed(2) + 'px,' + my.toFixed(2) + 'px) scale(' + sc.toFixed(3) + ')',
        });
      }
      el.animate(frames, { duration: total, easing: 'ease-out' });
    } catch (e) {}
  }

  /* ---------- 组件专属交互运行时（按组件功能定制的积木会调用这些方法） ---------- */
  function fxPart(el, sel) {
    if (!el) return null;
    if (!sel) return el;
    try {
      return el.querySelector(sel) || el;
    } catch (e) {
      return el;
    }
  }

  function fxOwnTarget(el) {
    if (!el) return null;
    if (el.querySelector) {
      var t = el.querySelector('.heading, .paragraph, .quote-text, .card-title, .card-text, .btn-label');
      if (t) return t;
    }
    return el;
  }

  function fxSetOwnText(el, text) {
    var t = fxOwnTarget(el);
    if (t) {
      t.__fxTypeOrig = null;
      t.textContent = text == null ? '' : String(text);
    }
  }

  function fxRetype(el, speed) {
    var t = fxOwnTarget(el);
    if (!t || reduceMotion) return;
    if (t.__fxTypeTimer) {
      window.clearInterval(t.__fxTypeTimer);
      t.__fxTypeTimer = 0;
    }
    var text = t.__fxTypeOrig != null ? t.__fxTypeOrig : t.textContent || '';
    t.__fxTypeOrig = text;
    t.textContent = '';
    t.classList.add('fx-retyping');
    var i = 0;
    t.__fxTypeTimer = window.setInterval(function () {
      i++;
      t.textContent = text.slice(0, i);
      if (i >= text.length) {
        window.clearInterval(t.__fxTypeTimer);
        t.__fxTypeTimer = 0;
        t.classList.remove('fx-retyping');
      }
    }, Math.max(28, parseInt(speed || '55', 10) || 55));
  }

  function fxTogglePartClass(el, sel, cls) {
    var t = fxPart(el, sel);
    if (!t || !cls) return;
    t.classList.toggle(cls);
  }

  function fxSwapImage(el, url) {
    if (!url) return;
    var img = el && el.querySelector ? el.querySelector('img') : null;
    if (img) img.src = url;
  }

  function fxImageZoom(el, pct, ms) {
    var img = el && el.querySelector ? el.querySelector('img') : null;
    if (!img) return;
    var on = img.getAttribute('data-fx-zoom') === '1';
    img.style.transition = 'transform ' + Math.max(120, parseInt(ms || '500', 10) || 500) + 'ms cubic-bezier(.28,.84,.42,1)';
    img.style.transform = on ? '' : 'scale(' + (Math.max(105, parseInt(pct || '125', 10) || 125) / 100).toFixed(3) + ')';
    img.setAttribute('data-fx-zoom', on ? '0' : '1');
  }

  function fxSpinPart(el, sel, deg, ms) {
    var t = fxPart(el, sel);
    if (!t || !t.animate || reduceMotion) return;
    t.animate(
      [{ transform: 'rotate(0deg)' }, { transform: 'rotate(' + (deg || 360) + 'deg)' }],
      { duration: Math.max(120, ms || 800), easing: 'ease-in-out' }
    );
  }

  function fxFlipPart(el, sel, ms) {
    var t = fxPart(el, sel);
    if (!t || !t.animate || reduceMotion) return;
    t.style.transformStyle = 'preserve-3d';
    t.animate(
      [
        { transform: 'perspective(700px) rotateY(0deg)' },
        { transform: 'perspective(700px) rotateY(180deg)', offset: 0.5 },
        { transform: 'perspective(700px) rotateY(360deg)' },
      ],
      { duration: Math.max(200, ms || 900), easing: 'ease-in-out' }
    );
  }

  function fxTiltPart(el, sel, deg, ms) {
    var t = fxPart(el, sel);
    if (!t || !t.animate || reduceMotion) return;
    var d = Math.max(1, parseInt(deg || '6', 10) || 6);
    t.animate(
      [
        { transform: 'rotate(0deg)' },
        { transform: 'rotate(' + d + 'deg)' },
        { transform: 'rotate(-' + d + 'deg)' },
        { transform: 'rotate(' + d * 0.5 + 'deg)' },
        { transform: 'rotate(0deg)' },
      ],
      { duration: Math.max(200, ms || 650), easing: 'ease-in-out' }
    );
  }

  function fxMovePart(el, sel, move, dist, ms) {
    var t = fxPart(el, sel);
    if (!t) return;
    fxMotionTransform(t, 0, 0, move || 'bounce', parseInt(dist || '12', 10) || 12, ms || 500);
  }

  function fxScalePart(el, sel, pct, ms) {
    var t = fxPart(el, sel);
    if (!t) return;
    fxMotionTransform(t, parseInt(pct || '112', 10) || 112, ms || 500, '', 0, 0);
  }

  function fxColorPart(el, sel, color, ms) {
    var t = fxPart(el, sel);
    if (!t) return;
    fxMotionColor(t, color || '#ffb703', ms || 650);
  }

  function fxGrowPart(el, sel, ms) {
    var t = fxPart(el, sel);
    if (!t || !t.animate || reduceMotion) return;
    t.style.transformOrigin = 'left center';
    t.animate(
      [{ transform: 'scaleX(0.05)', opacity: 0.3 }, { transform: 'scaleX(1)', opacity: 1 }],
      { duration: Math.max(150, ms || 500), easing: 'cubic-bezier(.28,.84,.42,1)' }
    );
  }

  function fxFade(el, ms) {
    if (!el || !el.animate || reduceMotion) return;
    el.animate([{ opacity: 1 }, { opacity: 0.15, offset: 0.45 }, { opacity: 1 }], {
      duration: Math.max(200, ms || 900),
      easing: 'ease-in-out',
    });
  }

  function fxCopyPart(el, sel) {
    var t = fxPart(el, sel);
    if (!t) return;
    fxCopyText(t.textContent || '');
  }

  function fxStagger(el) {
    if (!el || reduceMotion) return;
    var items = el.querySelectorAll('li');
    for (var i = 0; i < items.length; i++) {
      if (!items[i].animate) continue;
      items[i].animate(
        [
          { opacity: 0.2, transform: 'translateX(-14px)' },
          { opacity: 1, transform: 'translateX(0)' },
        ],
        { duration: 420, delay: i * 90, easing: 'ease-out', fill: 'backwards' }
      );
    }
  }

  function fxAppendListItem(el, text) {
    var list = el && el.querySelector ? el.querySelector('ul, ol') : null;
    if (!list) return;
    var li = document.createElement('li');
    li.textContent = text == null ? '' : String(text);
    list.appendChild(li);
    if (li.animate && !reduceMotion) {
      li.animate(
        [
          { opacity: 0, transform: 'translateX(-14px)' },
          { opacity: 1, transform: 'translateX(0)' },
        ],
        { duration: 380, easing: 'ease-out' }
      );
    }
  }

  function fxCopyCode(el) {
    var code = el && el.querySelector ? el.querySelector('code') : null;
    fxCopyText(code ? code.textContent || '' : (el ? el.textContent || '' : ''));
  }

  function fxVideo(el) {
    return el && el.querySelector ? el.querySelector('video') : null;
  }

  function fxVideoToggle(el) {
    var v = fxVideo(el);
    if (!v) return;
    try {
      if (v.paused) {
        var p = v.play();
        if (p && p.catch) p.catch(function () {});
      } else {
        v.pause();
      }
    } catch (e) {}
  }

  function fxVideoMute(el) {
    var v = fxVideo(el);
    if (!v) return;
    v.muted = !v.muted;
    fxShowToast(v.muted ? '已静音' : '已取消静音');
  }

  function fxVideoReplay(el) {
    var v = fxVideo(el);
    if (!v) return;
    try {
      v.currentTime = 0;
      var p = v.play();
      if (p && p.catch) p.catch(function () {});
    } catch (e) {}
  }

  function fxVideoSpeed(el) {
    var v = fxVideo(el);
    if (!v) return;
    var cur = parseFloat(v.getAttribute('data-fx-rate') || '1') || 1;
    var next = cur === 1 ? 1.5 : cur === 1.5 ? 2 : 1;
    try {
      v.playbackRate = next;
    } catch (e) {}
    v.setAttribute('data-fx-rate', String(next));
    fxShowToast('播放倍速 ' + next + 'x');
  }

  function fxVideoFullscreen(el) {
    var v = fxVideo(el);
    if (!v) return;
    try {
      if (v.requestFullscreen) v.requestFullscreen();
      else if (v.webkitEnterFullscreen) v.webkitEnterFullscreen();
    } catch (e) {}
  }

  function fxPillWave(el) {
    if (!el || reduceMotion) return;
    var pills = el.querySelectorAll('.link-pill');
    for (var i = 0; i < pills.length; i++) {
      if (!pills[i].animate) continue;
      pills[i].animate(
        [
          { transform: 'translateY(0) scale(1)' },
          { transform: 'translateY(-7px) scale(1.06)', offset: 0.45 },
          { transform: 'translateY(0) scale(1)' },
        ],
        { duration: 520, delay: i * 85, easing: 'ease-out' }
      );
    }
  }

  function fxGalleryZoom(el) {
    if (!el || reduceMotion) return;
    var imgs = el.querySelectorAll('.gallery-item img');
    for (var i = 0; i < imgs.length; i++) {
      if (!imgs[i].animate) continue;
      imgs[i].animate(
        [
          { transform: 'scale(1)' },
          { transform: 'scale(1.14)', offset: 0.45 },
          { transform: 'scale(1)' },
        ],
        { duration: 560, delay: i * 70, easing: 'ease-out' }
      );
    }
  }

  function fxGalleryFlip(el) {
    if (!el || reduceMotion) return;
    var items = el.querySelectorAll('.gallery-item');
    for (var i = 0; i < items.length; i++) {
      if (!items[i].animate) continue;
      items[i].animate(
        [
          { transform: 'perspective(700px) rotateY(0deg)' },
          { transform: 'perspective(700px) rotateY(180deg)', offset: 0.5 },
          { transform: 'perspective(700px) rotateY(360deg)' },
        ],
        { duration: 800, delay: i * 90, easing: 'ease-in-out' }
      );
    }
  }

  function fxGalleryShuffle(el) {
    var grid = el && el.querySelector ? el.querySelector('.gallery-grid') : null;
    if (!grid) return;
    var kids = Array.prototype.slice.call(grid.children);
    if (kids.length < 2) return;
    for (var i = kids.length - 1; i > 0; i--) {
      var j = Math.floor(Math.random() * (i + 1));
      var t = kids[i];
      kids[i] = kids[j];
      kids[j] = t;
    }
    for (var k = 0; k < kids.length; k++) {
      grid.appendChild(kids[k]);
      if (kids[k].animate && !reduceMotion) {
        kids[k].animate([{ opacity: 0, transform: 'scale(0.86)' }, { opacity: 1, transform: 'scale(1)' }], {
          duration: 360,
          delay: k * 45,
          easing: 'ease-out',
        });
      }
    }
  }

  function fxSpacerToggle(el) {
    var sp = el && el.querySelector ? el.querySelector('.spacer') : null;
    if (!sp) return;
    if (!sp.getAttribute('data-fx-height')) {
      sp.setAttribute('data-fx-height', String(sp.offsetHeight || 48));
    }
    var full = parseInt(sp.getAttribute('data-fx-height') || '48', 10) || 48;
    var half = Math.max(0, Math.round(full / 2));
    sp.style.transition = 'height 0.32s ease';
    var isHalf = sp.getAttribute('data-fx-half') === '1';
    sp.style.height = (isHalf ? full : half) + 'px';
    sp.setAttribute('data-fx-half', isHalf ? '0' : '1');
  }

  function fxColorBlockSwap(el, color) {
    var box = el && el.querySelector ? el.querySelector('.solid-colorbox') : null;
    if (!box || !color) return;
    if (!box.getAttribute('data-fx-orig')) {
      var cs = window.getComputedStyle(box);
      box.setAttribute('data-fx-orig', cs.backgroundColor || '#a8e4f6');
    }
    var swapped = box.getAttribute('data-fx-swapped') === '1';
    box.style.transition = 'background-color 0.4s ease, filter 0.4s ease';
    box.style.background = swapped ? box.getAttribute('data-fx-orig') : color;
    box.setAttribute('data-fx-swapped', swapped ? '0' : '1');
  }

  function fxSetHtml(el, html) {
    if (!el) return;
    el.innerHTML = html == null ? '' : String(html);
  }

  function fxToggleSelf(el) {
    if (!el) return;
    if (el.hasAttribute('hidden')) el.removeAttribute('hidden');
    else el.setAttribute('hidden', '');
  }

  function fxReplayEffect(el) {
    if (!el) return;
    var fxEl = el.querySelector ? el.querySelector('[data-fx-effect]') : null;
    if (!fxEl) return;
    var kind = fxEl.getAttribute('data-fx-effect') || '';
    if (kind === 'typewriter') {
      fxEl.classList.remove('is-typing');
      void fxEl.offsetWidth;
      fxEl.classList.add('is-typing');
    } else if (kind === 'custom') {
      var cfg = fxParseConfig(fxEl.getAttribute('data-fx-config') || '');
      if (cfg) fxCustomRun(fxEl, cfg, null, true);
    } else if (kind === 'petals' || kind === 'stars') {
      fxEl.innerHTML = '';
      fillParticles(fxEl, kind);
    } else if (fxEl.animate && !reduceMotion) {
      fxEl.animate([{ opacity: 0.35 }, { opacity: 1 }], { duration: 520, easing: 'ease-out' });
    }
  }

  /* ---------- 自定义特效运行时（效果库 / 组件交互调用预设时使用） ---------- */
  var fxLastPointer = { x: 0, y: 0 };
  try {
    document.addEventListener(
      'pointermove',
      function (ev) {
        fxLastPointer.x = ev.clientX;
        fxLastPointer.y = ev.clientY;
      },
      { passive: true }
    );
  } catch (e) {}

  function fxParseConfig(v) {
    if (!v) return null;
    if (typeof v === 'object') return v;
    try {
      return JSON.parse(String(v));
    } catch (e) {
      return null;
    }
  }

  function fxCustomOrigin(host, cfg, ev) {
    var pos = cfg.position || 'self';
    var r = host && host.getBoundingClientRect ? host.getBoundingClientRect() : { left: 0, top: 0, width: 0, height: 0 };
    var cx = r.left + r.width / 2;
    var cy = r.top + r.height / 2;
    var vw = window.innerWidth || 1200;
    var vh = window.innerHeight || 800;
    if (pos === 'click') {
      if (ev && typeof ev.clientX === 'number' && (ev.clientX || ev.clientY)) return { x: ev.clientX, y: ev.clientY };
      return { x: cx, y: cy };
    }
    if (pos === 'cursor') {
      if (ev && typeof ev.clientX === 'number' && (ev.clientX || ev.clientY)) return { x: ev.clientX, y: ev.clientY };
      return { x: fxLastPointer.x || cx, y: fxLastPointer.y || cy };
    }
    if (pos === 'center') return { x: vw / 2, y: vh / 2 };
    if (pos === 'top') return { x: vw / 2, y: Math.max(24, vh * 0.07) };
    if (pos === 'random') return { x: 40 + Math.random() * Math.max(40, vw - 80), y: 50 + Math.random() * Math.max(60, vh - 100) };
    if (pos === 'selector') {
      try {
        var t = document.querySelector(cfg.selector || '');
        if (t) {
          var tr = t.getBoundingClientRect();
          return { x: tr.left + tr.width / 2, y: tr.top + tr.height / 2 };
        }
      } catch (e) {}
      return { x: cx, y: cy };
    }
    if (!r.width && !r.height) return { x: vw / 2, y: vh / 2 };
    return { x: cx, y: cy };
  }

  function fxCustomColors(own) {
    var cs = window.getComputedStyle(document.documentElement);
    var primary = (cs.getPropertyValue('--primary') || '#4fb8dc').trim() || '#4fb8dc';
    var accent = (cs.getPropertyValue('--accent') || '#6f8cff').trim() || '#6f8cff';
    if (own) return [own, own, primary, accent, '#ffb703'];
    return [primary, accent, '#ffb703', '#ff6fa5', '#6f8cff', '#2fc8b8'];
  }

  function fxMakeParticle(shape, size, color) {
    var p = document.createElement('span');
    p.className = 'fx-cp fx-cp-' + shape;
    if (shape === 'petal') {
      p.textContent = '❀';
      p.style.color = color;
      p.style.fontSize = size + 'px';
    } else if (shape === 'heart') {
      p.textContent = '♥';
      p.style.color = color;
      p.style.fontSize = size + 'px';
    } else if (shape === 'snow') {
      p.textContent = '❄';
      p.style.color = color;
      p.style.fontSize = size + 'px';
    } else if (shape === 'confetti') {
      p.style.width = Math.max(4, size * 0.34).toFixed(0) + 'px';
      p.style.height = Math.max(6, size * 0.56).toFixed(0) + 'px';
      p.style.background = color;
      p.style.borderRadius = Math.random() > 0.5 ? '50%' : '2px';
    } else if (shape === 'dot') {
      p.style.width = Math.max(4, size * 0.42).toFixed(0) + 'px';
      p.style.height = Math.max(4, size * 0.42).toFixed(0) + 'px';
      p.style.background = color;
      p.style.borderRadius = '50%';
    } else if (shape === 'bubble') {
      p.style.width = Math.max(6, size * 0.58).toFixed(0) + 'px';
      p.style.height = Math.max(6, size * 0.58).toFixed(0) + 'px';
      p.style.border = '2px solid ' + color;
      p.style.background = 'rgba(255,255,255,0.12)';
      p.style.borderRadius = '50%';
    } else {
      p.textContent = '✦';
      p.style.color = color;
      p.style.fontSize = size + 'px';
    }
    return p;
  }

  function fxCustomFrames(move, dist, rot) {
    function tr(x, y, r, s) {
      return 'translate(-50%,-50%) translate(' + x.toFixed(1) + 'px,' + y.toFixed(1) + 'px) rotate(' + r.toFixed(0) + 'deg) scale(' + s.toFixed(2) + ')';
    }
    var frames = [];
    if (move === 'random') {
      var pool = ['up', 'down', 'burst', 'swing', 'spin', 'bounce'];
      move = pool[Math.floor(Math.random() * pool.length)];
    }
    if (move === 'down') {
      var w = (Math.random() * 2 - 1) * dist * 0.55;
      frames = [
        { opacity: 0, transform: tr(w * 0.2, -dist * 0.2, 0, 0.4) },
        { opacity: 1, offset: 0.18, transform: tr(w * 0.5, 0, rot * 0.3, 1) },
        { opacity: 0, transform: tr(w, dist * (0.8 + Math.random() * 0.4), rot, 0.9) },
      ];
    } else if (move === 'burst') {
      var a = Math.random() * Math.PI * 2;
      var d = dist * (0.5 + Math.random() * 0.9);
      frames = [
        { opacity: 1, transform: tr(0, 0, 0, 0.25) },
        { opacity: 1, offset: 0.55, transform: tr(Math.cos(a) * d * 0.7, Math.sin(a) * d * 0.7, rot * 0.6, 1) },
        { opacity: 0, transform: tr(Math.cos(a) * d, Math.sin(a) * d + dist * 0.15, rot, 0.75) },
      ];
    } else if (move === 'implode') {
      var ia = Math.random() * Math.PI * 2;
      var id = dist * (0.6 + Math.random() * 0.8);
      frames = [
        { opacity: 0, transform: tr(Math.cos(ia) * id, Math.sin(ia) * id, rot, 1) },
        { opacity: 1, offset: 0.3, transform: tr(Math.cos(ia) * id * 0.45, Math.sin(ia) * id * 0.45, rot * 0.5, 0.95) },
        { opacity: 0, transform: tr(0, 0, 0, 0.2) },
      ];
    } else if (move === 'swing') {
      var sx = dist * (0.5 + Math.random() * 0.4);
      var sy = dist * (0.35 + Math.random() * 0.5);
      frames = [
        { opacity: 0, transform: tr(0, 0, 0, 0.6) },
        { opacity: 1, offset: 0.16, transform: tr(-sx, sy * 0.2, -rot * 0.6, 1) },
        { opacity: 1, offset: 0.5, transform: tr(sx, sy * 0.55, rot * 0.6, 1) },
        { opacity: 1, offset: 0.8, transform: tr(-sx * 0.55, sy * 0.85, -rot * 0.35, 0.95) },
        { opacity: 0, transform: tr(0, sy * 1.05, rot * 0.2, 0.85) },
      ];
    } else if (move === 'spin') {
      var sa = Math.random() * Math.PI * 2;
      var sr = dist * (0.35 + Math.random() * 0.45);
      var turns = (Math.random() > 0.5 ? 1 : -1) * (Math.PI * (1.6 + Math.random() * 1.2));
      var steps = 10;
      for (var k = 0; k <= steps; k++) {
        var t = k / steps;
        var ang = sa + turns * t;
        var rr = sr * Math.sin(Math.PI * t);
        frames.push({
          opacity: k === 0 ? 0 : k === steps ? 0 : 1,
          offset: k === 0 ? 0 : k === steps ? 1 : t,
          transform: tr(Math.cos(ang) * rr, Math.sin(ang) * rr - dist * 0.35 * t, rot + t * 540 * (turns > 0 ? 1 : -1), 0.4 + 0.6 * Math.sin(Math.PI * t)),
        });
      }
    } else if (move === 'bounce') {
      var bx = (Math.random() * 2 - 1) * dist * 0.6;
      frames = [
        { opacity: 0, transform: tr(0, 0, 0, 0.55) },
        { opacity: 1, offset: 0.14, transform: tr(bx * 0.3, -dist * 0.95, rot * 0.4, 1) },
        { opacity: 1, offset: 0.45, transform: tr(bx * 0.65, 0, rot * 0.7, 0.95) },
        { opacity: 1, offset: 0.7, transform: tr(bx * 0.85, -dist * 0.32, rot, 0.95) },
        { opacity: 0, transform: tr(bx, 0, rot, 0.8) },
      ];
    } else {
      var ux = (Math.random() * 2 - 1) * dist * 0.7;
      frames = [
        { opacity: 0, transform: tr(ux * 0.15, 10, 0, 0.35) },
        { opacity: 1, offset: 0.18, transform: tr(ux * 0.3, -dist * 0.16, rot * 0.2, 1) },
        { opacity: 0, transform: tr(ux, -dist * (0.85 + Math.random() * 0.45), rot, 0.85) },
      ];
    }
    return frames;
  }

  function fxEmitCustom(host, cfgRaw, ev) {
    var cfg = fxParseConfig(cfgRaw);
    if (!cfg || reduceMotion) return;
    var layers = cfg.particles;
    if (!layers || !layers.length) layers = [{ shape: 'star', count: 24, color: '' }];
    if (!(layers instanceof Array)) layers = [layers];
    var intensity = Math.max(1, Math.min(10, parseInt(cfg.intensity || '5', 10) || 5));
    var speed = Math.max(0.2, Math.min(4, parseFloat(cfg.speed || '1') || 1));
    var motion = cfg.motion || {};
    var move = typeof motion === 'string' ? motion : motion.move || 'up';
    var dist = typeof motion === 'object' ? parseInt(motion.distance || '60', 10) || 60 : 60;
    var origin = fxCustomOrigin(host, cfg, ev);
    var layer = document.createElement('div');
    layer.className = 'fx-custom-layer';
    document.body.appendChild(layer);
    var total = 1400 / speed;
    var maxEnd = 0;
    for (var li = 0; li < layers.length; li++) {
      var spec = layers[li] || {};
      var shape = ['star', 'petal', 'heart', 'confetti', 'dot', 'snow', 'bubble'].indexOf(spec.shape) >= 0 ? spec.shape : 'star';
      var baseCount = Math.max(1, Math.min(120, parseInt(spec.count || '24', 10) || 24));
      var count = Math.max(1, Math.min(180, Math.round(baseCount * (0.55 + intensity * 0.09))));
      var colors = fxCustomColors((spec.color || '').trim());
      var baseSize = 18 * (0.65 + intensity * 0.065);
      for (var i = 0; i < count; i++) {
        var color = colors[Math.floor(Math.random() * colors.length)];
        var size = baseSize * (0.7 + Math.random() * 0.75);
        var p = fxMakeParticle(shape, size, color);
        p.style.left = origin.x.toFixed(1) + 'px';
        p.style.top = origin.y.toFixed(1) + 'px';
        p.style.opacity = '0';
        layer.appendChild(p);
        var dur = Math.max(320, total * (0.72 + Math.random() * 0.55));
        var delay = Math.random() * Math.min(360, total * 0.28);
        maxEnd = Math.max(maxEnd, dur + delay);
        if (p.animate) {
          try {
            var frames = fxCustomFrames(move, dist * (0.75 + intensity * 0.05), Math.random() * 640 - 320);
            p.animate(frames, { duration: dur, delay: delay, easing: 'cubic-bezier(.22,.7,.32,1)', fill: 'both' });
          } catch (e) {}
        }
      }
    }
    window.setTimeout(function () {
      if (layer.parentNode) layer.parentNode.removeChild(layer);
    }, maxEnd + 400);
  }

  function fxCustomRun(host, cfgRaw, ev, ambient) {
    var cfg = fxParseConfig(cfgRaw);
    if (!cfg || reduceMotion) return;
    if (!ambient) {
      fxEmitCustom(host, cfg, ev);
      return;
    }
    if (host.__fxAmbientTimer) {
      window.clearInterval(host.__fxAmbientTimer);
      host.__fxAmbientTimer = 0;
    }
    fxEmitCustom(host, cfg, ev);
    var speed = Math.max(0.2, Math.min(4, parseFloat(cfg.speed || '1') || 1));
    var cycle = Math.max(420, Math.round((1500 / speed) * 0.7));
    host.__fxAmbientTimer = window.setInterval(function () {
      fxEmitCustom(host, cfg, ev);
    }, cycle);
  }

  window.MoeSite = {
    alert: function (text) {
      try {
        window.alert(text || '你好呀 ✨');
      } catch (e) {}
    },
    copy: function (text) {
      fxCopyText(text || '');
    },
    toggleTheme: function () {
      try {
        var on = document.body.classList.toggle('fx-dark');
        fxShowToast(on ? '已切换到夜间模式' : '已切换到日间模式');
      } catch (e) {}
    },
    scrollTop: function () {
      try {
        window.scrollTo({ top: 0, behavior: 'smooth' });
      } catch (e) {}
    },
    scrollTo: function (selector, el) {
      var target = fxFindIn(el, selector);
      if (target) target.scrollIntoView({ behavior: 'smooth', block: 'start' });
      else fxShowToast('找不到目标元素：' + (selector || ''));
    },
    toggleVisible: function (selector, el) {
      var target = fxFindIn(el, selector);
      if (!target) {
        fxShowToast('找不到目标元素：' + (selector || ''));
        return;
      }
      if (target.hasAttribute('hidden')) target.removeAttribute('hidden');
      else target.setAttribute('hidden', '');
    },
    navigate: function (target) {
      var t = (target || '').trim();
      if (!t) return;
      try {
        if (t.indexOf('page:') === 0) {
          var slug = t.slice(5).trim();
          window.location.href = !slug || slug === 'index' ? 'index.html' : slug + '.html';
        } else {
          window.location.href = t;
        }
      } catch (e) {}
    },
    back: function () {
      try {
        if (window.history.length > 1) window.history.back();
        else fxShowToast('没有上一页可返回');
      } catch (e) {}
    },
    fullscreen: function () {
      try {
        if (document.fullscreenElement) {
          if (document.exitFullscreen) document.exitFullscreen();
        } else if (document.documentElement.requestFullscreen) {
          document.documentElement.requestFullscreen();
        }
      } catch (e) {}
    },
    wait: function (seconds) {
      var ms = Math.max(0, Math.min(60, parseFloat(seconds || '0') || 0)) * 1000;
      return new Promise(function (resolve) {
        window.setTimeout(resolve, ms);
      });
    },
    motionColor: function (el, color, ms) {
      fxMotionColor(el, color || '#ffb703', ms || 650);
    },
    motionSize: function (el, scale, ms) {
      fxMotionTransform(el, parseInt(scale || '118', 10) || 118, ms || 500, '', 0, 0);
    },
    motionMove: function (el, move, dist, ms) {
      fxMotionTransform(el, 0, 0, move || 'bounce', parseInt(dist || '12', 10) || 12, ms || 500);
    },
    burst: function (el, kind, color) {
      fxBurst(el || document.body, kind || 'confetti', color || '', null);
    },
    setText: function (el, selector, text) {
      var target = selector ? fxFindIn(el, selector) : el;
      if (target) target.textContent = text == null ? '' : String(text);
    },
    toggleClass: function (el, selector, className) {
      var target = selector ? fxFindIn(el, selector) : el;
      var cls = (className || '').trim();
      if (target && cls) target.classList.toggle(cls);
    },
    setOwnText: function (el, text) {
      fxSetOwnText(el, text);
    },
    retype: function (el, speed) {
      fxRetype(el, speed || 55);
    },
    copyOwnText: function (el) {
      var t = fxPart(el, '.btn-label');
      fxCopyText(t ? t.textContent || '' : '');
    },
    togglePartClass: function (el, selector, className) {
      fxTogglePartClass(el, selector, className);
    },
    swapImage: function (el, url) {
      fxSwapImage(el, url);
    },
    imageZoom: function (el, pct, ms) {
      fxImageZoom(el, pct, ms);
    },
    spinPart: function (el, sel, deg, ms) {
      fxSpinPart(el, sel, deg, ms);
    },
    flipPart: function (el, sel, ms) {
      fxFlipPart(el, sel, ms);
    },
    tiltPart: function (el, sel, deg, ms) {
      fxTiltPart(el, sel, deg, ms);
    },
    movePart: function (el, sel, move, dist, ms) {
      fxMovePart(el, sel, move, dist, ms);
    },
    scalePart: function (el, sel, pct, ms) {
      fxScalePart(el, sel, pct, ms);
    },
    colorPart: function (el, sel, color, ms) {
      fxColorPart(el, sel, color, ms);
    },
    growPart: function (el, sel, ms) {
      fxGrowPart(el, sel, ms);
    },
    fade: function (el, ms) {
      fxFade(el, ms);
    },
    stagger: function (el) {
      fxStagger(el);
    },
    appendListItem: function (el, text) {
      fxAppendListItem(el, text);
    },
    copyCode: function (el) {
      fxCopyCode(el);
    },
    copyPart: function (el, sel) {
      fxCopyPart(el, sel);
    },
    videoToggle: function (el) {
      fxVideoToggle(el);
    },
    videoMute: function (el) {
      fxVideoMute(el);
    },
    videoReplay: function (el) {
      fxVideoReplay(el);
    },
    videoSpeed: function (el) {
      fxVideoSpeed(el);
    },
    videoFullscreen: function (el) {
      fxVideoFullscreen(el);
    },
    pillWave: function (el) {
      fxPillWave(el);
    },
    galleryZoom: function (el) {
      fxGalleryZoom(el);
    },
    galleryFlip: function (el) {
      fxGalleryFlip(el);
    },
    galleryShuffle: function (el) {
      fxGalleryShuffle(el);
    },
    spacerToggle: function (el) {
      fxSpacerToggle(el);
    },
    colorBlockSwap: function (el, color) {
      fxColorBlockSwap(el, color);
    },
    setHtml: function (el, html) {
      fxSetHtml(el, html);
    },
    toggleSelf: function (el) {
      fxToggleSelf(el);
    },
    replayEffect: function (el) {
      fxReplayEffect(el);
    },
    customFx: function (el, config, ev) {
      var cfg = fxParseConfig(config);
      if (cfg) fxCustomRun(el || document.body, cfg, ev || null, false);
    },
  };

  /* ---------- 组件积木逻辑执行（WPF 积木编辑器编译生成的 JS） ---------- */
  function setupBlockInteractions() {
    function runInteraction(host, ev) {
      var code = host.getAttribute('data-interaction') || '';
      if (!code) return;
      try {
        var runner = new Function('el', 'event', 'MoeSite', 'return (async function(){\n' + code + '\n})();');
        var result = runner.call(host, host, ev || null, window.MoeSite);
        if (result && result.catch) {
          result.catch(function (err) {
            try {
              console.error('MoeSite blocks error:', err);
            } catch (e) {}
          });
        }
      } catch (err) {
        try {
          console.error('MoeSite blocks error:', err);
        } catch (e) {}
      }
    }
    document.addEventListener(
      'click',
      function (ev) {
        if (ev.target && ev.target.closest && ev.target.closest('[contenteditable="true"]')) return;
        var host = null;
        try {
          host = ev.target && ev.target.closest ? ev.target.closest('[data-interaction]') : null;
        } catch (e) {}
        if (!host) return;
        var on = host.getAttribute('data-interaction-on') || 'click';
        if (on !== 'click') return;
        try {
          ev.preventDefault();
        } catch (e) {}
        runInteraction(host, ev);
      },
      false
    );
    function runLoad() {
      var list = document.querySelectorAll('[data-interaction][data-interaction-on="load"]');
      for (var i = 0; i < list.length; i++) runInteraction(list[i], null);
    }
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', runLoad);
    else runLoad();
    var vis = document.querySelectorAll('[data-interaction][data-interaction-on="visible"]');
    if (vis.length) {
      if (!('IntersectionObserver' in window)) {
        for (var j = 0; j < vis.length; j++) runInteraction(vis[j], null);
      } else {
        var io = new IntersectionObserver(
          function (entries) {
            entries.forEach(function (entry) {
              if (entry.isIntersecting) {
                io.unobserve(entry.target);
                runInteraction(entry.target, null);
              }
            });
          },
          { threshold: 0.15 }
        );
        for (var k = 0; k < vis.length; k++) io.observe(vis[k]);
      }
    }
  }


  /* ---------- 区块入场动画 ---------- */
  function setupReveal() {
    var items = Array.prototype.slice.call(document.querySelectorAll('.reveal'));
    if (!items.length) return;
    // 装饰动效选「无动效」时关闭入场动画，内容直接显示
    var plain = document.body && document.body.classList.contains('fx-none');
    if (plain || !('IntersectionObserver' in window)) {
      items.forEach(function (el) {
        el.classList.add('is-visible');
      });
      return;
    }
    var io = new IntersectionObserver(
      function (entries) {
        entries.forEach(function (entry) {
          if (entry.isIntersecting) {
            entry.target.classList.add('is-visible');
            io.unobserve(entry.target);
          }
        });
      },
      { rootMargin: '0px 0px -8% 0px', threshold: 0.06 }
    );
    items.forEach(function (el) {
      io.observe(el);
    });
  }

  /* ---------- 预览 iframe 的滚动位置记忆 ----------
     只在被嵌入 iframe 时生效（导出的网站在浏览器里独立打开时完全不受影响） */
  function restoreScroll() {
    var y = 0;
    try {
      y = parseFloat(new URLSearchParams(window.location.search).get('_scroll') || '0');
    } catch (e) {
      y = 0;
    }
    if (!(y > 0)) return;
    doc.style.scrollBehavior = 'auto';
    window.scrollTo(0, y);
    window.requestAnimationFrame(function () {
      doc.style.scrollBehavior = '';
    });
    // 图片加载完成后页面高度可能变化，再校正一次滚动位置
    window.addEventListener('load', function () {
      if (Math.abs((window.scrollY || 0) - y) > 40) {
        doc.style.scrollBehavior = 'auto';
        window.scrollTo(0, y);
        window.requestAnimationFrame(function () {
          doc.style.scrollBehavior = '';
        });
      }
    });
  }

  function trackScroll() {
    if (!inFrame) return;
    var timer = null;
    function send() {
      try {
        window.parent.postMessage({ type: 'moesite:scroll', y: window.scrollY || 0 }, '*');
      } catch (e) {
        /* 跨域时应捕获异常，忽略即可 */
      }
    }
    window.addEventListener(
      'scroll',
      function () {
        if (timer) return;
        timer = window.setTimeout(function () {
          timer = null;
          send();
        }, 120);
      },
      { passive: true }
    );
    window.addEventListener('load', send);
  }

  /* ---------- 按钮点击逻辑（可视化选择，无需写代码） ---------- */
  function setupButtonEffects() {
    document.addEventListener(
      'click',
      function (ev) {
        var btn = null;
        try {
          btn = ev.target && ev.target.closest ? ev.target.closest('.btn') : null;
        } catch (e) {}
        if (!btn) return;
        // 预览中正在内联编辑按钮文字时不触发交互
        if (ev.target && ev.target.closest && ev.target.closest('[contenteditable="true"]')) return;
        var action = btn.getAttribute('data-btn-action') || '';
        var anim = btn.getAttribute('data-btn-anim') || '';
        var motionColor = btn.getAttribute('data-motion-color') || '';
        var motionScale = btn.getAttribute('data-motion-scale') || '';
        var motionMove = btn.getAttribute('data-motion-move') || '';
        var hasAction = action && action !== 'none';
        var hasAnim = anim && anim !== 'none';
        var hasMotion = !!(motionColor || motionScale || motionMove);
        if (!hasAction && !hasAnim && !hasMotion) return;
        var text = btn.getAttribute('data-btn-action-text') || '';
        var targetSel = btn.getAttribute('data-btn-target') || '';
        var color = btn.getAttribute('data-btn-anim-color') || '';
        if (hasAction) {
          try {
            if (action === 'alert') {
              window.alert(text || '你好呀 ✨');
            } else if (action === 'copy') {
              var labelEl = btn.querySelector('.btn-label');
              fxCopyText(text || (labelEl ? labelEl.textContent : '') || '');
            } else if (action === 'toggleTheme') {
              var on = document.body.classList.toggle('fx-dark');
              fxShowToast(on ? '已切换到夜间模式' : '已切换到日间模式');
            } else if (action === 'scrollTop') {
              window.scrollTo({ top: 0, behavior: 'smooth' });
            } else if (action === 'scrollTo') {
              var te = fxFind(targetSel);
              if (te) te.scrollIntoView({ behavior: 'smooth', block: 'start' });
              else fxShowToast('找不到目标元素：' + targetSel);
            } else if (action === 'toggleVisible') {
              var he = fxFind(targetSel);
              if (he) {
                if (he.hasAttribute('hidden')) he.removeAttribute('hidden');
                else he.setAttribute('hidden', '');
              } else {
                fxShowToast('找不到目标元素：' + targetSel);
              }
            } else if (action === 'back') {
              if (window.history.length > 1) window.history.back();
              else fxShowToast('没有上一页可返回');
            } else if (action === 'fullscreen') {
              if (document.fullscreenElement) {
                if (document.exitFullscreen) document.exitFullscreen();
              } else if (document.documentElement.requestFullscreen) {
                document.documentElement.requestFullscreen();
              }
            }
          } catch (e) {}
          ev.preventDefault();
        } else if (hasAnim || hasMotion) {
          var href = btn.getAttribute('href') || '';
          if (!href || href === '#') ev.preventDefault();
        }
        if (hasAnim) fxButtonAnim(btn, anim, color, ev);
        if (hasMotion) fxButtonMotion(btn);
      },
      false
    );
  }

  /* ---------- 预览模式下的链接守卫 ----------
     点击站内页面链接时通知编辑器切换页面标签；
     点击外部链接时交给系统默认浏览器打开，避免 iframe 跳走。 */
  function setupLinkGuard() {
    if (!inFrame) return;
    document.addEventListener(
      'click',
      function (ev) {
        var el = ev.target;
        while (el && el.nodeType === 1 && el.tagName !== 'A') el = el.parentNode;
        if (!el || el.nodeType !== 1) return;
        // 带可视化点击逻辑的按钮由专用交互处理，不当作普通页面链接跳转
        if (el.getAttribute('data-btn-action') && el.getAttribute('data-btn-action') !== 'none') return;
        var raw = el.getAttribute('href') || '';
        var href = raw.trim();
        if (!href || href.charAt(0) === '#') return;
        var lower = href.toLowerCase();
        if (/^[a-z0-9][a-z0-9-]*\.html(#.*)?$/.test(lower)) {
          ev.preventDefault();
          try {
            window.parent.postMessage(
              { type: 'moesite:navigate', file: lower.split('#')[0] },
              '*'
            );
          } catch (e) {}
          return;
        }
        if (/^(https?:|mailto:|tel:)/i.test(lower)) {
          ev.preventDefault();
          try {
            window.parent.postMessage({ type: 'moesite:external', href: raw }, '*');
          } catch (e) {}
        }
      },
      true
    );
  }

  /* 每一步都用 try/catch 包起来：某一步出错不影响其它功能 */
  function safe(fn) {
    try {
      fn();
    } catch (e) {
      /* 忽略单个功能的异常，保证页面内容始终可见 */
    }
  }

  safe(restoreScroll);
  safe(buildFx);
  safe(setupEffects);
  safe(setupButtonEffects);
  safe(setupBlockInteractions);
  safe(setupReveal);
  safe(trackScroll);
  safe(setupLinkGuard);
})();
