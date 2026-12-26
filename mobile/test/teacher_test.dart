import 'dart:convert';

import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';

import 'support/app.dart';

void main() {
  testWidgets('la pizarra dice qué hay por hacer', (tester) async {
    await TestPhone.open(tester, who: 'marta');

    expect(find.textContaining('2 entregas', findRichText: true), findsOneWidget);
    expect(find.text('Por calificar'), findsOneWidget);
    expect(find.text('2 por calificar'), findsWidgets);
  });

  testWidgets('califica, y la nota no se pierde al desplazarse', (tester) async {
    final phone = await _openWork(tester);
    phone.server.on(
      'POST',
      'assignments/3/submissions/${_leo(phone)}',
      phone.server.copy<Map<String, dynamic>>('assignments/3'),
    );

    await phone.show(TestPhone.field('Nota sobre 20'));
    await phone.write('Nota sobre 20', '25');
    await phone.show(find.textContaining('Guardar y seguir'));
    await phone.tap(find.textContaining('Guardar y seguir'));
    expect(find.text('La nota va de 0 a 20.'), findsOneWidget);

    await phone.write('Nota sobre 20', '18,5');
    await tester.drag(find.byType(SingleChildScrollView).first, const Offset(0, 2000));
    await tester.pumpAndSettle();
    await phone.show(find.text('18,5'));
    await phone.show(find.textContaining('Guardar y seguir'));
    await phone.tap(find.textContaining('Guardar y seguir'));

    final sent = phone.server.sent('POST', 'assignments/3/submissions/${_leo(phone)}').single;
    expect(jsonDecode(sent.body), {'score': 18.5, 'feedback': '', 'return': false});
  });

  testWidgets('devuelve una entrega para que la corrijan', (tester) async {
    final phone = await _openWork(tester);

    await phone.show(TestPhone.field('Comentario'));
    await phone.write('Comentario', 'Falta el ejercicio 5');
    await phone.show(find.text('Devolver para corregir'));
    phone.server.on(
      'POST',
      'assignments/3/submissions/${_leo(phone)}',
      phone.server.copy<Map<String, dynamic>>('assignments/3'),
    );
    await phone.tap('Devolver para corregir');

    final sent = phone.server.sent('POST', 'assignments/3/submissions/${_leo(phone)}').single;
    expect(jsonDecode(sent.body), {
      'score': null,
      'feedback': 'Falta el ejercicio 5',
      'return': true,
    });
  });

  testWidgets('una entrega corregida empieza con el comentario vacío', (tester) async {
    final phone = await TestPhone.open(tester, who: 'marta');
    final item = phone.server.copy<Map<String, dynamic>>('assignments/3');
    (item['submissions'] as List).firstWhere(
      (work) => work['student']['name'] == 'Leo Castillo',
    )['feedback'] = 'Falta el ejercicio 5';
    phone.server.on('GET', 'assignments/3', item);
    await phone.tap('Problemas de fracciones, página 42');
    await phone.show(find.text('Leo Castillo'));
    expect(find.text('Nueva versión'), findsOneWidget);
    await phone.tap('Leo Castillo');

    await phone.show(TestPhone.field('Comentario'));
    expect(find.text('Antes de esta versión le escribiste'), findsOneWidget);
    expect(find.text('Falta el ejercicio 5'), findsOneWidget);
    expect(tester.widget<EditableText>(TestPhone.field('Comentario')).controller.text, isEmpty);
  });

  testWidgets('acepta a quien pidió entrar', (tester) async {
    final phone = await TestPhone.open(tester, who: 'marta');
    final members = phone.server.copy<List<dynamic>>('classes/1/members');
    final waiting = members.firstWhere((m) => m['pending'] == true)..['pending'] = false;
    phone.server.on('POST', 'classes/1/members/${waiting['id']}/approve', members);
    await phone.tap('Clases');
    await phone.tap('Matemáticas');
    await tester.dragUntilVisible(
      find.widgetWithText(Tab, 'Personas'),
      find.byType(TabBar),
      const Offset(-120, 0),
    );
    await phone.tap(find.widgetWithText(Tab, 'Personas'));

    expect(find.text('Quieren entrar'), findsOneWidget);
    await phone.tap('Aceptar');
    expect(find.text('Quieren entrar'), findsNothing);
    expect(find.text('Paula Medrano ya está en la clase.'), findsOneWidget);
  });

  testWidgets('el formulario de la clase pide el nombre aunque esté arriba', (tester) async {
    final phone = await TestPhone.open(tester, who: 'marta', size: const Size(320, 568));
    await phone.tap('Clases');
    await tester.tap(find.byTooltip('Crear clase'));
    await tester.pumpAndSettle();

    await phone.show(find.widgetWithText(FilledButton, 'Crear clase'));
    await phone.tap(find.widgetWithText(FilledButton, 'Crear clase'));

    expect(phone.server.sent('POST', 'classes'), isEmpty);
    expect(find.textContaining('nombre', skipOffstage: false), findsWidgets);
  });

  testWidgets('un quiz sin respuesta correcta no se publica', (tester) async {
    final phone = await TestPhone.open(tester, who: 'marta');
    await phone.tap('Clases');
    await phone.tap('Matemáticas');
    await phone.tap(find.widgetWithText(Tab, 'Quizzes'));
    await phone.tap('Crear un quiz');
    await phone.write('Título', 'Las provincias');
    await phone.write('Pregunta 1', '¿Cuál es la capital?');
    await phone.write('Opción 1', 'Santo Domingo');
    await phone.write('Opción 2', 'Santiago');
    await phone.show(find.text('Publicar'));
    await phone.tap('Publicar');

    expect(find.text('Marca la respuesta correcta de la pregunta 1.'), findsOneWidget);
    expect(phone.server.sent('POST', 'classes/1/quizzes'), isEmpty);
  });
}

Future<TestPhone> _openWork(WidgetTester tester) async {
  final phone = await TestPhone.open(tester, who: 'marta');
  await phone.tap('Problemas de fracciones, página 42');
  await phone.show(find.text('Leo Castillo'));
  await phone.tap('Leo Castillo');
  return phone;
}

String _leo(TestPhone phone) =>
    (phone.server.copy<Map<String, dynamic>>('assignments/3')['submissions'] as List)
            .map((work) => work['student'] as Map)
            .firstWhere((person) => person['name'] == 'Leo Castillo')['id']
        as String;
