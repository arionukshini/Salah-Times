import { colors } from '@/theme';

/** The colors of the reader. The place in this list is what the settings remember, the same as on Windows. */
export const THEMES = [
  { albanian: 'Nata', english: 'Night', color: colors.accent, light: 0.14 },
  { albanian: 'Vjollca', english: 'Violet', color: '#7C4DF0', light: 0.42 },
  { albanian: 'Qelibari', english: 'Amber', color: '#D96B16', light: 0.36 },
  { albanian: 'Trëndafili', english: 'Rose', color: '#D82E72', light: 0.36 },
  { albanian: 'Gjethja', english: 'Leaf', color: '#149A6B', light: 0.36 },
];

export type Theme = (typeof THEMES)[number];

export const themeOf = ({ theme }: { theme: number }) => THEMES[theme] ?? THEMES[0];
