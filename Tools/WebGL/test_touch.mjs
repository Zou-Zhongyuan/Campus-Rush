// Run against the compiled Pages directory served over HTTP. No Unity test
// hooks or clock changes. Use --full to play the entire opening shift.
import { chromium } from 'playwright-core';
import assert from 'node:assert/strict';

const url = process.argv.find(arg => /^https?:/.test(arg)) || 'http://127.0.0.1:8000/';
const browser = await chromium.launch({channel: process.env.CHROME_CHANNEL || 'chrome',
  headless: true, args: ['--mute-audio', '--enable-webgl']});
try {
  const page = await browser.newPage({viewport: {width: 390, height: 844},
    isMobile: true, hasTouch: true, deviceScaleFactor: 2});
  const errors = [];
  page.on('pageerror', e => errors.push(e.message));
  page.on('console', m => {
    if (m.type() === 'error' || /Exception:|RuntimeError/.test(m.text())) errors.push(m.text());
  });
  const button = id => page.locator(`#dock [data-id="${id}"]`);
  const view = name => page.locator(`#dock[data-view="${name}"]`).waitFor();
  const tap = id => button(id).tap();
  const canvas = page.locator('#game');
  await page.goto(url, {timeout: 60000});
  await page.locator('#dock[data-view="Title"]').waitFor({timeout: 90000});
  await tap(400);
  await page.locator('#dock[lang=zh-Hans]').waitFor();
  await tap(301);
  await view('Logbook');
  await tap(301);
  await view('Brief');
  await tap(302);
  await view('Run');

  for (const [width, height] of [[320,568],[390,844],[568,320],[844,390],[820,1180],[1180,820],[390,844]]) {
    await page.setViewportSize({width, height});
    await page.waitForTimeout(450);
    const fits = await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth &&
      ['#game','#dock'].every(selector => {
        const el = document.querySelector(selector);
        const r = el.getBoundingClientRect();
        return r.top >= 0 && r.bottom <= innerHeight + 1 && el.clientHeight >= el.scrollHeight - 1;
      }));
    assert.ok(fits, `Controls clipped at ${width} × ${height}`);
  }
  const box = await canvas.boundingBox();
  const point = (x, y) => ({x: box.x + x * box.width / 1280, y: box.y + y * box.height / 800});
  const cdp = await page.context().newCDPSession(page);
  async function touch(type, ...points) {
    await cdp.send('Input.dispatchTouchEvent', {type,
      touchPoints: points.map(([x, y], i) => ({...point(x, y), id: i + 1}))});
    await page.waitForTimeout(70);
  }
  for (const interrupt of ['cancel', 'second finger', 'off map']) {
    await touch('touchStart', [1042, 160]);
    if (interrupt === 'cancel') await touch('touchCancel');
    else {
      if (interrupt === 'second finger') await touch('touchStart', [1042, 160], [846, 165]);
      else await touch('touchMove', [1042, 830]);
      await touch('touchEnd');
    }
    await page.waitForTimeout(350);
    assert.equal(await page.locator('#orders button').count(), 3, interrupt);
    assert.ok(await button(201).isDisabled(), interrupt);
  }

  // Single-tap D5. Sweep Lulu across both D1 bubbles in one continuous drag.
  const d5 = point(1042, 162);
  await page.touchscreen.tap(d5.x, d5.y);
  await button(3).waitFor({state: 'detached'});
  await touch('touchStart', [775, 729]);
  await touch('touchMove', [832, 360]);
  await touch('touchMove', [846, 166]);
  await touch('touchMove', [947, 166]);
  await touch('touchEnd');
  await page.locator('#orders:empty').waitFor({state: 'attached'});
  assert.match(await button(102).innerText(), /2\/2/);
  assert.equal(await page.evaluate(() => scrollY), 0);
  await tap(206);
  await view('Pause');
  await tap(301);
  await view('Run');
  console.log('Layout, interruptions, tap, drag, pause and resume passed.');

  if (process.argv.includes('--full')) {
    for (const ids of [[4, 5], [6], [7, 8]]) {
      for (const id of ids) await tap(id);
      await tap(201);
      await button(ids[0]).waitFor({state: 'detached'});
      console.log('Sent', ids.join(' + '));
    }
    // The final batch can cross two star thresholds as the shift ends.
    let upgrades = 0;
    while (true) {
      await page.locator('#dock:is([data-view="Perks"],[data-view="Results"])').waitFor({timeout: 65000});
      if (await page.locator('#dock').getAttribute('data-view') === 'Results') break;
      const choice = button(301);
      const old = await choice.elementHandle();
      console.log('Upgrade', await choice.innerText());
      await choice.tap();
      await page.waitForFunction(el => !el.isConnected, old);
      upgrades++;
    }
    assert.ok(upgrades > 0);
    console.log('Finished', await page.locator('#dock').innerText());
    await tap(303);
    await view('Brief');
    assert.match(await page.locator('#readout').innerText(), /午餐高峰/);
  }
  assert.deepEqual(errors, []);
} finally {
  await browser.close();
}
