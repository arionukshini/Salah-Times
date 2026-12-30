import { NativeModule, requireNativeModule } from 'expo';

export type Track = { id: string; url: string; title: string; artist: string; album: string; cover: string; /** Zero when it is not known. */ seconds: number };
export type PlayerState = { id: string; playing: boolean; loading: boolean; failed: boolean; position: number; rate: number };
export type PlayerOptions = { rate: number; repeatOne: boolean; sleepAt: number; sleepAtEnd: boolean };

export type RecitationsEvents = {
  /** After each change, and once a second while it plays. */
  onState: (state: PlayerState) => void;
  /** The one given with setNext plays now. */
  onMoved: (event: { id: string }) => void;
  /** Pressed on the lock screen or on headphones. */
  onButton: (event: { name: 'next' | 'previous' }) => void;
  /** It was heard to its end, and nothing comes after it. */
  onEnded: (event: { id: string }) => void;
  onSlept: () => void;
  onNetwork: (event: { online: boolean }) => void;
  onProgress: (event: { hash: string; bytes: number }) => void;
  onSaved: (event: { hash: string }) => void;
  onLost: (event: { hash: string; reason: 'network' | 'changed' | 'space' }) => void;
};

/** The player and the downloads, in ios/. */
export declare class RecitationsModule extends NativeModule<RecitationsEvents> {
  /** The address of the folder with "audio/<hash>.mp3" and "covers/<name>". */
  folder: string;
  load(track: Track, position: number, play: boolean): Promise<void>;
  setNext(track: Track | null): Promise<void>;
  describe(track: Track): Promise<void>;
  setOptions(options: PlayerOptions): Promise<void>;
  play(): Promise<void>;
  pause(): Promise<void>;
  seek(seconds: number): Promise<void>;
  stop(): Promise<void>;
  saved(): { audio: Record<string, number>; covers: string[] };
  download(files: { hash: string; url: string; bytes: number }[]): Promise<void>;
  cancel(hashes: string[]): Promise<void>;
  remove(hashes: string[]): Promise<void>;
  keepCovers(covers: { name: string; url: string }[]): Promise<string[]>;
  clean(hashes: string[], covers: string[]): Promise<void>;
}

export default requireNativeModule<RecitationsModule>('Recitations');
