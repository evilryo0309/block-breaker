import assert from 'node:assert/strict';
import { test } from 'node:test';
import { pickTarget } from '../pilot.mjs';

const falling = { width: 390, height: 844, left: 0, right: 390, paddle: [195, 694, 46], held: false, ball: [100, 500, 0, 1], bricks: [[100, 150]] };

test('it goes under a ball that falls straight down', () => {
  const target = pickTarget(falling);
  assert.ok(Math.abs(target - 100) < 46, `went to ${target}`);
});

test('it counts the bounce off a wall on the way down', () => {
  // 194 to the left on the way down. The ball turns 7 from the wall, so it lands at 14 + 194 - 100 = 108.
  const target = pickTarget({ ...falling, ball: [100, 500, -0.7071, 0.7071] });
  assert.ok(Math.abs(target - 108) < 46, `went to ${target}`);
});

test('it meets the ball with the side that sends it to a brick', () => {
  assert.ok(pickTarget({ ...falling, ball: [195, 500, 0, 1], bricks: [[60, 250]] }) > 205, 'the ball has to land left of its middle');
  assert.ok(pickTarget({ ...falling, ball: [195, 500, 0, 1], bricks: [[330, 250]] }) < 185, 'the ball has to land right of its middle');
});

test('it stays below a ball that flies up', () => {
  assert.equal(pickTarget({ ...falling, ball: [300, 400, 0.5, -0.87] }), 300);
});
