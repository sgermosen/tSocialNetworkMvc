import 'dart:ui';

import 'package:intl/intl.dart';

class Words {
  static const _withComma = {'AR', 'BO', 'BR', 'CL', 'CO', 'CR', 'EC', 'ES', 'PY', 'UY', 'VE'};
  static final String _locale = _withComma.contains(PlatformDispatcher.instance.locale.countryCode)
      ? 'es'
      : 'es_MX';
  static final NumberFormat _score = NumberFormat('0.##', _locale);
  static final NumberFormat _points = NumberFormat.decimalPattern(_locale);

  static String count(int value, String one, String many) => '$value ${value == 1 ? one : many}';

  static String score(double? value) => value == null ? '' : _score.format(value);

  static String points(int value) => '${_points.format(value)} ${value == 1 ? 'punto' : 'puntos'}';

  static bool contains(String text, String search) => _plain(text).contains(_plain(search.trim()));

  static String _plain(String text) {
    const marked = 'áéíóúüñ';
    const plain = 'aeiouun';
    return text
        .toLowerCase()
        .split('')
        .map((letter) => marked.contains(letter) ? plain[marked.indexOf(letter)] : letter)
        .join();
  }

  static double? parseScore(String text) => double.tryParse(text.trim().replaceAll(',', '.'));

  static String fileSize(int bytes) {
    if (bytes < 1024 * 1024) {
      return '${(bytes / 1024).ceil().clamp(1, 1024)} KB';
    }
    return '${NumberFormat('0.#', _locale).format(bytes / 1024 / 1024)} MB';
  }
}
