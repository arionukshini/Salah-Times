import surahs from '@shared/data/surahs.json';
import type { Reciter } from '@shared/reciters';

import { getSettings, useSettings, type Settings } from '@/hooks/use-settings';
import type { Recitation } from '@/recitations/list';

export type Surah = (typeof surahs)[number];

/** The app is in Albanian, and each part of it can be switched to English on its own. */
export function textsFor(settings: Settings) {
  const say = (albanian: string, english: string) => (settings.englishText ? english : albanian);
  const quran = (albanian: string, english: string) => (settings.englishQuran ? english : albanian);
  return {
    say,
    surah: (surah: Surah) => quran(surah.name, `Surah ${surah.english}`),
    surahNote: (surah: Surah) =>
      say(`${surah.ayahs} ajete, ${surah.place}`, `${surah.ayahs} ayahs, ${surah.place === 'Mekë' ? 'Mecca' : 'Medina'}`),
    reciter: (reciter: Reciter) => quran(reciter.name, reciter.english),
    country: (reciter: Reciter) => say(reciter.country, reciter.countryEnglish),
    recitation(item: Recitation) {
      const { name, detail } = settings.englishQuran ? item.english : item.albanian;
      const reciter = item.reciter === 'Unknown Qari' ? quran('Recitues i panjohur', 'Unknown Qari') : item.reciter;
      return { name, detail, full: detail ? `${name} (${detail})` : name, reciter };
    },
    album: quran('Kurani', 'Quran'),
  };
}

export type Texts = ReturnType<typeof textsFor>;

export const useTexts = () => textsFor(useSettings());
export const texts = () => textsFor(getSettings());

export function clock(seconds: number) {
  const whole = Math.max(0, Math.floor(seconds));
  const two = (value: number) => String(value).padStart(2, '0');
  const minutes = Math.floor(whole / 60);
  return minutes >= 60 ? `${Math.floor(minutes / 60)}:${two(minutes % 60)}:${two(whole % 60)}` : `${minutes}:${two(whole % 60)}`;
}

export function size(bytes: number) {
  return bytes >= 1e9 ? `${(bytes / 1e9).toFixed(1)} GB` : `${Math.max(1, Math.round(bytes / 1e6))} MB`;
}

/** "El-Fet'h" and "elfeth" are the same when searching. */
export function plain(text: string) {
  return text.normalize('NFD').toLowerCase().replace(/[^a-z0-9]/g, '');
}
