# Tetas mobile

Flutter app for teachers and students. It talks to the API that `Tetas.Web` serves under
`/api/v1` and gets live updates from its `/hub`.

## What it does

- Join a class with a code, a link or the QR the teacher shows, and leave it whenever you want.
- "Hoy": what is due, what needs grading and what is new, in one screen.
- The wall of each class, with announcements that record who has read them, files, photos,
  comments and reactions.
- Assignments: hand in text and files, grade, return work to be corrected and share the grade book
  as CSV.
- Quizzes to practise alone, and live ones with a room code.
- Private messages between people who share a class. Whoever sets office hours is not notified
  outside them, and gets a summary when they start.
- Notices about what is new, also when the app is closed if you connect it to Firebase. A noisy
  class can be silenced: homework, grades and announcements still arrive.
- Report and block people, change your profile and password, delete your account.

It works in light and dark, follows the text size of the phone, reads well with TalkBack and
VoiceOver, and keeps a draft of what you were writing if you leave a screen.

## Run it

You need Flutter 3.50 or newer (stable channel) and the web app running:

```bash
dotnet run --project Tetas.Web -- seed-demo
dotnet run --project Tetas.Web --urls http://0.0.0.0:5000
```

`seed-demo` fills an empty database with two teachers, their classes and their students, and
prints the password they share.

```bash
cd mobile
flutter pub get
flutter run
```

A debug build looks for the server at `http://10.0.2.2:5000`, which is how the Android emulator
reaches your computer. Everywhere else, say where it is:

```bash
flutter run --dart-define=TETAS_API_BASE_URL=http://192.168.1.20:5000
```

You can also change it from the app: in debug builds the welcome screen has a "Servidor" button in
the top corner.

## Build it for people

A release build has no default server, so the address is required, and it must be `https`:

```bash
flutter build appbundle --release --dart-define=TETAS_API_BASE_URL=https://clases.example.com
flutter build ipa --release --dart-define=TETAS_API_BASE_URL=https://clases.example.com
```

Android signs with the keystore described in `android/key.properties`, which git ignores. Without
that file the build uses the debug key: good to install on your phone, not to publish. The whole
process, store by store, is in [`docs/LAUNCH.md`](../docs/LAUNCH.md).

## Notices when the app is closed

Without this the app works the same, and shows what is new while it is open. To make the phone
ring when it is closed you need a Firebase project (it is free) and the server connected to it, as
[`docs/LAUNCH.md`](../docs/LAUNCH.md) explains. The app does not use the files Firebase offers to
download. It takes four values, so nothing of your project ends in this repository:

```json
{
  "TETAS_FIREBASE_API_KEY": "",
  "TETAS_FIREBASE_APP_ID": "",
  "TETAS_FIREBASE_SENDER_ID": "",
  "TETAS_FIREBASE_PROJECT_ID": ""
}
```

Android and iOS have different values. Save them as `firebase.android.json` and
`firebase.ios.json`, which git ignores, and build with them:

```bash
flutter build appbundle --release \
  --dart-define=TETAS_API_BASE_URL=https://clases.example.com \
  --dart-define-from-file=firebase.android.json
```

## Tests

```bash
flutter analyze
flutter test
```

The tests run the whole app against a fake server that answers with `test/fixtures`, recorded from
a real one. They walk through the main flows as a teacher and as a student, and open every main
screen in light, dark, small phone, tablet and double-size text, checking that nothing overflows,
that every control has a label and that it is big enough to tap.

When the API changes, record the answers again from a server with demo data:

```bash
TETAS_DEMO_PASSWORD='...' dart run tools/record_answers.dart http://localhost:5000
```

## Where things are

```
lib/
  models/     what the API answers
  services/   HTTP client, API calls, live connection, phone notices and session storage
  state/      session, counters, phone notices and settings (provider)
  screens/    one file per screen
  widgets/    pieces shared by several screens
  utils/      dates, words, links, navigation
  theme.dart  colours, type and shapes, the same as the website
test/         tests, fake server and recorded answers
```

## Icons

The artwork is in `assets/icon`. After changing it, run `dart run flutter_launcher_icons`.
