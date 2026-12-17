'use strict';
const files = /* BUILD_FILES */ null;
const canvas = document.getElementById('game');
const stage = document.getElementById('stage');
const loader = document.getElementById('loader');
const statusText = document.getElementById('status');
const progress = document.getElementById('bar');
const retry = document.getElementById('retry');
const fullscreen = document.getElementById('fullscreen');

function failed(reason) {
  console.error(reason);
  loader.hidden = false;
  progress.hidden = true;
  retry.hidden = false;
  fullscreen.disabled = true;
  statusText.textContent = '游戏未能启动。请检查网络和 WebGL 2 支持，或使用下方的桌面版。';
}
retry.addEventListener('click', () => location.reload());
canvas.addEventListener('pointerdown', () => canvas.focus({ preventScroll: true }));
canvas.addEventListener('contextmenu', e => e.preventDefault());
if (!document.fullscreenEnabled) fullscreen.hidden = true;
fullscreen.addEventListener('click', async () => {
  try {
    await stage.requestFullscreen();
    canvas.focus({ preventScroll: true });
  } catch {
    fullscreen.hidden = true;
  }
});
const script = document.createElement('script');
script.src = files.loader;
script.onerror = () => failed('Unity loader unavailable');
script.onload = async () => {
  try {
    await createUnityInstance(canvas, {
      dataUrl: files.data,
      frameworkUrl: files.framework,
      codeUrl: files.wasm,
      companyName: 'CampusRushStudio',
      productName: 'Campus Rush',
      productVersion: files.version,
      devicePixelRatio: Math.min(window.devicePixelRatio || 1, 1.5),
      showBanner(message, type) {
        if (type === 'error') failed(message);
        else console.warn(message);
      }
    }, value => {
      progress.value = value;
      statusText.textContent = value < 0.9
        ? '正在加载校园地图　' + Math.round(value * 100) + '%'
        : '正在准备第一班车…';
    });
    if (!retry.hidden) return;
    loader.hidden = true;
    fullscreen.disabled = false;
    if (!location.hash && document.activeElement === document.body) canvas.focus({preventScroll:true});
  } catch (error) {
    failed(error);
  }
};
document.head.append(script);
