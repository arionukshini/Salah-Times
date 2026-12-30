import 'expo-sqlite/localStorage/install';

import { useEffect } from 'react';

import Native from '@modules/recitations';
import hosting from '@shared/data/hosting.json';

import { MOST_TRANSLATIONS, type ReaderSettings } from '@/quran/reader-settings';
import { verseAt, type Verse } from '@/quran/verses';
import { createStore, recall, useStore } from '@/store';

export const TRANSLATIONS = [
  { id: 20, language: 'English', name: 'Saheeh International' },
  { id: 85, language: 'English', name: 'Abdel Haleem' },
  { id: 84, language: 'English', name: 'Taqi Usmani' },
  { id: 89, language: 'Shqip', name: 'Sherif Ahmeti' },
  { id: 88, language: 'Shqip', name: 'Hasan Nahi' },
];

export type Translation = (typeof TRANSLATIONS)[number];

/** What is shown under a verse. The translations are by their number. */
type VerseTexts = { ayah: number; transliteration: string; texts: Record<string, string> };

const AT_ONCE = 50; // what the server gives
// Quran.com allows to keep them for a week: a day on our server, and the rest here.
const FRESH = 6 * 86_400_000;
const KEY = 'texts';

/** Fifty verses at a time, so a surah that was opened also works without internet. */
const parts = createStore<{ loaded: Record<string, VerseTexts[] | undefined>; offline: boolean }>({ loaded: {}, offline: false });
const asked = new Set<string>();

/** When each part came that is on the phone. */
let kept: Record<string, number> | undefined;

/** The ones the user wants to see, in that order. */
export const chosenTranslations = ({ translation, translations }: ReaderSettings) =>
  translation
    ? translations.map((id) => TRANSLATIONS.find((item) => item.id === id)).filter((item) => item !== undefined).slice(0, MOST_TRANSLATIONS)
    : [];

/** The texts of a verse, or undefined until they are there. Gets the ones that come after it early. */
export function useMeaning(verse: Verse, settings: ReaderSettings) {
  const wanted = settings.transliteration || chosenTranslations(settings).length > 0;
  const ids = idsOf(settings);
  const key = keyOf(verse, ids);
  const later = keyOf(verseAt(verse.index + 10), ids);
  const part = useStore(parts, ({ loaded }) => loaded[key]);
  const offline = useStore(parts, (value) => value.offline);

  useEffect(() => {
    if (!wanted) return;
    void load(key).then(() => load(later));
    const network = Native.addListener('onNetwork', ({ online }) => online && void load(key));
    return () => network.remove();
  }, [wanted, key, later]);

  return { texts: wanted ? part?.find(({ ayah }) => ayah === verse.ayah) : undefined, offline: wanted && !part && offline };
}

/** "2/1/20,89": the surah, the part of it and the translations, in the same order for the same ones. */
const keyOf = ({ surah, ayah }: Verse, ids: number[]) => `${surah.number}/${Math.ceil(ayah / AT_ONCE)}/${ids.join(',')}`;

function idsOf({ translations }: ReaderSettings) {
  const ids = translations.filter((id) => TRANSLATIONS.some((item) => item.id === id)).slice(0, MOST_TRANSLATIONS);
  // The transliteration comes with them, so there is always one.
  return ids.length > 0 ? ids.sort((a, b) => a - b) : [TRANSLATIONS[0].id];
}

async function load(key: string) {
  if (parts.get().loaded[key] || asked.has(key)) return;
  asked.add(key);
  const texts = fromPhone(key) ?? (await request(key));
  asked.delete(key);
  if (texts) parts.set({ loaded: { ...parts.get().loaded, [key]: texts }, offline: false });
  else parts.set({ offline: true });
}

function fromPhone(key: string): VerseTexts[] | null {
  if (!kept) cleanUp();
  if (!kept?.[key] || Date.now() - kept[key] >= FRESH) return null;
  try {
    return JSON.parse(localStorage.getItem(`${KEY}/${key}`) ?? 'null');
  } catch {
    return null;
  }
}

/** Removes what is too old. Also called when the app starts, since the Quran may not be opened for weeks. */
export function cleanUp() {
  const all = recall<Record<string, number>>(KEY, {});
  kept = Object.fromEntries(Object.entries(all).filter(([, at]) => Date.now() - at < FRESH));
  for (const key of Object.keys(all)) if (!kept[key]) localStorage.removeItem(`${KEY}/${key}`);
  localStorage.setItem(KEY, JSON.stringify(kept));
}

async function request(key: string): Promise<VerseTexts[] | null> {
  const [surah, page, translations] = key.split('/');
  const stop = new AbortController();
  const timer = setTimeout(() => stop.abort(), 15_000);
  try {
    const answer = await fetch(`${hosting.quran}v4/verses/by_chapter/${surah}?translations=${translations}&page=${page}`, { signal: stop.signal });
    if (!answer.ok) return null;
    const { verses } = (await answer.json()) as Answer;
    if (!verses?.length) return null;
    const texts = verses.map((verse) => ({
      ayah: verse.verse_number,
      transliteration: readable((verse.words ?? []).filter((word) => word.char_type_name === 'word').map((word) => word.transliteration?.text)),
      texts: Object.fromEntries((verse.translations ?? []).map(({ resource_id, text }) => [resource_id, plain(text)])),
    }));
    localStorage.setItem(`${KEY}/${key}`, JSON.stringify(texts));
    kept = { ...kept, [key]: Date.now() };
    localStorage.setItem(KEY, JSON.stringify(kept));
    return texts;
  } catch {
    return null;
  } finally {
    clearTimeout(timer);
  }
}

type Answer = {
  verses?: {
    verse_number: number;
    words?: { char_type_name: string; transliteration?: { text: string | null } }[];
    translations?: { resource_id: number; text: string }[];
  }[];
};

/**
 * After a vowel the ' is a letter, like in "yu'minūna". After any other letter it only says that
 * no vowel follows, and "bis'mi" is easier to read as "bismi".
 */
const readable = (words: (string | null | undefined)[]) => words.filter(Boolean).join(' ').replace(/(?<![aiuāīū])'/g, '');

const SIGNS: Record<string, string> = { amp: '&', lt: '<', gt: '>', quot: '"', apos: "'", nbsp: ' ' };

/** Without the numbers of the footnotes, which are not shown. */
function plain(text: string) {
  return text
    .replace(/<sup.*?<\/sup>/g, '')
    .replace(/<[^>]+>/g, '')
    .replace(/&#x([0-9a-f]+);/gi, (_, code) => String.fromCodePoint(Number.parseInt(code, 16)))
    .replace(/&#(\d+);/g, (_, code) => String.fromCodePoint(Number(code)))
    .replace(/&(\w+);/g, (sign, name) => SIGNS[name] ?? sign)
    .replace(/\s+/g, ' ')
    .trim();
}
