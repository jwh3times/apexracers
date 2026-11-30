import { createContext, useContext } from 'react';

export interface FeatureFlagContextValue {
  isEnabled: (key: string) => boolean;
  ready: boolean;
}

export const FeatureFlagContext = createContext<FeatureFlagContextValue>({
  isEnabled: () => false,
  ready: false,
});

export function useFeatureFlags(): FeatureFlagContextValue {
  return useContext(FeatureFlagContext);
}

export function useFeatureFlag(key: string): boolean {
  return useFeatureFlags().isEnabled(key);
}

export type IracingProvenance = 'demo' | 'real';

export interface IracingSurface {
  ready: boolean;
  /** Demo when `iracing-demo` is on (it wins when both are); Real when only `iracing-live` is. */
  provenance: IracingProvenance | null;
  /** The Series, Schedule, Car and Track catalog, served under either provenance. */
  catalog: boolean;
  /**
   * Every legacy Driver surface — standings, race detail, leaderboards, Rivals, compare,
   * percentile, analytics and the rest. Demo-only: under Real the server withdraws or fences
   * them because their shapes carry other Drivers' Customer IDs (#590).
   */
  driverData: boolean;
}

export function useIracingSurface(): IracingSurface {
  const { isEnabled, ready } = useFeatureFlags();
  const live = isEnabled('iracing-live');
  const demo = isEnabled('iracing-demo');
  const provenance: IracingProvenance | null = demo ? 'demo' : live ? 'real' : null;
  return { ready, provenance, catalog: provenance !== null, driverData: provenance === 'demo' };
}
