import 'dart:convert';

import 'package:cross_file/cross_file.dart';
import 'package:flutter/foundation.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tetas_mobile/services/api_client.dart';

import 'support/fake_server.dart';

void main() {
  late FakeServer server;
  late ApiClient client;

  setUp(() {
    server = FakeServer.of('leo');
    client = ApiClient('http://servidor.test', client: server.client)..refreshToken = 'renovar';
  });

  test('pide la llave una sola vez aunque haya varias llamadas a la vez', () async {
    await Future.wait([client.get('classes'), client.get('today'), client.get('chats')]);

    expect(server.sent('POST', 'session/refresh'), hasLength(1));
    expect(server.sent('GET', 'today').single.headers['Authorization'], 'Bearer llave');
  });

  test('si la llave ya no sirve, la renueva y repite la llamada', () async {
    await client.get('today');
    server.fail('GET', 'classes', 401, 'Tu sesión terminó.');

    await expectLater(client.get('classes'), throwsA(isA<ApiException>()));

    expect(server.sent('POST', 'session/refresh'), hasLength(2));
    expect(server.sent('GET', 'classes'), hasLength(2));
  });

  test('si tampoco puede renovarla, avisa de que la sesión terminó', () async {
    server.fail('POST', 'session/refresh', 401, 'Entra otra vez.');
    var lost = 0;
    client.onSessionLost = () => lost++;

    await expectLater(
      client.get('today'),
      throwsA(isA<ApiException>().having((e) => e.message, 'mensaje', 'Entra otra vez.')),
    );

    expect(lost, 1);
    expect(client.refreshToken, isNull);
  });

  test('sin conexión no cierra la sesión', () async {
    server.offline = true;
    var lost = 0;
    client.onSessionLost = () => lost++;

    await expectLater(
      client.get('today'),
      throwsA(isA<ApiException>().having((e) => e.isOffline, 'offline', true)),
    );

    expect(lost, 0);
    expect(client.refreshToken, 'renovar');
  });

  test('explica los errores con las palabras del servidor', () async {
    server.fail('POST', 'join/ZZZZZZ', 404, 'No encontramos una clase con ese código.');
    server.on('POST', 'join/AAAAAA', '<html>', 502);

    await expectLater(
      client.post('join/ZZZZZZ'),
      throwsA(
        isA<ApiException>().having(
          (e) => '$e',
          'texto',
          'No encontramos una clase con ese código.',
        ),
      ),
    );
    await expectLater(
      client.post('join/AAAAAA'),
      throwsA(
        isA<ApiException>().having((e) => '$e', 'texto', contains('Inténtalo en un momento')),
      ),
    );
  });

  test('sube los archivos con su nombre y deja fuera los campos vacíos', () async {
    await client.upload(
      'assignments/3/submission',
      fields: {'Body': 'Mi respuesta', 'DueAt': null},
      files: [
        XFile.fromData(
          Uint8List.fromList(utf8.encode('hola')),
          name: 'cuaderno.jpg',
          path: 'cuaderno.jpg',
        ),
      ],
    );

    final body = utf8.decode(
      server.sent('POST', 'assignments/3/submission').single.bodyBytes,
      allowMalformed: true,
    );
    expect(body, contains('name="Body"'));
    expect(body, contains('Mi respuesta'));
    expect(body, contains('filename="cuaderno.jpg"'));
    expect(body, isNot(contains('DueAt')));
  });

  test('cada cambio guardado avisa a las pantallas', () async {
    var changes = 0;
    client.changes.addListener(() => changes++);

    await client.get('classes');
    expect(changes, 0);
    await client.post('notifications/read');
    expect(changes, 1);
  });
}
