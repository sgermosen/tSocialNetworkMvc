import 'dart:convert';

import 'package:firebase_core/firebase_core.dart';
import 'package:firebase_core_platform_interface/test.dart';
import 'package:flutter/services.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:tetas_mobile/services/api_client.dart';
import 'package:tetas_mobile/services/phone_service.dart';

import 'support/app.dart';
import 'support/fake_server.dart';

const _offer = 'Entérate aunque no tengas la app abierta';
const _on = 'Los avisos están activados en este teléfono.';
const _blocked = 'Tu teléfono tiene bloqueados los avisos';

void main() {
  late FakeServer server;
  late FakeNotices notices;

  setUp(() {
    server = FakeServer.of('leo');
    server.on('GET', 'site', {...server.copy<Map<String, dynamic>>('site'), 'phoneNotices': true});
    notices = FakeNotices();
  });

  String person() => server.session['account']['person']['id'] as String;

  Map<String, Object> chosen() => {'phone.owner': person(), 'phone.registered': true};

  testWidgets('los avisos se activan desde Hoy y se apagan desde Avisos', (tester) async {
    final phone = await TestPhone.open(tester, server: server, notices: notices);
    expect(find.text(_offer), findsOneWidget);

    await phone.tap('Activar avisos');
    expect(jsonDecode(server.sent('POST', 'me/phone').single.body), {
      'installationId': 'este-telefono',
    });
    expect(find.text(_offer), findsNothing);

    await phone.tap('Avisos');
    expect(find.text(_on), findsOneWidget);
    await phone.tap('Desactivarlos');
    expect(server.sent('POST', 'me/phone/remove'), hasLength(1));
    expect(notices.unregistered, 1);
    expect(find.text(_offer), findsOneWidget);
  });

  testWidgets('si dice «Ahora no», Hoy no insiste', (tester) async {
    final phone = await TestPhone.open(tester, server: server, notices: notices);
    await phone.tap('Ahora no');
    expect(find.text(_offer), findsNothing);
    expect(server.sent('POST', 'me/phone'), isEmpty);

    await phone.tap('Avisos');
    expect(find.text(_offer), findsOneWidget);
    expect(find.text('Ahora no'), findsNothing);
  });

  testWidgets('sin permiso dice cómo darlo y se activa al volver de los ajustes', (tester) async {
    notices.allowed = false;
    final phone = await TestPhone.open(tester, server: server, notices: notices);
    await phone.tap('Activar avisos');
    expect(server.sent('POST', 'me/phone'), isEmpty);
    await phone.tap('Avisos');
    expect(find.text(_blocked), findsOneWidget);

    notices.allowed = true;
    tester.binding.handleAppLifecycleStateChanged(AppLifecycleState.inactive);
    tester.binding.handleAppLifecycleStateChanged(AppLifecycleState.resumed);
    await tester.pumpAndSettle();
    expect(find.text(_on), findsOneWidget);
    expect(server.sent('POST', 'me/phone'), hasLength(1));
  });

  testWidgets('si el servidor no envía avisos al teléfono, no los ofrece', (tester) async {
    server.on('GET', 'site', server.copy<Map<String, dynamic>>('site'));
    final phone = await TestPhone.open(tester, server: server, notices: notices);
    expect(find.text(_offer), findsNothing);
    await phone.tap('Avisos');
    expect(find.text(_offer), findsNothing);
    await phone.tap('Tú');
    expect(find.text('Avisos en este teléfono'), findsNothing);
  });

  testWidgets('si el servidor no los guarda, lo dice y siguen apagados', (tester) async {
    server.fail('POST', 'me/phone', 500, 'El servidor no pudo responder.');
    final phone = await TestPhone.open(tester, server: server, notices: notices);
    await phone.tap('Activar avisos');
    expect(find.text('El servidor no pudo responder.'), findsOneWidget);
    expect(find.text(_offer), findsOneWidget);
  });

  testWidgets('se registra al abrir la app y después de cambiar la contraseña', (tester) async {
    final phone = await TestPhone.open(
      tester,
      server: server,
      notices: notices,
      preferences: chosen(),
    );
    expect(server.sent('POST', 'me/phone'), hasLength(1));

    server.on('PUT', 'me/password', {...server.session, 'refreshToken': 'otra-sesion'});
    await phone.session.api.changePassword(
      oldPassword: 'una',
      newPassword: 'otra-clave-1',
      confirm: 'otra-clave-1',
    );
    await tester.pumpAndSettle();
    expect(server.sent('POST', 'me/phone'), hasLength(2));
  });

  testWidgets('al cerrar sesión el teléfono deja de recibir los avisos', (tester) async {
    final phone = await TestPhone.open(
      tester,
      server: server,
      notices: notices,
      preferences: chosen(),
    );
    await phone.session.logout();
    await tester.pumpAndSettle();

    final sent = server.requests.map((request) => request.url.path).toList();
    expect(
      sent.indexOf('/api/v1/me/phone/remove'),
      inInclusiveRange(1, sent.indexOf('/api/v1/session/close')),
    );
    expect(notices.unregistered, 1);
    expect((await SharedPreferences.getInstance()).getBool('phone.registered'), isFalse);
  });

  testWidgets('si cerró sesión sin conexión, lo da de baja al abrir la app', (tester) async {
    notices.offline = true;
    final phone = await TestPhone.open(
      tester,
      server: server,
      notices: notices,
      preferences: chosen(),
    );
    server.offline = true;
    await phone.session.logout();
    await tester.pumpAndSettle();
    expect((await SharedPreferences.getInstance()).getBool('phone.registered'), isTrue);

    notices.offline = false;
    await tester.pumpWidget(const SizedBox.shrink());
    await TestPhone.open(tester, signedIn: false, notices: notices, preferences: chosen());
    expect(notices.unregistered, 1);
  });

  testWidgets('tocar un aviso del teléfono abre su pantalla', (tester) async {
    await TestPhone.open(tester, server: server, notices: notices, preferences: chosen());
    notices.tapped.add('/tareas/3');
    await tester.pumpAndSettle();
    expect(find.text('Problemas de fracciones, página 42'), findsOneWidget);
  });

  testWidgets('el resumen de lo que llegó abre la lista de mensajes', (tester) async {
    await TestPhone.open(tester, server: server, notices: notices, preferences: chosen());
    notices.tapped.add('/tareas/3');
    await tester.pumpAndSettle();
    notices.tapped.add('/mensajes');
    await tester.pumpAndSettle();
    expect(find.text('Problemas de fracciones, página 42'), findsNothing);
    expect(find.widgetWithText(AppBar, 'Mensajes'), findsOneWidget);
  });

  testWidgets('el aviso que abrió la app espera a que entre la sesión', (tester) async {
    final waiting = _EarlyTap();
    await TestPhone.open(tester, server: server, notices: waiting, preferences: chosen());
    expect(find.text('Problemas de fracciones, página 42'), findsOneWidget);
  });

  group('con Firebase', () {
    const channel = MethodChannel('plugins.flutter.io/firebase_messaging');
    final messenger = TestWidgetsFlutterBinding.ensureInitialized().defaultBinaryMessenger;
    final calls = <String>[];
    late PhoneService phone;
    late int permission;

    Future<void> receive(String method, Object? value) => messenger.handlePlatformMessage(
      channel.name,
      channel.codec.encodeMethodCall(MethodCall(method, value)),
      (_) {},
    );

    setUp(() {
      calls.clear();
      permission = 1;
      setupFirebaseCoreMocks();
      messenger.setMockMethodCallHandler(channel, (call) async {
        calls.add(call.method);
        if (call.method == 'Messaging#register') {
          await receive('Messaging#onRegistered', 'instalacion-1');
        }
        return switch (call.method) {
          'Messaging#requestPermission' ||
          'Messaging#getNotificationSettings' => {'authorizationStatus': permission},
          'Messaging#getInitialMessage' => {
            'data': {'url': '/tareas/7'},
          },
          _ => null,
        };
      });
      phone = PhoneService(
        const FirebaseOptions(
          apiKey: '123',
          appId: '123',
          messagingSenderId: '123',
          projectId: '123',
        ),
      );
    });

    test('registra la instalación y la da de baja', () async {
      expect(await phone.askPermission(), isTrue);
      expect(await phone.register(), 'instalacion-1');
      expect(await phone.unregister(), isTrue);
      expect(calls, containsAllInOrder(['Messaging#register', 'Messaging#unregister']));
      expect(calls, isNot(contains('Messaging#getToken')));
    });

    test('distingue el permiso dado del negado', () async {
      expect(await phone.isAllowed(), isTrue);
      permission = 0;
      expect(await phone.isAllowed(), isFalse);
      expect(await phone.askPermission(), isFalse);
    });

    test('entrega la dirección del aviso con que se abrió la app y de los siguientes', () async {
      final opened = <String>[];
      phone.opened.listen(opened.add);
      await phone.start();
      await receive('Messaging#onMessageOpenedApp', {
        'data': {'url': '/mensajes/2'},
      });
      await pumpEventQueue();
      expect(opened, ['/tareas/7', '/mensajes/2']);
    });

    test('si Google no responde, lo dice con palabras', () async {
      messenger.setMockMethodCallHandler(
        channel,
        (call) async =>
            throw PlatformException(code: 'firebase_messaging', message: 'SERVICE_NOT_AVAILABLE'),
      );
      await expectLater(phone.register(), throwsA(isA<ApiException>()));
      expect(await phone.unregister(), isFalse);
      expect(await phone.isAllowed(), isFalse);
    });
  });
}

class _EarlyTap extends FakeNotices {
  @override
  Future<void> start() async => tapped.add('/tareas/3');
}
