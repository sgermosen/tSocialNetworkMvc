import 'dart:async';

import 'package:flutter/foundation.dart';
import 'package:flutter/services.dart';
import 'package:intl/date_symbol_data_local.dart';
import 'package:material_ui/material_ui.dart';
import 'package:shared_preferences/shared_preferences.dart';

import 'app.dart';
import 'config.dart';
import 'services/api_client.dart';
import 'services/api_service.dart';
import 'services/live_service.dart';
import 'services/phone_service.dart';
import 'services/session_store.dart';
import 'state/session_state.dart';
import 'state/settings_state.dart';

Future<void> main() async {
  WidgetsFlutterBinding.ensureInitialized();
  LicenseRegistry.addLicense(() async* {
    final text = await rootBundle.loadString('assets/fonts/OFL.txt');
    yield LicenseEntryWithLineBreaks(['Gabarito', 'Atkinson Hyperlegible Next'], text);
  });
  await initializeDateFormatting('es');

  final settings = SettingsState(await SharedPreferences.getInstance());
  const store = SessionStore();
  if (settings.isFirstRun) {
    await store.clear();
    await settings.rememberRun();
  }
  final client = ApiClient(settings.server);
  final session = SessionState(ApiService(client), LiveService(client), store);
  runApp(TetasApp(session: session, settings: settings, phone: PhoneService(AppConfig.firebase)));
  unawaited(session.start());
}
