import 'package:intl/intl.dart';

class Dates {
  static bool use24Hours = false;

  static DateTime parse(String value) {
    final date = DateTime.parse(value);
    return date.isUtc ? date.toLocal() : DateTime.parse('${value}Z').toLocal();
  }

  static DateTime? tryParse(dynamic value) =>
      value is String && value.isNotEmpty ? parse(value) : null;

  static int daysFromToday(DateTime date) {
    final now = DateTime.now();
    return DateTime.utc(
      date.year,
      date.month,
      date.day,
    ).difference(DateTime.utc(now.year, now.month, now.day)).inDays;
  }

  static String time(DateTime date) => DateFormat(
    use24Hours ? 'H:mm' : 'h:mm a',
    'es',
  ).format(date).replaceAll('\u202f', '\u00a0').replaceAll(' ', '\u00a0');

  static String clock(String value) => time(DateTime.parse('2000-01-01 $value'));

  static String when(DateTime date) {
    final day = switch (daysFromToday(date)) {
      0 => 'hoy',
      1 => 'mañana',
      -1 => 'ayer',
      _ => shortDay(date),
    };
    return '$day, ${time(date)}';
  }

  static String opening(DateTime date) {
    final day = switch (daysFromToday(date)) {
      0 => 'hoy',
      1 => 'mañana',
      _ => 'el ${DateFormat('EEEE', 'es').format(date)}',
    };
    final hour = time(date);
    return '$day a ${hour.startsWith('1:') ? 'la' : 'las'} $hour';
  }

  static String ago(DateTime date) {
    final elapsed = DateTime.now().difference(date);
    if (elapsed.inMinutes < 1) {
      return 'ahora';
    }
    if (elapsed.inMinutes < 60) {
      return 'hace ${elapsed.inMinutes} min';
    }
    final days = daysFromToday(date);
    if (days == 0) {
      return 'hace ${elapsed.inHours} h';
    }
    return days == -1 ? 'ayer' : shortDay(date);
  }

  static String day(DateTime date) => switch (daysFromToday(date)) {
    0 => 'Hoy',
    1 => 'Mañana',
    -1 => 'Ayer',
    _ => longDay(date),
  };

  static String longDay(DateTime date) {
    final format = date.year == DateTime.now().year ? "EEEE d 'de' MMMM" : "d 'de' MMMM 'de' y";
    return capital(DateFormat(format, 'es').format(date));
  }

  static String shortDay(DateTime date) {
    final format = date.year == DateTime.now().year ? 'EEE d MMM' : 'd MMM y';
    return DateFormat(format, 'es').format(date).replaceAll('.', '');
  }

  static String weekday(DateTime date) => DateFormat('EEE', 'es').format(date).replaceAll('.', '');

  static String month(DateTime date) => DateFormat('MMM', 'es').format(date).replaceAll('.', '');

  static String capital(String text) =>
      text.isEmpty ? text : text[0].toUpperCase() + text.substring(1);
}
