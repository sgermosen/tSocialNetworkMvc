import 'dart:ui';

import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import 'config.dart';
import 'screens/shell_screen.dart';
import 'screens/welcome_screen.dart';
import 'services/phone_service.dart';
import 'state/counters_state.dart';
import 'state/phone_state.dart';
import 'state/session_state.dart';
import 'state/settings_state.dart';
import 'theme.dart';
import 'utils/dates.dart';
import 'utils/navigation.dart';
import 'widgets/notice_toast.dart';

class TetasApp extends StatelessWidget {
  static const _latin = Locale('es', 'US');
  static const _spain = Locale('es');
  static final _notices = NoticeObserver();

  final SessionState session;
  final SettingsState settings;
  final PhoneService phone;

  const TetasApp({super.key, required this.session, required this.settings, required this.phone});

  @override
  Widget build(BuildContext context) {
    return MultiProvider(
      providers: [
        ChangeNotifierProvider.value(value: session),
        ChangeNotifierProvider.value(value: settings),
        ChangeNotifierProvider(create: (_) => CountersState(session)),
        ChangeNotifierProvider(lazy: false, create: (_) => PhoneState(session, settings, phone)),
      ],
      child: Consumer<SettingsState>(
        builder: (context, settings, _) => MaterialApp(
          title: AppConfig.name,
          debugShowCheckedModeBanner: false,
          theme: buildTheme(Brightness.light),
          darkTheme: buildTheme(Brightness.dark),
          themeMode: settings.themeMode,
          navigatorKey: navigatorKey,
          scaffoldMessengerKey: messengerKey,
          navigatorObservers: [routeObserver, _notices],
          locale: PlatformDispatcher.instance.locale.countryCode == 'ES' ? _spain : _latin,
          supportedLocales: const [_latin, _spain],
          localizationsDelegates: GlobalMaterialLocalizations.delegates,
          builder: (context, child) {
            Dates.use24Hours = MediaQuery.alwaysUse24HourFormatOf(context);
            return child!;
          },
          home: const Gate(),
        ),
      ),
    );
  }
}

class Gate extends StatefulWidget {
  const Gate({super.key});

  @override
  State<Gate> createState() => _GateState();
}

class _GateState extends State<Gate> {
  SessionStatus? _last;

  @override
  Widget build(BuildContext context) {
    final status = context.watch<SessionState>().status;
    if (_last == SessionStatus.signedIn && status == SessionStatus.signedOut) {
      WidgetsBinding.instance.addPostFrameCallback(
        (_) => navigatorKey.currentState?.popUntil((route) => route.isFirst),
      );
    }
    _last = status;

    return switch (status) {
      SessionStatus.loading => const _Splash(),
      SessionStatus.signedOut => const WelcomeScreen(),
      SessionStatus.signedIn => ShellScreen(
        key: ValueKey(context.read<SessionState>().account?.person.id),
      ),
    };
  }
}

class _Splash extends StatelessWidget {
  const _Splash();

  @override
  Widget build(BuildContext context) => const Scaffold(
    backgroundColor: Palette.stage,
    body: Center(child: Icon(LucideIcons.notebookText, size: 58, color: Palette.pencil)),
  );
}
