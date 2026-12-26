import 'package:material_ui/material_ui.dart';

class Palette {
  static const pencil = Color(0xFFFFC83D);
  static const onPencil = Color(0xFF2F2300);
  static const label = Color(0xFFFFFDF6);
  static const labelInk = Color(0xFF16241D);
  static const wood = Color(0xFF8A6238);
  static const chalkboard = Color(0xFF1C4D3C);
  static const chalk = Color(0xFFDCEBE3);
  static const stage = Color(0xFF143D2F);

  static const light = Palette(
    paper: Color(0xFFF1F5F2),
    sheet: Color(0xFFFFFFFF),
    well: Color(0xFFE6EDE8),
    ink: Color(0xFF16241D),
    inkSoft: Color(0xFF4A5B52),
    line: Color(0xFFD0DBD4),
    lineStrong: Color(0xFF778A7F),
    board: Color(0xFF1F5A45),
    boardDeep: Color(0xFF143D2F),
    boardText: Color(0xFF1F5A45),
    tint: Color(0xFFDCEBE3),
    marker: Color(0xFFFFE08A),
    pen: Color(0xFFB92F26),
    penSoft: Color(0xFFFBE7E4),
    ok: Color(0xFF1B6E43),
    okSoft: Color(0xFFDCF1E4),
    warn: Color(0xFF7A4E00),
    warnSoft: Color(0xFFFFF0C9),
  );

  static const dark = Palette(
    paper: Color(0xFF101D17),
    sheet: Color(0xFF182A22),
    well: Color(0xFF22382E),
    ink: Color(0xFFECF3EE),
    inkSoft: Color(0xFFADC0B6),
    line: Color(0xFF2C453A),
    lineStrong: Color(0xFF678576),
    board: Color(0xFF2F7D61),
    boardDeep: Color(0xFF0C1712),
    boardText: Color(0xFF8FD6B8),
    tint: Color(0xFF21443A),
    marker: Color(0xFF6B5310),
    pen: Color(0xFFFF8F85),
    penSoft: Color(0xFF4A211D),
    ok: Color(0xFF84D9AB),
    okSoft: Color(0xFF173E2B),
    warn: Color(0xFFFFD97A),
    warnSoft: Color(0xFF443512),
  );

  final Color paper;
  final Color sheet;
  final Color well;
  final Color ink;
  final Color inkSoft;
  final Color line;
  final Color lineStrong;
  final Color board;
  final Color boardDeep;
  final Color boardText;
  final Color tint;
  final Color marker;
  final Color pen;
  final Color penSoft;
  final Color ok;
  final Color okSoft;
  final Color warn;
  final Color warnSoft;

  const Palette({
    required this.paper,
    required this.sheet,
    required this.well,
    required this.ink,
    required this.inkSoft,
    required this.line,
    required this.lineStrong,
    required this.board,
    required this.boardDeep,
    required this.boardText,
    required this.tint,
    required this.marker,
    required this.pen,
    required this.penSoft,
    required this.ok,
    required this.okSoft,
    required this.warn,
    required this.warnSoft,
  });

  static Palette of(BuildContext context) =>
      Theme.of(context).brightness == Brightness.dark ? dark : light;
}

class ClassColor {
  static const Map<String, ClassColor> all = {
    'rojo': ClassColor(Color(0xFFCF3F37), Color(0xFF992A24), Colors.white),
    'naranja': ClassColor(Color(0xFFE8772E), Color(0xFFB4531A), Color(0xFF2B1300)),
    'amarillo': ClassColor(Color(0xFFF0B429), Color(0xFFBB8206), Color(0xFF2E2100)),
    'verde': ClassColor(Color(0xFF2E8049), Color(0xFF22643A), Colors.white),
    'turquesa': ClassColor(Color(0xFF148289), Color(0xFF0D5D63), Colors.white),
    'azul': ClassColor(Color(0xFF2F6FC4), Color(0xFF1F4F91), Colors.white),
    'morado': ClassColor(Color(0xFF7A57B8), Color(0xFF573B89), Colors.white),
    'rosado': ClassColor(Color(0xFFC43F78), Color(0xFF962D5B), Colors.white),
  };

  final Color color;
  final Color deep;
  final Color on;

  const ClassColor(this.color, this.deep, this.on);

  Color get onDeep => deep.computeLuminance() > .2 ? on : Colors.white;

  static ClassColor of(String? name) => all[name] ?? all['azul']!;
}

