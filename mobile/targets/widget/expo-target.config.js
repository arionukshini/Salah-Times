const { copyFileSync } = require('fs');
const { join } = require('path');

/** The widgets for the home screen and the lock screen. They are in Swift, because iOS does not run the app for them. */
module.exports = () => {
  // The same prayer times as in the app. The copy is made again with every prebuild and is not in git.
  copyFileSync(join(__dirname, '../../../shared/data/prayer-times.json'), join(__dirname, 'prayer-times.json'));
  return {
    type: 'widget',
    name: 'SalahWidgets',
    displayName: 'Salah Times',
    bundleIdentifier: '.widgets',
    deploymentTarget: '16.4',
    frameworks: ['SwiftUI', 'WidgetKit', 'AppIntents'],
    colors: { $accent: '#0F87F1', $widgetBackground: '#030A12' },
  };
};
