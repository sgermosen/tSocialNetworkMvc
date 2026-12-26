import 'dart:async';

import 'package:flutter/services.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:tetas_mobile/app.dart';
import 'package:tetas_mobile/models/notice.dart';
import 'package:tetas_mobile/services/api_client.dart';
import 'package:tetas_mobile/services/api_service.dart';
import 'package:tetas_mobile/services/live_service.dart';
import 'package:tetas_mobile/services/phone_service.dart';
import 'package:tetas_mobile/services/session_store.dart';
import 'package:tetas_mobile/state/session_state.dart';
import 'package:tetas_mobile/state/settings_state.dart';

import 'fake_server.dart';

class MemoryStore implements SessionStore {
  SavedSession? saved;

  MemoryStore([this.saved]);

  @override
  Future<SavedSession?> read() async => saved;

  @override
  Future<void> save(String refreshToken, Map<String, dynamic> account) async =>
      saved = SavedSession(refreshToken, account);

  @override
  Future<void> clear() async => saved = null;
}

class FakeLive extends LiveService {
  final arrived = StreamController<Notice>.broadcast();

  FakeLive(super.client);

  @override
  Stream<Notice> get notices => arrived.stream;

  @override
  Future<void> start() async {}

  @override
  Future<void> stop() async {}
}

class FakeNotices extends PhoneService {
  final tapped = StreamController<String>.broadcast();
  bool allowed = true;
  bool offline = false;
  int unregistered = 0;

  FakeNotices() : super(null);

  @override
  bool get isAvailable => true;

  @override
  Stream<String> get opened => tapped.stream;

  @override
  Future<void> start() async {}

  @override
  Future<bool> isAllowed() async => allowed;

  @override
  Future<bool> askPermission() async => allowed;

  @override
  Future<String> register() async => 'este-telefono';

  @override
  Future<bool> unregister() async {
    if (offline) {
      return false;
    }
    unregistered++;
    return true;
  }
}

class TestPhone {
  final WidgetTester tester;
  final FakeServer server;
  final FakeLive live;
  final MemoryStore store;
  final SessionState session;

  TestPhone._(this.tester, this.server, this.live, this.store, this.session);

  static Future<TestPhone> open(
    WidgetTester tester, {
    String who = 'leo',
    bool signedIn = true,
    FakeServer? server,
    Size size = const Size(390, 844),
    double textScale = 1,
    Brightness brightness = Brightness.light,
    Map<String, Object> preferences = const {},
    PhoneService? notices,
  }) async {
    tester.view.devicePixelRatio = 1;
    tester.view.physicalSize = size;
    tester.platformDispatcher.textScaleFactorTestValue = textScale;
    tester.platformDispatcher.platformBrightnessTestValue = brightness;
    addTearDown(tester.view.reset);
    addTearDown(tester.platformDispatcher.clearAllTestValues);
    tester.binding.defaultBinaryMessenger.setMockMethodCallHandler(
      const MethodChannel('plugins.flutter.io/image_picker'),
      (_) async => null,
    );

    final fake = server ?? FakeServer.of(who);
    final saved = SavedSession('renovar', fake.session['account'] as Map<String, dynamic>);
    final store = MemoryStore(signedIn ? saved : null);
    SharedPreferences.setMockInitialValues(preferences);
    final settings = SettingsState(await SharedPreferences.getInstance());
    final client = ApiClient('http://servidor.test', client: fake.client);
    final live = FakeLive(client);
    final session = SessionState(ApiService(client), live, store);

    await tester.pumpWidget(
      TetasApp(session: session, settings: settings, phone: notices ?? PhoneService(null)),
    );
    await session.start();
    await tester.pumpAndSettle();
    return TestPhone._(tester, fake, live, store, session);
  }

  Future<void> tap(Object target) async {
    final finder = switch (target) {
      Finder _ => target,
      String _ => find.text(target).hitTestable(),
      _ => throw ArgumentError('$target'),
    };
    await tester.tap(finder.first);
    await tester.pumpAndSettle();
  }

  Future<void> back() => tap(find.byTooltip('Atrás'));

  Future<void> show(Finder target, {double step = 260}) async {
    await tester.scrollUntilVisible(
      target,
      step,
      scrollable: find.byWidgetPredicate((w) => w is Scrollable && w.axis == Axis.vertical).last,
    );
    await tester.pumpAndSettle();
  }

  Future<void> write(String label, String text) async {
    await tester.enterText(field(label), text);
    await tester.pumpAndSettle();
  }

  static Finder field(String label) => find
      .descendant(
        of: find.bySemanticsLabel(RegExp('^${RegExp.escape(label)}')),
        matching: find.byType(EditableText),
      )
      .first;
}