ThemeData buildTheme(Brightness brightness) {
  final dark = brightness == Brightness.dark;
  final p = dark ? Palette.dark : Palette.light;
  const title = 'Gabarito';
  const text = 'Atkinson';

  final scheme = ColorScheme.fromSeed(seedColor: p.board, brightness: brightness).copyWith(
    primary: p.board,
    onPrimary: Colors.white,
    secondary: p.boardText,
    onSecondary: dark ? p.boardDeep : Colors.white,
    surface: p.sheet,
    onSurface: p.ink,
    onSurfaceVariant: p.inkSoft,
    outline: p.lineStrong,
    outlineVariant: p.line,
    error: p.pen,
    onError: dark ? p.boardDeep : Colors.white,
  );

  final rounded = RoundedRectangleBorder(borderRadius: BorderRadius.circular(8));
  const buttonText = TextStyle(
    fontFamily: text,
    fontWeight: FontWeight.w700,
    fontSize: 16.5,
    letterSpacing: 0,
  );
  TextStyle style(
    double size,
    double height, {
    String family = text,
    FontWeight? weight,
    Color? color,
  }) => TextStyle(
    fontFamily: family,
    fontWeight: weight,
    fontSize: size,
    height: height,
    letterSpacing: 0,
    color: color ?? p.ink,
  );
  WidgetStateColor whenChosen(Color chosen, Color other, [Color? disabled]) =>
      WidgetStateColor.resolveWith(
        (states) => states.contains(WidgetState.selected)
            ? chosen
            : states.contains(WidgetState.disabled)
            ? disabled ?? other
            : other,
      );
  OutlineInputBorder border(Color color, [double width = 1]) => OutlineInputBorder(
    borderRadius: BorderRadius.circular(8),
    borderSide: BorderSide(color: color, width: width),
  );

  return ThemeData(
    brightness: brightness,
    colorScheme: scheme,
    fontFamily: text,
    scaffoldBackgroundColor: p.paper,
    dividerColor: p.line,
    splashFactory: InkSparkle.splashFactory,
    textTheme: TextTheme(
      displaySmall: style(34, 1.1, family: title, weight: FontWeight.w800),
      headlineMedium: style(27, 1.15, family: title, weight: FontWeight.w700),
      titleLarge: style(21, 1.2, family: title, weight: FontWeight.w700),
      titleMedium: style(17, 1.25, family: title, weight: FontWeight.w600),
      titleSmall: style(15, 1.25, family: title, weight: FontWeight.w600, color: p.inkSoft),
      bodyLarge: style(16.5, 1.45),
      bodyMedium: style(16.5, 1.45),
      bodySmall: style(14.5, 1.4, color: p.inkSoft),
      labelLarge: buttonText,
    ),
    appBarTheme: AppBarTheme(
      backgroundColor: dark ? p.boardDeep : Palette.stage,
      foregroundColor: Colors.white,
      elevation: 0,
      scrolledUnderElevation: 0,
      centerTitle: false,
      titleTextStyle: const TextStyle(
        fontFamily: title,
        fontWeight: FontWeight.w700,
        fontSize: 21,
        letterSpacing: 0,
        color: Colors.white,
      ),
    ),
    filledButtonTheme: FilledButtonThemeData(
      style: FilledButton.styleFrom(
        minimumSize: const Size(48, 48),
        padding: const EdgeInsets.symmetric(horizontal: 20, vertical: 12),
        shape: rounded,
        textStyle: buttonText,
        backgroundColor: p.board,
        foregroundColor: Colors.white,
      ),
    ),
    outlinedButtonTheme: OutlinedButtonThemeData(
      style: OutlinedButton.styleFrom(
        minimumSize: const Size(48, 48),
        padding: const EdgeInsets.symmetric(horizontal: 18, vertical: 12),
        shape: rounded,
        textStyle: buttonText,
        foregroundColor: p.ink,
        side: BorderSide(color: p.lineStrong),
      ),
    ),
    textButtonTheme: TextButtonThemeData(
      style: TextButton.styleFrom(
        minimumSize: const Size(48, 48),
        shape: rounded,
        textStyle: buttonText,
        foregroundColor: p.boardText,
      ),
    ),
    iconButtonTheme: IconButtonThemeData(
      style: IconButton.styleFrom(minimumSize: const Size(48, 48)),
    ),
    inputDecorationTheme: InputDecorationTheme(
      filled: true,
      fillColor: p.sheet,
      contentPadding: const EdgeInsets.symmetric(horizontal: 14, vertical: 14),
      hintStyle: TextStyle(color: p.inkSoft),
      errorMaxLines: 3,
      helperMaxLines: 3,
      helperStyle: TextStyle(fontSize: 14, color: p.inkSoft),
      errorStyle: TextStyle(fontSize: 14, color: p.pen, fontWeight: FontWeight.w600),
      border: border(p.lineStrong),
      enabledBorder: border(p.lineStrong),
      disabledBorder: border(p.line),
      focusedBorder: border(p.boardText, 2),
      errorBorder: border(p.pen),
      focusedErrorBorder: border(p.pen, 2),
    ),
    checkboxTheme: CheckboxThemeData(
      side: BorderSide(color: p.lineStrong, width: 1.6),
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(4)),
    ),
    dialogTheme: DialogThemeData(
      backgroundColor: p.sheet,
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(14)),
      titleTextStyle: TextStyle(
        fontFamily: title,
        fontWeight: FontWeight.w700,
        fontSize: 21,
        height: 1.2,
        color: p.ink,
      ),
      contentTextStyle: TextStyle(fontFamily: text, fontSize: 16, height: 1.45, color: p.inkSoft),
    ),
    datePickerTheme: DatePickerThemeData(
      backgroundColor: p.sheet,
      surfaceTintColor: Colors.transparent,
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(14)),
      headerBackgroundColor: dark ? p.well : p.board,
      headerForegroundColor: Colors.white,
      headerHeadlineStyle: const TextStyle(
        fontFamily: title,
        fontWeight: FontWeight.w700,
        fontSize: 28,
      ),
      headerHelpStyle: const TextStyle(fontFamily: text, fontSize: 15),
      weekdayStyle: TextStyle(fontFamily: text, fontSize: 14.5, color: p.inkSoft),
      dayStyle: const TextStyle(fontFamily: text, fontSize: 16),
      dayBackgroundColor: whenChosen(p.board, Colors.transparent),
      dayForegroundColor: whenChosen(Colors.white, p.ink, p.lineStrong),
      todayBackgroundColor: whenChosen(p.board, Colors.transparent),
      todayForegroundColor: whenChosen(Colors.white, p.boardText),
      todayBorder: BorderSide(color: p.boardText, width: 1.5),
      dividerColor: p.line,
    ),
    timePickerTheme: TimePickerThemeData(
      backgroundColor: p.sheet,
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(14)),
      helpTextStyle: TextStyle(
        fontFamily: text,
        fontSize: 16,
        fontWeight: FontWeight.w700,
        color: p.ink,
      ),
      hourMinuteShape: rounded,
      hourMinuteColor: whenChosen(p.tint, p.well),
      hourMinuteTextColor: whenChosen(p.boardText, p.ink),
      hourMinuteTextStyle: const TextStyle(
        fontFamily: title,
        fontWeight: FontWeight.w700,
        fontSize: 52,
      ),
      dayPeriodShape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(8),
        side: BorderSide(color: p.lineStrong),
      ),
      dayPeriodColor: whenChosen(p.tint, p.sheet),
      dayPeriodTextColor: whenChosen(p.boardText, p.inkSoft),
      dayPeriodTextStyle: const TextStyle(
        fontFamily: text,
        fontWeight: FontWeight.w700,
        fontSize: 16,
      ),
      dialBackgroundColor: p.well,
      dialHandColor: p.board,
      dialTextColor: whenChosen(Colors.white, p.ink),
      dialTextStyle: const TextStyle(fontFamily: text, fontSize: 17),
      entryModeIconColor: p.inkSoft,
    ),
    bottomSheetTheme: BottomSheetThemeData(
      backgroundColor: p.sheet,
      modalBackgroundColor: p.sheet,
      showDragHandle: true,
      dragHandleColor: p.lineStrong,
      shape: const RoundedRectangleBorder(
        borderRadius: BorderRadius.vertical(top: Radius.circular(18)),
      ),
    ),
    popupMenuTheme: PopupMenuThemeData(
      color: p.sheet,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(10),
        side: BorderSide(color: p.line),
      ),
      textStyle: TextStyle(fontFamily: text, fontSize: 16, color: p.ink),
    ),
    snackBarTheme: SnackBarThemeData(
      behavior: SnackBarBehavior.floating,
      backgroundColor: dark ? p.well : p.ink,
      contentTextStyle: const TextStyle(
        fontFamily: text,
        fontSize: 16,
        fontWeight: FontWeight.w600,
        color: Colors.white,
      ),
      actionTextColor: Palette.pencil,
      shape: rounded,
    ),
    progressIndicatorTheme: ProgressIndicatorThemeData(
      color: p.boardText,
      linearTrackColor: p.well,
      linearMinHeight: 8,
      borderRadius: BorderRadius.circular(4),
    ),
    listTileTheme: ListTileThemeData(iconColor: p.boardText, minVerticalPadding: 12),
  );
}
