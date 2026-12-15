import { useEffect, useState } from 'react';

/** True once it stays true for a moment, so that a spinner does not flash. */
export function useLate(value: boolean, wait = 400) {
  const [late, setLate] = useState(false);
  useEffect(() => {
    if (!value) return;
    const timer = setTimeout(() => setLate(true), wait);
    return () => {
      clearTimeout(timer);
      setLate(false);
    };
  }, [value, wait]);
  return value && late;
}
