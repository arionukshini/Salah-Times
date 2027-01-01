import { countSeconds, countVerse, dayKey, readingLog, saveLog, wasRead } from '@/quran/reading-log';
import { placeOf, readerSettings, saveReader } from '@/quran/reader-settings';
import { COUNT, findVerse, verseAt, type Verse } from '@/quran/verses';
import * as voice from '@/quran/voice';
import { hasanatOf } from '@/quran/words';
import { createStore } from '@/store';

type Reading = {
  verse: Verse;
  /** It is the main recitation, so its place moves along. */
  main: boolean;
  /** Where that was, right after it was moved here. */
  waited: string | null;
  /** This verse is said again and again. */
  again: boolean;
  /** Which way it went to this verse: 1 on, -1 back, 0 to another place. */
  direction: number;
  /** Since the reading began. */
  verses: number;
  hasanat: number;
  seconds: number;
  /** Something was read today before it began. */
  readBefore: boolean;
  /** The reader is there. */
  open: boolean;
  /** The user is done, or the main recitation came to the end of the Quran. */
  finished: false | 'done' | 'completed';
};

const STILL_READING = 120_000; // without touching anything
const SAVE_EVERY = 30;

export const reading = createStore<Reading>({ ...begin(null), open: false });

let touched = 0;
let ticked = 0;
let listening = false; // play was pressed, and not stopped since

/** Begins at this verse, or goes on with the main recitation when it is null. */
export function openReading(mark: string | null) {
  reading.set(begin(mark));
  listening = false;
  touch();
  ticked = Date.now();
  voice.listenToVoice({
    onEnd: () => {
      if (readerSettings.get().autoNext) goOn(true);
    },
    onMove: () => {
      count();
      show(verseAt(reading.get().verse.index + 1), 1);
      prepare();
    },
    onButton: (name) => (name === 'next' ? goOn(true) : goBack(true)),
  });
}

export function closeReading() {
  voice.listenToVoice(null);
  voice.hush();
  saveLog();
  reading.set({ open: false });
}

/** Who only reads hears nothing. Once play was pressed, the other verses are played as well. */
const playsToo = () => listening && readerSettings.get().playOnNext;

/** This verse was read, and here is the next one. */
export function goOn(play = playsToo()) {
  const { verse, main } = reading.get();
  count();
  if (verse.index + 1 < COUNT) {
    show(verseAt(verse.index + 1), 1);
    sayOrHush(play);
    return;
  }
  if (main) saveReader({ place: verseAt(0).mark });
  end(main ? 'completed' : 'done');
}

export function goBack(play = playsToo()) {
  const { verse } = reading.get();
  if (verse.index === 0) return;
  show(verseAt(verse.index - 1), -1);
  sayOrHush(play);
}

/** To a verse that was chosen. It stays quiet, because it is not the one that comes next. */
export function jumpTo(verse: Verse) {
  if (verse.index === reading.get().verse.index) return;
  show(verse, 0);
  voice.hush();
}

/** The main recitation went on on another device, right before it was opened here. */
export function followPlace() {
  const { open, main, verses, verse } = reading.get();
  const place = placeOf(readerSettings.get());
  if (open && main && verses === 0 && !voice.voice.get().playing && place.index !== verse.index) show(place, 0);
}

/** False when nothing was read, so there is nothing to look back at. */
export function finish() {
  if (reading.get().verses === 0) return false;
  end('done');
  return true;
}

/** The main recitation goes on from here, or back to where it was after a second press. */
export function switchMain() {
  const { verse, waited } = reading.get();
  const before = readerSettings.get().place;
  saveReader({ place: waited ?? verse.mark });
  reading.set({ main: waited === null, waited: waited === null ? before : null });
}

export function togglePlay() {
  const { verse } = reading.get();
  listening = !voice.voice.get().playing;
  if (!listening) voice.pause();
  else if (voice.isLoaded(verse) && !voice.voice.get().failed) voice.goOn();
  else sayOrHush(true);
}

export function toggleAgain() {
  reading.set({ again: !reading.get().again });
  prepare();
}

export function toggleAuto() {
  saveReader({ autoNext: !readerSettings.get().autoNext });
  prepare();
}

export function touch() {
  touched = Date.now();
}

/** Called about once a second while the reader is open. Tells if somebody is reading or listening. */
export function countTime(inFront: boolean) {
  const now = Date.now();
  const passed = Math.min(5, Math.max(1, Math.round((now - ticked) / 1000)));
  ticked = now;
  const active = voice.voice.get().playing || (inFront && now - touched < STILL_READING);
  if (!active || reading.get().finished) return false;
  countSeconds(passed);
  const { seconds } = reading.get();
  reading.set({ seconds: seconds + passed });
  if (Math.floor(seconds / SAVE_EVERY) !== Math.floor((seconds + passed) / SAVE_EVERY)) saveLog();
  return true;
}

function begin(mark: string | null): Reading {
  const verse = (mark && findVerse(mark)) || placeOf(readerSettings.get());
  const readBefore = wasRead(readingLog.get(), dayKey());
  return { verse, main: !mark, waited: null, again: false, direction: 0, verses: 0, hasanat: 0, seconds: 0, readBefore, open: true, finished: false };
}

function show(verse: Verse, direction: number) {
  // To say it again was for the other one.
  reading.set({ verse, direction, waited: null, again: false });
  if (reading.get().main) saveReader({ place: verse.mark });
}

function sayOrHush(play: boolean) {
  if (!play) {
    voice.hush();
    return;
  }
  listening = true;
  voice.recite(reading.get().verse);
  prepare();
}

/** What the player does when the verse is over. */
function prepare() {
  const { verse, again } = reading.get();
  voice.followSettings(again);
  voice.setFollowing(readerSettings.get().autoNext && !again && verse.index + 1 < COUNT ? verseAt(verse.index + 1) : null);
}

function count() {
  const { verse, verses, hasanat } = reading.get();
  if (countVerse(verse, readerSettings.get().goal)) reading.set({ verses: verses + 1, hasanat: hasanat + hasanatOf(verse) });
}

function end(finished: 'done' | 'completed') {
  voice.hush();
  saveLog();
  reading.set({ finished });
}
