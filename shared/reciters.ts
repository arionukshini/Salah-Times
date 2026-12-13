// The recordings are not in the app yet. When they are ready, recitationUrl is the place
// to fill in: it returns the file, and the apps show "së shpejti" while it is null.
import reciters from './data/reciters.json';

export const RECITERS = reciters;
export type Reciter = (typeof RECITERS)[number];

export function recitationUrl(_reciter: string, _surah: number): string | null {
  return null;
}
