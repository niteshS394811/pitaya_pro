import { useCallback, useEffect, useRef, useState, type DependencyList } from 'react';
import { ApiError } from '../api/client';

export interface Resource<T> {
  data: T | undefined;
  error: ApiError | null;
  loading: boolean;
  reload: () => Promise<void>;
  /** Updates the loaded data in place (e.g. add a just-created item) without reloading. */
  mutate: (update: (current: T) => T) => void;
}

/** Loads data from the API, re-running when deps change. Ignores responses that arrive after a newer request. */
export function useResource<T>(load: () => Promise<T>, deps: DependencyList): Resource<T> {
  const [data, setData] = useState<T>();
  const [error, setError] = useState<ApiError | null>(null);
  const [loading, setLoading] = useState(true);
  const requestId = useRef(0);

  const run = useCallback(load, deps);

  const reload = useCallback(async () => {
    const id = ++requestId.current;
    setLoading(true);
    setError(null);
    try {
      const result = await run();
      if (id === requestId.current) setData(result);
    } catch (e) {
      if (id === requestId.current) {
        setError(e instanceof ApiError ? e : new ApiError(0, String(e)));
      }
    } finally {
      if (id === requestId.current) setLoading(false);
    }
  }, [run]);

  useEffect(() => {
    void reload();
  }, [reload]);

  const mutate = useCallback((update: (current: T) => T) => setData((d) => (d === undefined ? d : update(d))), []);

  return { data, error, loading, reload, mutate };
}
