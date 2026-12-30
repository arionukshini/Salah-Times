import { Asset } from 'expo-asset';
import { File } from 'expo-file-system';

/** The bytes of a file that is in the app. */
export async function readFile(module: number) {
  const asset = await Asset.fromModule(module).downloadAsync();
  return new File(asset.localUri ?? asset.uri).bytes();
}
