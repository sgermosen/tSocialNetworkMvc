import 'dart:convert';
import 'dart:io';

import 'package:flutter/services.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:tetas_mobile/models/notice.dart';

import 'support/app.dart';
import 'support/fake_server.dart';

void main() {
  testWidgets('con un código ve la clase antes de crear su cuenta', (tester) async {
    final phone = await TestPhone.open(tester, signedIn: false, server: FakeServer.of('marta'));
    final code = phone.server.invitation.split('/').last;

    await tester.enterText(find.byType(EditableText), code);
    await phone.tap('Buscar');

    expect(find.text('Marta Rosario · 9 estudiantes'), findsOneWidget);
    await phone.tap('Crear mi cuenta y entrar');
    expect(find.textContaining(code), findsOneWidget);
  });

  testWidgets('si la clave no coincide, lo dice y deja corregir', (tester) async {
    final phone = await TestPhone.open(tester, signedIn: false);
    phone.server.fail('POST', 'session', 400, 'El correo o la contraseña no coinciden.');

    await phone.tap('Entrar');
    await phone.write('Correo', 'leo@ejemplo.test');
    await phone.write('Contraseña', 'otra-clave');
    await tester.tap(find.widgetWithText(FilledButton, 'Entrar'));
    await tester.pumpAndSettle();
    expect(find.text('El correo o la contraseña no coinciden.'), findsOneWidget);

    phone.server.on('POST', 'session', phone.server.session);
    await tester.tap(find.widgetWithText(FilledButton, 'Entrar'));
    await tester.pumpAndSettle();
    expect(find.text('Por entregar'), findsOneWidget);
  });

  testWidgets('la respuesta a medias sigue ahí al volver', (tester) async {
    final phone = await TestPhone.open(tester);
    await _openClassTab(phone, 'Tareas');
    final work = _pending(phone.server);
    phone.server.on('GET', 'assignments/3', work);
    await phone.tap('Problemas de fracciones, página 42');

    await phone.show(TestPhone.field('Tu respuesta'));
    await phone.write('Tu respuesta', 'Los tres primeros están hechos');
    await phone.back();
    await phone.tap('Problemas de fracciones, página 42');

    expect(find.text('Los tres primeros están hechos'), findsOneWidget);
  });

  testWidgets('al cerrar sesión se borran las respuestas a medias', (tester) async {
    final phone = await TestPhone.open(tester, preferences: {'draft.tarea-3-leo': 'Mi respuesta'});
    final preferences = await SharedPreferences.getInstance();
    expect(preferences.getKeys(), contains('draft.tarea-3-leo'));

    await phone.tap('Tú');
    await phone.show(find.text('Cerrar sesión'));
    await phone.tap('Cerrar sesión');
    await phone.tap(find.widgetWithText(FilledButton, 'Cerrar sesión'));

    expect(find.text('Buscar'), findsOneWidget);
    expect(preferences.getKeys(), isEmpty);
    expect(phone.store.saved, isNull);
  });

  testWidgets('entrega su tarea', (tester) async {
    final phone = await TestPhone.open(tester);
    final delivered = phone.server.copy<Map<String, dynamic>>('assignments/3');
    phone.server.on('GET', 'assignments/3', _pending(phone.server));
    phone.server.on('POST', 'assignments/3/submission', delivered);
    await _openClassTab(phone, 'Tareas');
    await phone.tap('Problemas de fracciones, página 42');

    await phone.show(find.text('Entregar'));
    await phone.tap('Entregar');
    expect(find.text('Escribe tu respuesta o adjunta tu trabajo.'), findsOneWidget);

    await phone.write('Tu respuesta', 'Aquí está');
    await phone.tap('Entregar');

    final sent = phone.server.sent('POST', 'assignments/3/submission').single;
    expect(utf8.decode(sent.bodyBytes), contains('Aquí está'));
    expect(find.text('Tu entrega'), findsOneWidget);
  });

  testWidgets('recupera la foto si Android cerró la app al usar la cámara', (tester) async {
    final phone = await TestPhone.open(tester);
    phone.server.on('GET', 'assignments/3', _pending(phone.server));
    final photo = File('${Directory.systemTemp.createTempSync('tetas').path}/cuaderno.png')
      ..writeAsBytesSync(base64Decode(_pixel));
    addTearDown(() => photo.parent.deleteSync(recursive: true));
    tester.binding.defaultBinaryMessenger.setMockMethodCallHandler(
      const MethodChannel('plugins.flutter.io/image_picker'),
      (call) async => call.method == 'retrieve'
          ? {
              'type': 'image',
              'path': photo.path,
              'pathList': [photo.path],
            }
          : null,
    );

    await tester.runAsync(() async {
      await _openClassTab(phone, 'Tareas');
      await phone.tap('Problemas de fracciones, página 42');
      await Future<void>.delayed(const Duration(milliseconds: 200));
    });
    await tester.pumpAndSettle();

    await phone.show(find.text('cuaderno.png'));
    expect(find.text('cuaderno.png'), findsOneWidget);
  });

  testWidgets('responde un quiz y ve su resultado', (tester) async {
    final phone = await TestPhone.open(tester);
    Map<String, dynamic> attempt({bool finished = false}) => {
      'id': 50,
      'quiz': phone.server.copy<Map<String, dynamic>>('quizzes/1'),
      'person': (phone.server.session['account'] as Map)['person'],
      'finishedAt': finished ? '2026-03-01T15:00:00Z' : null,
      'correct': finished ? 1 : 0,
      'total': 1,
      'questions': [
        {
          'id': 9,
          'text': '¿Cuánto es la mitad de 8?',
          'explanation': null,
          'chosenId': finished ? 91 : null,
          'correctId': finished ? 91 : null,
          'options': [
            {'id': 91, 'text': 'Cuatro'},
            {'id': 92, 'text': 'Seis'},
          ],
        },
      ],
    };
    phone.server.on('POST', 'quizzes/1/attempts', attempt());
    phone.server.on('GET', 'attempts/50', attempt());
    phone.server.on('POST', 'attempts/50/finish', attempt(finished: true));

    await _openClassTab(phone, 'Quizzes');
    await phone.tap('Repaso de fracciones');
    await phone.tap('Empezar');
    await phone.tap('Cuatro');
    expect(phone.server.sent('POST', 'attempts/50/answers').single.url.queryParameters, {
      'questionId': '9',
      'optionId': '91',
    });

    await phone.tap('Entregar el quiz');
    await phone.tap(find.widgetWithText(FilledButton, 'Entregar'));
    expect(find.text('¡Excelente!'), findsOneWidget);
  });

  testWidgets('sin conexión muestra lo último y lo avisa', (tester) async {
    final phone = await TestPhone.open(tester);
    expect(find.text('Por entregar'), findsOneWidget);

    phone.server.offline = true;
    await tester.fling(find.text('Por entregar'), const Offset(0, 500), 1200);
    await tester.pumpAndSettle();

    expect(find.text('Sin conexión. Esto es lo último que se cargó.'), findsOneWidget);
    expect(find.text('Por entregar'), findsOneWidget);
  });

  testWidgets('un aviso nuevo aparece arriba de la barra y abre su pantalla', (tester) async {
    final phone = await TestPhone.open(tester);
    phone.live.arrived.add(
      Notice.fromJson({
        'id': 90,
        'kind': 'assignment',
        'message': 'Nueva tarea en Matemáticas: «Decimales»',
        'url': '/tareas/3',
        'createdAt': '2026-03-01T15:00:00Z',
        'isRead': false,
      }),
    );
    await tester.pump(const Duration(seconds: 1));

    await tester.tap(find.text('Nueva tarea en Matemáticas: «Decimales»'));
    await tester.pumpAndSettle();
    expect(find.text('Problemas de fracciones, página 42'), findsOneWidget);
    expect(find.text('Nueva tarea en Matemáticas: «Decimales»'), findsNothing);
  });

  testWidgets('lo que la app no tiene se abre en la web', (tester) async {
    final opened = <Object?>[];
    tester.binding.defaultBinaryMessenger.setMockMethodCallHandler(
      const MethodChannel('plugins.flutter.io/url_launcher'),
      (call) async {
        opened.add((call.arguments as Map<Object?, Object?>)['url']);
        return true;
      },
    );
    final phone = await TestPhone.open(tester);
    phone.live.arrived.add(
      Notice.fromJson({
        'id': 92,
        'kind': 'report',
        'message': 'Denunciaron un comentario de Diego Santos',
        'url': '/admin',
      }),
    );
    await tester.pump(const Duration(seconds: 1));

    await phone.tap('Denunciaron un comentario de Diego Santos');
    expect(opened, ['http://servidor.test/admin']);
  });

  testWidgets('silenciar una clase se ve en su portada y se puede deshacer', (tester) async {
    final server = FakeServer.of('leo');
    Map<String, dynamic> room(bool muted) =>
        server.copy<Map<String, dynamic>>('classes/1')..['muted'] = muted;
    final phone = await TestPhone.open(tester, server: server);
    await phone.tap('Clases');
    await phone.tap('Matemáticas');

    server.on('POST', 'classes/1/mute', room(true));
    await phone.tap(find.byTooltip('Opciones de la clase'));
    await phone.tap('Silenciar la clase');
    expect(server.sent('POST', 'classes/1/mute').single.url.queryParameters, {'muted': 'true'});
    expect(find.bySemanticsLabel(RegExp('Clase silenciada')), findsOneWidget);

    server.on('POST', 'classes/1/mute', room(false));
    await phone.tap(find.byTooltip('Opciones de la clase'));
    await phone.tap('Recibir todos los avisos');
    expect(server.sent('POST', 'classes/1/mute').last.url.queryParameters, {'muted': 'false'});
    expect(find.bySemanticsLabel(RegExp('Clase silenciada')), findsNothing);
  });

  testWidgets('lo que pasa en una clase silenciada no interrumpe', (tester) async {
    final phone = await TestPhone.open(tester);
    Notice notice(bool quiet) => Notice.fromJson({
      'id': 91,
      'kind': 'post',
      'message': 'Diego publicó en Matemáticas',
      'url': '/publicaciones/1',
      'quiet': quiet,
    });

    phone.live.arrived.add(notice(true));
    await tester.pump(const Duration(seconds: 1));
    expect(find.text('Diego publicó en Matemáticas'), findsNothing);

    phone.live.arrived.add(notice(false));
    await tester.pump(const Duration(seconds: 1));
    expect(find.text('Diego publicó en Matemáticas'), findsOneWidget);
    await tester.pumpAndSettle(const Duration(seconds: 7));
  });
}

const _pixel =
    'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==';

Future<void> _openClassTab(TestPhone phone, String tab) async {
  await phone.tap('Clases');
  await phone.tap('Matemáticas');
  await phone.tap(find.widgetWithText(Tab, tab));
}

Map<String, dynamic> _pending(FakeServer server) =>
    server.copy<Map<String, dynamic>>('assignments/3')
      ..['mySubmission'] = null
      ..['status'] = 'pending'
      ..['canSubmit'] = true;
