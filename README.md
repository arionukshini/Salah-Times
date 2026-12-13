# Salah Times

Prayer times for Kosovo with a countdown to the next prayer, for Windows and iPhone. Everything is stored inside the app, so it works without internet.

## Screenshots

![Home](assets/readme/ballina.png)

![Extra times](assets/readme/extra.png)

![Quran](assets/readme/kurani.png)

![Settings](assets/readme/cilesimet.png)

## Features

- The five prayers of the day, with a countdown and the position of the sun
- Extra times: sunrise, Duha, 1/3 e natës, Mesi i natës and Namazi i natës
- A notification when a prayer time comes in, and one 5 to 30 minutes before it if you want
- On Windows it keeps running next to the clock after the window is closed
- Seven cities with their own minutes: Prishtina, Ferizaj, Gjilani, Presheva, Podujeva, Sharri and Vushtrria
- Quran recitations by surah or by reciter (the recordings are coming later)

## Download

**Windows 10 and 11:** download the latest `.zip` from GitHub Releases, extract it, and run `Salah Times.exe`. Nothing else has to be installed.

**iPhone with iOS 16.4 or later:** the `.ipa` is not signed, so install it with a tool like Sideloadly or AltStore and your own Apple ID.

## Build

Windows:

```
dotnet build "Salah Times/Salah Times.csproj" -c Release
```

The iPhone app is in `mobile` and is made with Expo. The "iPhone app" workflow on GitHub Actions builds the `.ipa`. To run it on a Mac:

```
cd mobile
npm install
npx expo run:ios
```

The prayer times are in `shared/data/prayer-times.json`. They are made from `takvimi.sqlite` with `python tools/build_data.py`.

## Credits

Prayer times: Takvimi 2026. Fonts: [Geist](https://github.com/vercel/geist-font) and [Amiri](https://github.com/aliftype/amiri), both under the SIL Open Font License. Icons: [Lucide](https://lucide.dev).
