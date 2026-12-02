export function formatLapTime(seconds: number): string {
  let mins = Math.floor(seconds / 60);
  let secs = (seconds % 60).toFixed(3);
  // Rounding the remainder can reach a whole minute (59.9999 -> "60.000"): carry it into the
  // minutes so the time reads 1:00.000, not 0:60.000. Every other value rounds as before.
  if (secs === '60.000') {
    mins += 1;
    secs = '0.000';
  }
  return `${mins}:${secs.padStart(6, '0')}`;
}
