/**
 * Presentation helpers. All pure, all synchronous — nothing here touches the
 * DOM or Angular, so they are trivially testable.
 */

const MONTHS = [
  'Jan',
  'Feb',
  'Mar',
  'Apr',
  'May',
  'Jun',
  'Jul',
  'Aug',
  'Sep',
  'Oct',
  'Nov',
  'Dec',
];

/**
 * Formats an API date as "Oct 24, 2025".
 *
 * The API sends DateTime with no zone designator ("2025-11-01T00:00:00").
 * `new Date(...)` reads that as local time, which is harmless, but round-tripping
 * it through toISOString or any UTC-based formatter shifts it a day for anyone
 * behind GMT. So the date part is sliced off the string and never converted.
 */
export function formatDate(value: string | null | undefined): string {
  if (!value) {
    return '—';
  }

  const [datePart] = value.split('T');
  const [year, month, day] = datePart.split('-').map(Number);

  if (!year || !month || !day) {
    return '—';
  }

  return `${MONTHS[month - 1]} ${String(day).padStart(2, '0')}, ${year}`;
}

/** "2025-11-01T00:00:00" -> "2025-11-01", for <input type="date">. */
export function toDateInputValue(value: string): string {
  return value.split('T')[0] ?? '';
}

/**
 * ISRC display form: USABC1234502 -> US-ABC-12-34502.
 * Returns the input untouched if it is not the expected 12 characters, so a
 * value the server accepted but this function did not expect still renders.
 */
export function formatIsrc(isrc: string): string {
  if (!isrc || isrc.length !== 12) {
    return isrc ?? '';
  }

  return [isrc.slice(0, 2), isrc.slice(2, 5), isrc.slice(5, 7), isrc.slice(7)].join('-');
}

/** FNV-1a. Small, stable, and enough to spread strings across a hue circle. */
function hash(value: string): number {
  let h = 0x811c9dc5;

  for (let i = 0; i < value.length; i++) {
    h ^= value.charCodeAt(i);
    h = Math.imul(h, 0x01000193);
  }

  return h >>> 0;
}

/**
 * Cover art the API does not have.
 *
 * There is no artwork anywhere in the domain, and inventing an image URL would
 * mean an app that only looks right with a network connection. Instead each
 * track gets a gradient derived from its ISRC, so the same track always renders
 * identically and no two adjacent rows collide.
 */
export function artworkGradient(seed: string): string {
  const h = hash(seed);

  const hue = h % 360;
  const hue2 = (hue + 40 + (h % 50)) % 360;
  const angle = 115 + (h % 60);

  return (
    `linear-gradient(${angle}deg, ` +
    `oklch(58% 0.19 ${hue}) 0%, ` +
    `oklch(38% 0.14 ${hue2}) 55%, ` +
    `oklch(22% 0.07 ${hue2}) 100%)`
  );
}

/** Pluralises a count: (1, 'DSP') -> "1 DSP", (3, 'DSP') -> "3 DSPs". */
export function plural(count: number, noun: string, suffix = 's'): string {
  return `${count} ${noun}${count === 1 ? '' : suffix}`;
}
