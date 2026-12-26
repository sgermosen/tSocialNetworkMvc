import 'package:flutter_test/flutter_test.dart';
import 'package:tetas_mobile/services/api_client.dart';
import 'package:tetas_mobile/services/api_service.dart';
import 'package:tetas_mobile/services/session_store.dart';
import 'package:tetas_mobile/state/session_state.dart';

import 'support/app.dart';
import 'support/fake_server.dart';

void main() {
  late FakeServer server;
  late MemoryStore store;
  late SessionState session;

  setUp(() {
    server = FakeServer.of('leo');
    store = MemoryStore();
    final client = ApiClient('http://servidor.test', client: server.client);
    session = SessionState(ApiService(client), FakeLive(client), store);
  });

  SavedSession saved() =>
      SavedSession('renovar', server.session['account'] as Map<String, dynamic>);

  test('sin nada guardado empieza en la bienvenida', () async {
    await session.start();
    expect(session.status, SessionStatus.signedOut);
  });

  test('entra sola con la sesión guardada, también sin conexión', () async {
    store.saved = saved();
    server.offline = true;
    await session.start();

    expect(session.status, SessionStatus.signedIn);
    expect(session.me.name, 'Leo');
    expect(store.saved, isNotNull);
  });

  test('si el servidor ya no reconoce la sesión, borra lo guardado', () async {
    store.saved = saved();
    server.fail('POST', 'session/refresh', 401, 'Entra otra vez.');
    await session.start();
    await pumpEventQueue();

    expect(session.status, SessionStatus.signedOut);
    expect(store.saved, isNull);
  });

  test('al cerrar sesión no queda nada en el teléfono', () async {
    server.on('POST', 'session', server.session);
    await session.login('leo@ejemplo.test', 'una-clave');
    expect(store.saved?.refreshToken, 'renovar');

    await session.logout();

    expect(server.sent('POST', 'session/close').single.body, contains('renovar'));
    expect(store.saved, isNull);
    expect(session.account, isNull);
    expect(session.api.client.imageHeaders, isEmpty);
  });

  test('cierra la sesión del teléfono aunque no haya conexión', () async {
    store.saved = saved();
    await session.start();
    server.offline = true;

    await session.logout();

    expect(session.status, SessionStatus.signedOut);
    expect(store.saved, isNull);
  });
}
