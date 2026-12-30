const path = require('node:path');
const { getDefaultConfig } = require('expo/metro-config');

const config = getDefaultConfig(__dirname);

// The prayer times and surahs live next to the Windows app and are used by both.
config.watchFolders = [...(config.watchFolders ?? []), path.resolve(__dirname, '../shared')];
config.resolver.nodeModulesPaths = [path.resolve(__dirname, 'node_modules')];
// The text of the Quran is packed.
config.resolver.assetExts.push('gz');

module.exports = config;
