/** "2026-11-27" -> "27 Nov 2026" (dates from the API are plain yyyy-MM-dd, so no timezone shift). */
export function formatDate(value: string | null | undefined): string {
  if (!value) return '';
  const [y, m, d] = value.slice(0, 10).split('-').map(Number);
  if (!y || !m || !d) return value;
  return new Date(y, m - 1, d).toLocaleDateString(undefined, { day: 'numeric', month: 'short', year: 'numeric' });
}

/** Today as yyyy-MM-dd in the user's own timezone. */
export function today(): string {
  const now = new Date();
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${now.getFullYear()}-${pad(now.getMonth() + 1)}-${pad(now.getDate())}`;
}

export function joinParts(parts: (string | null | undefined | false)[], sep = ' • '): string {
  return parts.filter(Boolean).join(sep);
}

export const supportTypeLabel = (value: string) => (value === 'SinglePost' ? 'Single posts' : value);
