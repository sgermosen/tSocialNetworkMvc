import 'package:flutter_test/flutter_test.dart';
import 'package:tetas_mobile/models/assignment.dart';
import 'package:tetas_mobile/utils/dates.dart';
import 'package:tetas_mobile/utils/grade_file.dart';
import 'package:tetas_mobile/utils/words.dart';

import 'support/fake_server.dart';

void main() {
  test('las notas se leen con coma o con punto', () {
    expect(Words.parseScore('18,5'), 18.5);
    expect(Words.parseScore(' 7.25 '), 7.25);
    expect(Words.parseScore('diez'), isNull);
    expect(Words.score(18), '18');
    expect(Words.score(18.5), '18.5');
    expect(Words.score(null), '');
  });

  test('singular y plural', () {
    expect(Words.count(1, 'tarea', 'tareas'), '1 tarea');
    expect(Words.count(2, 'tarea', 'tareas'), '2 tareas');
    expect(Words.points(1), '1 punto');
  });

  test('buscar no depende de tildes ni mayúsculas', () {
    expect(Words.contains('Sofía Guzmán', 'sofia'), isTrue);
    expect(Words.contains('Núñez', 'NUN'), isTrue);
    expect(Words.contains('Leo', 'marta'), isFalse);
  });

  test('tamaño de los archivos', () {
    expect(Words.fileSize(10), '1 KB');
    expect(Words.fileSize(2 * 1024 * 1024 + 300 * 1024), '2.3 MB');
  });

  test('la hoja de notas no deja pasar fórmulas ni nombres imposibles', () {
    final book = FakeServer.of('marta').copy<Map<String, dynamic>>('classes/1/grades');
    (book['rows'] as List).first['student']['name'] = '=HYPERLINK("http://mal.test")';

    final lines = gradesToCsv(Gradebook.fromJson(book)).split('\r\n');

    expect(lines.first, startsWith('\ufeff"Estudiante";"Tabla de equivalencias (10)"'));
    expect(lines[1], startsWith('"\'=HYPERLINK(""http://mal.test"")";'));
    expect(gradeFileName('Lectura 5/6', 'A: tarde'), 'Notas de Lectura 5-6 A- tarde.csv');
    expect(gradeFileName('Lengua', null), 'Notas de Lengua.csv');
  });

  test('las fechas del servidor son UTC aunque no lo digan', () {
    expect(Dates.parse('2026-03-01T15:00:00'), Dates.parse('2026-03-01T15:00:00Z'));
    expect(Dates.tryParse(null), isNull);
    expect(Dates.tryParse(''), isNull);
  });

  test('las fechas cercanas se dicen con palabras', () {
    final now = DateTime.now();
    final noon = DateTime(now.year, now.month, now.day, 12);

    expect(Dates.when(noon), startsWith('hoy, '));
    expect(Dates.when(DateTime(now.year, now.month, now.day + 1, 12)), startsWith('mañana, '));
    expect(Dates.day(DateTime(now.year, now.month, now.day - 1)), 'Ayer');
    expect(Dates.ago(now.subtract(const Duration(seconds: 20))), 'ahora');
    expect(Dates.ago(now.subtract(const Duration(minutes: 5))), 'hace 5 min');
  });

  test('la apertura del horario se dice como se habla', () {
    final now = DateTime.now();
    String opening(int days, int hour) =>
        Dates.opening(DateTime(now.year, now.month, now.day + days, hour))
            .replaceAll('\u00a0', ' ');

    expect(opening(0, 8), 'hoy a las 8:00 a. m.');
    expect(opening(1, 13), 'mañana a la 1:00 p. m.');
    expect(opening(3, 11), matches(r'^el [a-záé]+ a las 11:00 a\. m\.$'));
  });

  test('la hora sigue el formato del teléfono', () {
    addTearDown(() => Dates.use24Hours = false);

    expect(Dates.clock('18:00'), '6:00\u00a0p.\u00a0m.');
    Dates.use24Hours = true;
    expect(Dates.clock('18:00'), '18:00');
  });
}
