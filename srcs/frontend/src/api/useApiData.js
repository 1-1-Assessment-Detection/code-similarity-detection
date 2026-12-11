import { useEffect, useState } from 'react';

const POLL_INTERVAL_MS = 3000;
const loadingState = { data: null, error: null, loading: true };

/**
 * Loads data with `load()` whenever `deps` change and, while `shouldPoll(data)` is true, again every few seconds.
 * Data from a previous load stays visible during a reload, so polling does not make the page flicker.
 */
export function useApiData(load, deps, shouldPoll = () => false) {
  const key = JSON.stringify(deps);
  const [state, setState] = useState({ key, ...loadingState });
  const [version, setVersion] = useState(0);

  useEffect(() => {
    let active = true;
    setState((current) => (current.key === key ? { ...current, loading: true } : { key, ...loadingState }));
    load().then(
      (data) => active && setState({ key, data, error: null, loading: false }),
      (error) => active && setState((current) => ({ key, data: current.key === key ? current.data : null, error, loading: false })),
    );
    return () => {
      active = false;
    };
    // `load` is recreated on every render; `key` captures everything it depends on.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [key, version]);

  const current = state.key === key ? state : loadingState;
  const polling = current.data !== null && !current.error && shouldPoll(current.data);

  useEffect(() => {
    if (!polling) return undefined;
    const timer = setTimeout(() => setVersion((value) => value + 1), POLL_INTERVAL_MS);
    return () => clearTimeout(timer);
  }, [polling, current.data]);

  return { data: current.data, error: current.error, loading: current.loading, reload: () => setVersion((value) => value + 1) };
}
