// Decides where the paddle should go, from the state the game shares under ?probe. Units are the game's field units.
const BALL = 7;
/** The angle from straight up at the very end of the paddle, as the rules set it. */
const WIDEST = Math.PI / 3;
/** The pilot looks 15 times a second, so it keeps the ball away from the ends of the paddle. */
const SAFE = 0.6;

function landing({ ball: [x, y, directionX, directionY], paddle: [, line], left, right }) {
  const room = right - left - BALL * 2;
  const far = Math.abs(x - left - BALL + ((line - BALL - y) * directionX) / directionY) % (room * 2);
  return left + BALL + (far > room ? room * 2 - far : far);
}

/** The x for the middle of the paddle. */
export function pickTarget(state) {
  const { ball, paddle: [, line, half], bricks } = state;
  if (state.held || ball[3] <= 0) return ball[0];
  const at = landing(state);
  const places = bricks.map(([x, y]) => Math.atan2(x - at, line - y) / WIDEST).filter((place) => Math.abs(place) <= SAFE);
  // The brick furthest to one side, so the ball does not go straight up and down.
  const place = places.reduce((widest, next) => (Math.abs(next) > Math.abs(widest) ? next : widest), 0);
  return at - place * half;
}
