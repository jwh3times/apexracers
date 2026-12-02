import { describe, expect, it } from 'vitest';
import { formatLapTime } from './lapTime';

describe('formatLapTime', () => {
  it('formats minutes unpadded and seconds as two digits with three decimals', () => {
    expect(formatLapTime(0)).toBe('0:00.000');
    expect(formatLapTime(5.1)).toBe('0:05.100');
    expect(formatLapTime(92.3456)).toBe('1:32.346');
  });

  it('rounds a sub-millisecond remainder to the nearest millisecond', () => {
    expect(formatLapTime(92.3451)).toBe('1:32.345');
    // A half-millisecond tie keeps the long-standing toFixed result; the carry fix changes no
    // other digit.
    expect(formatLapTime(185.3175)).toBe('3:05.317');
  });

  it('keeps counting minutes past the hour rather than adding an hours field', () => {
    expect(formatLapTime(3600)).toBe('60:00.000');
  });

  it('carries seconds that round up to a whole minute into the minutes', () => {
    expect(formatLapTime(59.9999)).toBe('1:00.000');
    expect(formatLapTime(119.9996)).toBe('2:00.000');
  });

  it('does not carry a remainder that stays below a whole minute', () => {
    expect(formatLapTime(59.9994)).toBe('0:59.999');
  });
});
