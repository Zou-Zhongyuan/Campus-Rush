'use strict';
(() => {
  const root = document.documentElement;
  const canvas = document.getElementById('game');
  const player = document.getElementById('player');
  const dock = document.getElementById('dock');
  const expand = document.getElementById('expand');
  const groups = ['language', 'menu', 'orders', 'riders', 'dispatch', 'tools', 'route'];
  const buttons = new Map();
  const commands = [];
  const points = [];
  let revision = 0;
  let pointer = null;
  let ignoreMouseUntil = 0;
  let expanded = false;
  let chinese = true;

  function setExpanded(on) {
    expanded = on;
    root.classList.toggle('expanded', on);
    expand.setAttribute('aria-pressed', String(on));
    expand.setAttribute('aria-label', on ? '退出铺满' : '铺满屏幕');
    expand.querySelector('path').setAttribute('d', on
      ? 'M3 7h4V3M17 7h-4V3M7 17v-4H3M13 17v-4h4'
      : 'M7 3H3v4M13 3h4v4M3 13v4h4M17 13v4h-4');
    cancel();
  }
  expand.addEventListener('click', () => setExpanded(!expanded));
  document.addEventListener('keydown', e => {
    if (expanded && e.key === 'Escape') setExpanded(false);
  });

  function updateText(el, text) {
    if (el.textContent !== text) el.textContent = text;
  }
  const sliders = Array.from(document.querySelectorAll('#mix input'));
  sliders.forEach((input, index) => {
    input.addEventListener('input', () => {
      input.nextElementSibling.value = input.value + '%';
    });
    input.addEventListener('change', () => {
      // 500–600 and 700–800 carry the two slider values into Unity.
      commands.push(revision * 1000 + 500 + 200 * index + input.valueAsNumber);
    });
  });
  function makeButton(item) {
    const b = document.createElement('button');
    b.dataset.id = item.id;
    if (item.group === 'orders')
      b.dataset.food = ['boba', 'rice', 'burger', 'coffee'][(item.id - 1) % 4];
    b.append(document.createElement('span'), document.createElement('small'));
    const token = revision * 1000 + item.id;
    b.addEventListener('click', () => {
      if (pointer === null && commands.length < 8) commands.push(token);
    });
    document.getElementById(item.group).append(b);
    buttons.set(item.id, b);
    return b;
  }
  function render(state) {
    if (revision !== state.revision) {
      cancel();
      commands.length = 0;
      revision = state.revision;
      buttons.clear();
      for (const group of groups) document.getElementById(group).replaceChildren();
      dock.dataset.view = state.view;
      dock.scrollTop = 0;
    }
    chinese = state.chinese;
    dock.lang = chinese ? 'zh-Hans' : 'en';
    if (state.view === 'Settings') {
      sliders.forEach((input, i) => {
        updateText(input.previousElementSibling, (chinese ? ['音乐','音效'] : ['Music','Effects'])[i]);
        if (!input.matches(':active')) {
          input.value = state[input.id];
          input.nextElementSibling.value = input.value + '%';
        }
      });
    }
    updateText(document.getElementById('readout'), state.title);
    updateText(document.getElementById('hint'), state.note);
    const visible = new Set();
    for (const item of state.items) {
      visible.add(item.id);
      const b = buttons.get(item.id) || makeButton(item);
      updateText(b.firstElementChild, item.text);
      updateText(b.lastElementChild, item.detail);
      b.disabled = item.disabled;
      b.classList.toggle('primary', item.primary);
      if (['orders','riders'].includes(item.group) || item.id === 204 || item.id === 205)
        b.setAttribute('aria-pressed', String(item.active));
    }
    for (const [id, b] of buttons) {
      if (!visible.has(id)) {
        b.remove();
        buttons.delete(id);
      }
    }
    const orders = document.getElementById('orders');
    orders.setAttribute('data-empty', chinese ? '暂无待送订单' : 'No open orders');
    dock.hidden = false;
  }

  // Pointer capture keeps a drag continuous. Cancel on interruption or when
  // released off the map, and never turn a second finger into another delivery.
  function cancel() {
    if (pointer === null && !points.length) return;
    pointer = null;
    points.length = 0;
    points.push({phase: 4, x: 0, y: 0});
    ignoreMouseUntil = performance.now() + 600;
  }
  function sample(e, phase) {
    const rect = canvas.getBoundingClientRect();
    const x = (e.clientX - rect.left) / rect.width;
    const y = (e.clientY - rect.top) / rect.height;
    if (phase === 3 && (x < 0 || y < 0 || x > 1 || y > 1)) return cancel();
    if (points.length > 128) return cancel();
    points.push({phase, x, y});
    ignoreMouseUntil = performance.now() + 600;
  }
  canvas.addEventListener('pointerdown', e => {
    if (e.pointerType === 'mouse' || dock.dataset.view !== 'Run') return;
    if (!e.isPrimary || pointer !== null) return cancel();
    pointer = e.pointerId;
    canvas.setPointerCapture(pointer);
    sample(e, 1);
  });
  canvas.addEventListener('pointermove', e => {
    if (e.pointerId === pointer) sample(e, 2);
  });
  canvas.addEventListener('pointerup', e => {
    if (e.pointerId !== pointer) return;
    sample(e, 3);
    pointer = null;
  });
  for (const event of ['pointercancel', 'lostpointercapture'])
    canvas.addEventListener(event, e => { if (e.pointerId === pointer) cancel(); });
  // Unity 2022 calls preventDefault even on a browser-issued, non-cancelable
  // TouchEvent. Preserve delivery to Unity so it releases the finger as well.
  canvas.addEventListener('touchcancel', event => {
    cancel();
    if (!event.cancelable) event.preventDefault = () => {};
  }, {capture: true});
  window.addEventListener('resize', cancel);
  window.addEventListener('blur', cancel);
  document.addEventListener('visibilitychange', cancel);

  function enable() {
    if (canvas.campusDock) return;
    root.classList.add('touch');
    canvas.campusDock = {
      expand: () => setExpanded(!expanded),
      poll: () => commands.shift() || 0,
      nextPoint: () => points.shift() || (pointer !== null || performance.now() < ignoreMouseUntil
        ? {phase: 0, x: 0, y: 0} : null),
      render
    };
  }
  if (navigator.maxTouchPoints > 0 || matchMedia('(pointer: coarse)').matches) enable();
  else window.addEventListener('touchstart', enable, {once: true, passive: true});
})();
