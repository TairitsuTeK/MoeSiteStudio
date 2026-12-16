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
  safe(setupReveal);
  safe(trackScroll);
  safe(setupLinkGuard);
})();
