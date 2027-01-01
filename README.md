# Salah Times

Prayer times for Kosovo with a countdown to the next prayer, and Quran recitations to listen to, for Windows and iPhone. The prayer times are stored inside the app, so they work without internet.

## Screenshots

![Home](assets/readme/ballina.png)

![Extra times](assets/readme/extra.png)

![Quran](assets/readme/kurani.png)

![Recitations](assets/readme/recitimet.png)

![Player](assets/readme/luajtesi.png)

![Settings](assets/readme/cilesimet.png)

## Features

- The five prayers of the day, with a countdown and the position of the sun
- Extra times: sunrise, Duha, 1/3 e natës, Mesi i natës and Namazi i natës
- A notification when a prayer time comes in, and one 5 to 30 minutes before it if you want
- On iPhone also a notification when the last third of the night begins, for the night prayer, and one at sunrise. Both are off until you turn them on
- On iPhone widgets for the home screen and the lock screen, with the next prayer and the time left. They need no internet, and each one has its own city and language: hold it and choose "Edit Widget" (from iOS 17 on)
- On Windows it keeps running next to the clock after the window is closed
- The plain Takvimi timetable, or one of seven cities with their own minutes: Prishtina, Ferizaj, Gjilani, Presheva, Podujeva, Sharri and Vushtrria
- Over 100 hand-picked Quran recitations to play right away or download for later, with search, sorting, favorites and a full player. On iPhone they also play with the screen off, with buttons on the lock screen
- The app is in Albanian, in English, or in English with Fajr, Dhuhr and Asr. The surah names are in English
- On Windows, every surah by 12 reciters too: choose the surah or the reciter first, listen right away or download it
- A Quran reader: verse by verse with audio, transliteration and translations in English and Albanian, a daily goal, a streak, bookmarks, and a count of verses, hasanat, pages and time. The hasanat can be hidden with one tap. The main recitation keeps its own place, so any other surah can be read in between. On Windows any surah can be downloaded to read and hear it without internet
- The Quran reading and the daily duas can be kept in sync between devices with a QR code or a typed one, without an account. It is off until you turn it on
- 81 duas in eight groups from sahih hadiths and the Quran, with a search and a counter, and a daily plan that you arrange yourself, with its own times, reminders and a progress bar

## Download

**Windows 10 and 11:** download the `setup.exe` from [Releases](https://github.com/arionukshini/Salah-Times/releases/latest) and open it. It does not need an administrator. Windows may warn about an unknown publisher, because the app is not signed: choose "More info" and "Run anyway".

**iPhone with iOS 16.4 or later:** download the `.ipa` from the same place and follow the steps below.

### Install the .ipa on an iPhone

The app is not in the App Store, so a computer puts it on the iPhone. A free Apple ID is enough, and no jailbreak is needed.

1. Download the file that ends with `iphone.ipa` from [Releases](https://github.com/arionukshini/Salah-Times/releases/latest) to your computer.
2. Install [Sideloadly](https://sideloadly.io). On Windows it also needs iTunes and iCloud, and not the ones from the Microsoft Store: use the links on the page of Sideloadly.
3. Connect the iPhone with a cable, unlock it and choose "Trust".
4. Open Sideloadly, drag the `.ipa` into it, choose your iPhone, type your Apple ID and press "Start". Apple asks for the password and a code, to sign the app for your iPhone.
5. On the iPhone open Settings, General, VPN & Device Management, choose your Apple ID there and then "Trust".
6. Turn on Settings, Privacy & Security, Developer Mode, and restart the iPhone when it asks. This is only needed the first time.
7. Open Salah Times and allow the notifications.

**With a free Apple ID the app stops opening after 7 days.** Nothing is lost: do step 4 again with the same Apple ID, without deleting the app first. Sideloadly can also renew it by itself while the computer is on and in the same Wi-Fi, when automatic refreshing is turned on there.

**To update,** install the newer `.ipa` over the old one in the same way. Your settings, what you have read and your duas stay.

## Build

Windows:

```
dotnet build "Salah Times/Salah Times.csproj" -c Release
```

The installer is made from that with [Inno Setup](https://jrsoftware.org/isinfo.php) 6.7, into `release`:

```
iscc installer/setup.iss
```

The iPhone app is in `mobile` and is made with Expo. The "iPhone app" workflow on GitHub Actions builds an unsigned `.ipa`, which can be installed with a tool like Sideloadly and your own Apple ID. To run it on a Mac:

```
cd mobile
npm install
npx expo run:ios
```

The widgets are in `mobile/targets/widget`, in Swift. They work out the prayer times themselves from the same file as the app, so they need no App Group and also work with a free Apple ID.

The prayer times are in `shared/data/prayer-times.json`. They are made from `takvimi.sqlite` with `python tools/build_data.py`.

The text of the Quran is in `shared/data/quran.txt.gz`. It is made from the files of the Tanzil Project with `python tools/build_quran.py`, see the notes in there.

The translations and the lists of recitations come from Quran.com through a small server in `server/quran`, because the keys for them may not be in the app. It runs on Cloudflare Workers with two secrets, `QF_CLIENT_ID` and `QF_CLIENT_SECRET`, from the [Quran Foundation Developer Console](https://dev-console.quran.foundation). Its address is `quran` in `shared/data/hosting.json`.

The duas are in `shared/data/duas.json`. `python tools/check_duas.py` compares them with the hadith books and the Quran, letter by letter, see the notes in there.

The sync is another small server, in `server/sync`, with a D1 database made from `schema.sql`. It saves only a hash of the code, the reading (the place of the main recitation, the goal, bookmarks, shortcuts, and the numbers of each day) and the daily duas (the plan and what was said). Test it with `node --test server/sync/test/`. Its address is `sync` in the same file.

The hand-picked recitations are hosted on Cloudflare R2, at the address in `shared/data/hosting.json`. To add some, put tagged MP3 files in a folder and run:

```
python tools/prepare_recitations.py "path/to/the/folder"
python tools/upload_recitations.py
```

## Credits

Prayer times: Takvimi 2026. Quran text: [Tanzil Project](https://tanzil.net), CC BY 3.0. Translations, transliteration and the recitations by surah and reciter: [Quran.com](https://quran.com), Quran Foundation. Duas: Sahih al-Bukhari and Sahih Muslim, one from Sunan Abi Dawud, and the Quran. Fonts: [Geist](https://github.com/vercel/geist-font) and [Amiri and Amiri Quran](https://github.com/aliftype/amiri), all under the SIL Open Font License. Icons: [Lucide](https://lucide.dev).
