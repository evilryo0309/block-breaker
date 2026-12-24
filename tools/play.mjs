// Plays the web build in headless Chrome with real touches on a 390 px phone, or as a computer player with --keys or
// --mouse. It checks that the title explains those controls, clears levels, then only launches the balls until the game
// is over and turns the phone on that screen. It fails on any console error.
//
//   node tools/play.mjs <buildDir> [--keys | --mouse] [--levels 1] [--lang en] [--size 390x844] [--scale 1] [--calm]
//                       [--pictures <dir>] [--record <dir>]
//
// --record saves every frame with its time. ffmpeg turns that into a film:
//   ffmpeg -f concat -i <dir>/frames.txt -vf fps=20 play.gif
import { mkdirSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { parseArgs } from 'node:util';
import { filmList } from './film.mjs';
import { pickTarget } from './pilot.mjs';
import { openPage, sleep } from './web-smoke.mjs';

const LOOK_EVERY_MS = 60;
const TRIES = 6;
/** A wide page under this many pixels high is too low for the game, as in Field.TooLow. */
const LOWEST_WIDE = 480;
const LOSE_WITHIN_MS = 180_000;
/** How far off the target a paddle moved with the keys may stop, in field units. */
const NEAR = 14;
/** Broken bricks between two pictures of a level. */
const BRICKS_PER_PICTURE = 6;
const KEYS = { Space: [' ', 32], ArrowLeft: ['ArrowLeft', 37], ArrowRight: ['ArrowRight', 39] };

const { positionals: [buildDir], values: options } = parseArgs({
  allowPositionals: true,
  options: {
    keys: { type: 'boolean', default: false },
    mouse: { type: 'boolean', default: false },
    levels: { type: 'string', default: '1' },
    lang: { type: 'string', default: 'zh' },
    size: { type: 'string' },
    scale: { type: 'string', default: '1' },
    calm: { type: 'boolean', default: false },
    pictures: { type: 'string' },
    record: { type: 'string' },
  },
});
if (!buildDir) {
  console.error('usage: node tools/play.mjs <buildDir> [--keys | --mouse] [--levels 1] [--pictures <dir>] [--record <dir>]');
  process.exit(2);
}

const mobile = !options.keys && !options.mouse;
let [width, height] = (options.size ?? (mobile ? '390x844' : '1440x900')).split('x').map(Number);
const screenNow = () => ({ width, height, deviceScaleFactor: Number(options.scale), mobile });
const page = await openPage(buildDir, { readyText: '[unity-web] ready', query: `?probe&lang=${options.lang}`, screen: screenNow() });

const state = async () => JSON.parse((await page.evaluate('window.gameState')) ?? 'null');
const say = (text) => console.log(text);

async function until(what, test, timeoutMs) {
  const deadline = Date.now() + timeoutMs;
  for (;;) {
    const now = await state();
    if (now && test(now)) return now;
    if (Date.now() > deadline) throw new Error(`Waited ${timeoutMs / 1000} s for ${what}. The game says ${JSON.stringify(now)}`);
    await sleep(LOOK_EVERY_MS);
  }
}

/** Says which fingers are on the glass after the event, by where they are. */
const touch = (type, ...fingers) => page.send('Input.dispatchTouchEvent', {
  type,
  touchPoints: fingers.map((x, id) => ({ x, y: height * 0.86, id })),
});

/** A second thumb that taps while the first still steers. */
async function otherThumb() {
  await touch('touchStart', width / 2, width * 0.8);
  await sleep(80);
  await touch('touchEnd', width / 2);
}

/** A finger that lands and lifts before the next frame. Unity then runs a frame inside its touch handler. */
const quickTap = () => page.evaluate(`(() => {
  const canvas = document.querySelector('canvas')
  const finger = new Touch({ identifier: 9, target: canvas, clientX: ${width / 2}, clientY: ${height * 0.86} })
  const send = (type, touches) => canvas.dispatchEvent(new TouchEvent(type, { touches, targetTouches: touches, changedTouches: [finger], bubbles: true, cancelable: true }))
  send('touchstart', [finger])
  send('touchend', [])
})()`);

/** Where a place in the field is on the page. The field is as high as the page, or as wide. */
function pageX(now, x) {
  const scale = Math.min(width / now.width, height / now.height);
  return width / 2 + (x - now.width / 2) * scale;
}

let fingerDown = false;
const finger = {
  name: 'touch',
  explained: /Drag to move|左右拖曳移動/,
  press() {
    fingerDown = true;
    return touch('touchStart', width / 2);
  },
  aim: (now, x) => touch('touchMove', pageX(now, x)),
  async letGo() {
    if (fingerDown) await touch('touchEnd');
    fingerDown = false;
  },
};

const key = (type, code) => page.send('Input.dispatchKeyEvent', { type, code, key: KEYS[code][0], windowsVirtualKeyCode: KEYS[code][1] });
let arrow = null;
async function steer(next) {
  if (next === arrow) return;
  if (arrow) await key('keyUp', arrow);
  if (next) await key('keyDown', next);
  arrow = next;
}
const keyboard = {
  name: 'the keys',
  explained: /← → to move.* space to launch|← → 移動.*空白鍵發球/,
  press: () => key('keyDown', 'Space'),
  aim: (now, x) => steer(Math.abs(x - now.paddle[0]) < NEAR ? null : x < now.paddle[0] ? 'ArrowLeft' : 'ArrowRight'),
  async letGo() {
    await steer(null);
    await key('keyUp', 'Space');
  },
};

let mouseX = width / 2;
const mouse = (type, more = {}) => page.send('Input.dispatchMouseEvent', { type, x: mouseX, y: height * 0.8, ...more });
const cursor = {
  name: 'the mouse',
  explained: /Mouse .*to move, click|滑鼠.*移動 點一下/,
  press: () => mouse('mousePressed', { button: 'left', buttons: 1, clickCount: 1 }),
  aim(now, x) {
    mouseX = pageX(now, x);
    return mouse('mouseMoved');
  },
  letGo: () => mouse('mouseReleased', { button: 'left', clickCount: 1 }),
};
const hands = options.keys ? keyboard : options.mouse ? cursor : finger;

async function tap() {
  await hands.press();
  await sleep(80);
  await hands.letGo();
}

async function picture(name) {
  if (options.pictures) await page.screenshot(join(options.pictures, `${name}.png`));
}

/** Launches the ball and keeps it in play until the level ends, and gives the state it ended in. */
async function playLevel(level) {
  let now = await state();
  let snapped = 0;
  while (now.step === 'Playing' && now.level === level) {
    if (now.held) {
      await hands.letGo();
      await hands.press();
    }
    await hands.aim(now, pickTarget(now));
    if (options.pictures && now.down >= BRICKS_PER_PICTURE * (snapped + 1)) await picture(`level-${level + 1}-${++snapped}`);
    await sleep(LOOK_EVERY_MS);
    now = await state();
  }
  await hands.letGo();
  return now;
}

/** Only launches the balls, and lets each one fall. */
async function lose() {
  const from = Date.now();
  let now = await state();
  while (now.step !== 'Lost') {
    if (Date.now() - from > LOSE_WITHIN_MS) throw new Error(`Not lost after ${LOSE_WITHIN_MS / 1000} s. The game says ${JSON.stringify(now)}`);
    if (now.step === 'Playing' && now.held) await (mobile ? quickTap() : tap());
    await sleep(LOOK_EVERY_MS);
    now = await state();
  }
  say(`stood still: game over after ${((Date.now() - from) / 1000).toFixed(1)} s with ${now.balls} balls left`);
}

async function clear(level) {
  for (let attempt = 1; attempt <= TRIES; attempt++) {
    const end = await playLevel(level);
    if (end.step !== 'Lost') return end;
    say(`level ${level + 1}: lost try ${attempt}, playing it again`);
    await sleep(1200);
    await tap();
    await until('the level to start again', (now) => now.step === 'Playing', 3000);
  }
  throw new Error(`Level ${level + 1} was not cleared in ${TRIES} tries`);
}

/** The end screen stays until the player taps, so it has to be there again after the phone was turned away and back. */
async function turnThePhone() {
  for (const name of ['lost-turned', 'lost-turned-back']) {
    [width, height] = [height, width];
    await page.resize(screenNow());
    const paused = width > height && height < LOWEST_WIDE ? 'Upright' : null;
    await until('the end screen to answer the turned phone', (now) => now.step === 'Lost' && now.paused === paused && now.width > now.height === width > height, 2000);
    await sleep(300);
    await picture(name);
  }
  say('the end screen is right after each turn');
}

async function record(dir) {
  mkdirSync(dir, { recursive: true });
  const frames = [];
  page.listen((method, { data, metadata, sessionId }) => {
    if (method !== 'Page.screencastFrame') return;
    const file = `${String(frames.length).padStart(5, '0')}.png`;
    writeFileSync(join(dir, file), Buffer.from(data, 'base64'));
    frames.push({ file, at: metadata.timestamp });
    // The last frames can arrive after the page has closed.
    page.send('Page.screencastFrameAck', { sessionId }).catch(() => {});
  });
  await page.send('Page.startScreencast', { format: 'png' });
  return async () => {
    await page.send('Page.stopScreencast');
    writeFileSync(join(dir, 'frames.txt'), filmList(frames));
    say(`${frames.length} frames in ${dir}`);
  };
}

try {
  if (options.pictures) mkdirSync(options.pictures, { recursive: true });
  if (options.calm) await page.send('Emulation.setEmulatedMedia', { features: [{ name: 'prefers-reduced-motion', value: 'reduce' }] });
  if (!(await page.waitUntilReady(60_000))) throw new Error('The page never became ready');
  const { howTo } = await until('the title', (now) => now.step === 'Title', 5000);
  await sleep(1500);
  await picture('title');
  if (!hands.explained.test(howTo)) throw new Error(`The title does not explain how to play with ${hands.name}. It says "${howTo}"`);
  const stopRecording = options.record && (await record(options.record));

  await hands.press();
  await until(`${hands.name} to start the game`, (now) => now.step === 'Playing' && now.level === 0, 3000);
  say(`started by ${hands.name}, after reading "${howTo}"`);
  if (mobile) {
    await otherThumb();
    await until('the other thumb to launch the ball', (now) => !now.held, 3000);
  }

  const levels = Number(options.levels);
  let end;
  for (let level = 0; level < levels; level++) {
    end = await clear(level);
    if (!(end.score > 0)) throw new Error('The score did not move');
    say(`level ${level + 1}: cleared with ${end.score} points and ${end.balls} balls left`);
    await sleep(1400);
    await picture(`level-${level + 1}-cleared`);
    if (end.step === 'Won') break;
    await until('the next level', (now) => now.step === 'Playing' && now.level === level + 1, 6000);
  }

  if (end.step !== 'Won') {
    await lose();
    await sleep(1500);
    await picture('lost');
    if (mobile && !options.record) await turnThePhone();
  }
  if (stopRecording) await stopRecording();
  if (page.errors.length) throw new Error(`${page.errors.length} console errors`);
  say('zero console errors');
} catch (error) {
  console.error(error.message);
  for (const line of page.errors) console.error(`console error: ${line}`);
  process.exitCode = 1;
} finally {
  await page.close();
}
