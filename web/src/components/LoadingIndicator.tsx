type LoadingIndicatorProps = {
  /** What is loading, read aloud and shown at full contrast. */
  label: string;
  /** The label's typography, color and spacing. Replaces the dim body style. */
  className?: string;
};

const DEFAULT_STYLE = 'text-body-fluid text-on-surface-variant';

/**
 * A loading message: a static label beside a small pulsing dot. The label never fades, because
 * pulsing dim text takes it below WCAG AA contrast for part of every cycle (#671). The dot is
 * decorative and stops for anyone who prefers reduced motion. An `<output>` (implicit role
 * `status`, a polite live region), so it is valid wherever phrasing content is.
 */
export default function LoadingIndicator({
  label,
  className = DEFAULT_STYLE,
}: LoadingIndicatorProps) {
  return (
    <output className={`inline-flex items-center gap-2 ${className}`}>
      <span
        aria-hidden="true"
        className="size-[0.45em] shrink-0 rounded-full bg-primary-container animate-pulse motion-reduce:animate-none"
      />
      <span>{label}</span>
    </output>
  );
}
