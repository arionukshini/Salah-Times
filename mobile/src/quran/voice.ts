import Native, { type Track } from '@modules/recitations';
import { RECITERS as PEOPLE } from '@shared/reciters';

import { readerSettings } from '@/quran/reader-settings';
import { verseAt, type Verse } from '@/quran/verses';
import { giveWay, whenTaken } from '@/recitations/player';
import { createStore } from '@/store';

const SERVER = 'https://verses.quran.com/';
const MIRROR = 'https://mirrors.quranicaudio.com/everyayah/';

// The number is what is remembered, and Quran.com has the same ones. The second is the reciter in reciters.json.
const FOLDERS: [number, string, string, string?][] = [
  [7, 'alafasy', `${SERVER}Alafasy/mp3/`],
  [174, 'dosari', `${MIRROR}Yasser_Ad-Dussary_128kbps/`],
  [3, 'sudais', `${SERVER}Sudais/mp3/`],
  [2, 'abdulbasit', `${SERVER}AbdulBaset/Murattal/mp3/`, 'Murattal'],
  [1, 'abdulbasit', `${SERVER}AbdulBaset/Mujawwad/mp3/`, 'Mujawwad'],
  [6, 'husary', `${MIRROR}Husary_64kbps/`],
  [9, 'minshawi', `${SERVER}Minshawi/Murattal/mp3/`],
  [10, 'shuraim', `${SERVER}Shuraym/mp3/`],
  [4, 'shatri', `${SERVER}Shatri/mp3/`],
  [5, 'rifai', `${SERVER}Rifai/mp3/`],
  [159, 'muaiqly', `${MIRROR}Maher_AlMuaiqly_64kbps/`],
  [13, 'ghamdi', `${MIRROR}Ghamadi_40kbps/`],
];

/** The ones who recite verse by verse. */
export const VERSE_RECITERS = FOLDERS.flatMap(([number, id, folder, style]) => {
  const name = PEOPLE.find((person) => person.id === id)?.english;
  return name ? [{ number, folder, name: style ? `${name} (${style})` : name }] : [];
});

export type VerseReciter = (typeof VERSE_RECITERS)[number];

export const reciterOf = (number: number) => VERSE_RECITERS.find((item) => item.number === number) ?? VERSE_RECITERS[0];

type Voice = {
  /** What was loaded last, or nothing. */
  id: string;
  playing: boolean;
  /** It should play, but the sound is still on its way. */
  loading: boolean;
  failed: boolean;
};

const QUIET: Voice = { id: '', playing: false, loading: false, failed: false };

/** The sound of single verses. It uses the player of the recitations, so only one of the two is heard at a time. */
export const voice = createStore<Voice>(QUIET);

type Listener = {
  /** The verse was heard to its end, and nothing comes after it. */
  onEnd: () => void;
  /** The one that was given as the next plays now. */
  onMove: () => void;
  onButton: (name: 'next' | 'previous') => void;
};

let listener: Listener | null = null;
let following = '';
let started = false;

const VERSE = 'verse/';
const idOf = (verse: Verse, reciter: VerseReciter) => `${VERSE}${reciter.number}/${verse.mark}`;

/** Who hears about it. The reader, while it is open. */
export function listenToVoice(value: Listener | null) {
  listener = value;
}

export const isLoaded = (verse: Verse) => voice.get().id === idOf(verse, reciterOf(readerSettings.get().reciter));

/** Plays a verse from its beginning. */
export const recite = (verse: Verse) => load(trackOf(verse, reciterOf(readerSettings.get().reciter)));

/** The first verse, to hear how somebody sounds. */
export const sample = (reciter: VerseReciter) => load({ ...trackOf(verseAt(0), reciter), id: sampleOf(reciter) });

export const sampleOf = (reciter: VerseReciter) => `sample/${reciter.number}`;

function load(track: Track) {
  start();
  giveWay();
  following = '';
  voice.set({ id: track.id, playing: true, loading: true, failed: false });
  followSettings(false);
  void Native.load(track, 0, true);
}

export function pause() {
  if (!voice.get().playing) return;
  voice.set({ playing: false, loading: false });
  void Native.pause();
}

export function goOn() {
  voice.set({ playing: true, failed: false });
  void Native.play();
}

export function hush() {
  if (voice.get().id === '') return;
  voice.set(QUIET);
  following = '';
  void Native.stop();
}

/** What comes after this verse without a pause, or nothing. */
export function setFollowing(verse: Verse | null) {
  if (voice.get().id === '') return;
  const track = verse && trackOf(verse, reciterOf(readerSettings.get().reciter));
  if ((track?.id ?? '') === following) return;
  following = track?.id ?? '';
  void Native.setNext(track);
}

/** The speed, also for the verse that is heard right now, and if it is said again and again. */
export function followSettings(again: boolean) {
  if (voice.get().id === '') return;
  void Native.setOptions({ rate: readerSettings.get().speed, repeatOne: again, sleepAt: 0, sleepAtEnd: false });
}

function start() {
  if (started) return;
  started = true;
  Native.addListener('onState', ({ id, playing, loading, failed }) => {
    const now = voice.get();
    if (id !== now.id) return; // from the one before
    if (playing !== now.playing || loading !== now.loading || failed !== now.failed) voice.set({ playing, loading, failed });
  });
  Native.addListener('onMoved', ({ id }) => {
    if (id !== following || id === '') return;
    following = '';
    voice.set({ id });
    listener?.onMove();
  });
  Native.addListener('onEnded', ({ id }) => {
    if (id === voice.get().id && id.startsWith(VERSE)) listener?.onEnd();
  });
  Native.addListener('onButton', ({ name }) => {
    if (voice.get().id.startsWith(VERSE)) listener?.onButton(name);
  });
  whenTaken(() => {
    following = '';
    voice.set(QUIET);
  });
}

function trackOf(verse: Verse, reciter: VerseReciter): Track {
  const { surah, ayah } = verse;
  const three = (value: number) => String(value).padStart(3, '0');
  return {
    id: idOf(verse, reciter),
    url: `${reciter.folder}${three(surah.number)}${three(ayah)}.mp3`,
    title: `Surah ${surah.english}, ${ayah}`,
    artist: reciter.name,
    album: 'Quran',
    cover: '',
    seconds: 0, // the player finds out by itself
  };
}
