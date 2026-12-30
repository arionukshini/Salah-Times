import { Asset } from 'expo-asset';

/** The browser has no files of its own, so it asks for them. */
export async function readFile(module: number) {
  const answer = await fetch(Asset.fromModule(module).uri);
  return new Uint8Array(await answer.arrayBuffer());
}
