import '../models/assignment.dart';
import 'words.dart';

String gradeFileName(String name, String? section) {
  final title = '$name ${section ?? ''}'.replaceAll(RegExp(r'[\\/:*?"<>|\x00-\x1f]+'), '-').trim();
  return 'Notas de $title.csv';
}

String gradesToCsv(Gradebook book) {
  final lines = [
    [
      'Estudiante',
      for (final item in book.assignments) '${item.title} (${Words.score(item.maxScore)})',
      'Promedio %',
    ],
    for (final row in book.rows)
      [
        row.student.name,
        for (final item in book.assignments) Words.score(row.cells[item.id]?.score),
        Words.score(row.average),
      ],
  ];
  return '\ufeff${lines.map((line) => line.map(_cell).join(';')).join('\r\n')}\r\n';
}

String _cell(String value) {
  final safe = RegExp(r'^[=+\-@\t\r]').hasMatch(value) ? "'$value" : value;
  return '"${safe.replaceAll('"', '""')}"';
}
