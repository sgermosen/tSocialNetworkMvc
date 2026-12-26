import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';
import 'package:tetas_mobile/screens/assignment_form_screen.dart';
import 'package:tetas_mobile/screens/assignment_screen.dart';
import 'package:tetas_mobile/screens/blocked_screen.dart';
import 'package:tetas_mobile/screens/chat_screen.dart';
import 'package:tetas_mobile/screens/class_form_screen.dart';
import 'package:tetas_mobile/screens/class_screen.dart';
import 'package:tetas_mobile/screens/community_screen.dart';
import 'package:tetas_mobile/screens/contacts_screen.dart';
import 'package:tetas_mobile/screens/delete_account_screen.dart';
import 'package:tetas_mobile/screens/forgot_screen.dart';
import 'package:tetas_mobile/screens/grade_screen.dart';
import 'package:tetas_mobile/screens/hours_screen.dart';
import 'package:tetas_mobile/screens/join_screen.dart';
import 'package:tetas_mobile/screens/login_screen.dart';
import 'package:tetas_mobile/screens/password_screen.dart';
import 'package:tetas_mobile/screens/person_screen.dart';
import 'package:tetas_mobile/screens/post_form_screen.dart';
import 'package:tetas_mobile/screens/post_screen.dart';
import 'package:tetas_mobile/screens/profile_form_screen.dart';
import 'package:tetas_mobile/screens/quiz_form_screen.dart';
import 'package:tetas_mobile/screens/quiz_screen.dart';
import 'package:tetas_mobile/screens/register_screen.dart';
import 'package:tetas_mobile/utils/navigation.dart';

import 'support/app.dart';

typedef Look = ({String name, Size size, double text, Brightness brightness});

const looks = <Look>[
  (name: 'claro', size: Size(390, 844), text: 1, brightness: Brightness.light),
  (name: 'oscuro', size: Size(390, 844), text: 1, brightness: Brightness.dark),
  (name: 'pequeño', size: Size(320, 568), text: 1, brightness: Brightness.light),
  (name: 'letra doble', size: Size(360, 740), text: 2, brightness: Brightness.light),
  (name: 'letra doble oscuro', size: Size(360, 740), text: 2, brightness: Brightness.dark),
  (name: 'tableta', size: Size(1180, 820), text: 1, brightness: Brightness.dark),
];

final _problems = <String>[];

void main() {
  setUp(_problems.clear);

  for (final look in looks) {
    for (final who in ['marta', 'leo']) {
      testWidgets('las pantallas de $who caben y se leen: ${look.name}', (tester) async {
        final handle = tester.ensureSemantics();
        final phone = await _open(tester, look, who);
        await _check(tester, look, 'Hoy');
        for (final tab in ['Clases', 'Mensajes', 'Avisos', 'Tú']) {
          await tester.tap(find.bySemanticsLabel(RegExp('^$tab')).last);
          await tester.pumpAndSettle();
          await _check(tester, look, tab);
        }

        final me = phone.session.me.person.id;
        final screens = <String, Widget>{
          for (final tab in ClassTab.values) 'clase ${tab.name}': ClassScreen(id: 1, tab: tab),
          'publicación': const PostScreen(id: 1),
          'tarea': const AssignmentScreen(id: 3),
          'tarea con nota': const AssignmentScreen(id: 1),
          'quiz': const QuizScreen(id: 1),
          'chat': const ChatScreen(id: 1),
          'contactos': const ContactsScreen(),
          'comunidad': const CommunityScreen(),
          'perfil': PersonScreen(id: me),
          'datos': const ProfileFormScreen(),
          'horario': const HoursScreen(),
          'bloqueados': const BlockedScreen(),
          'contraseña': const PasswordScreen(),
          'eliminar cuenta': const DeleteAccountScreen(),
          'publicar': const PostFormScreen(classId: 1),
          'entrar a una clase': const JoinScreen(),
          if (who == 'marta') ...{
            'calificar': GradeScreen(assignmentId: 3, studentId: _student(phone)),
            'crear clase': const ClassFormScreen(),
            'poner tarea': const AssignmentFormScreen(classId: 1),
            'crear quiz': const QuizFormScreen(classId: 1),
            'editar quiz': const QuizFormScreen(classId: 1, quizId: 1),
          },
        };
        for (final entry in screens.entries) {
          await _show(tester, look, entry.key, entry.value);
        }
        handle.dispose();
        expect(_problems.join('\n'), isEmpty);
      });
    }

    testWidgets('la entrada cabe y se lee: ${look.name}', (tester) async {
      final handle = tester.ensureSemantics();
      await _open(tester, look, 'leo', signedIn: false);
      await _check(tester, look, 'bienvenida');
      for (final entry in <String, Widget>{
        'entrar': const LoginScreen(),
        'registro': const RegisterScreen(),
        'contraseña olvidada': const ForgotScreen(),
        'código': const JoinScreen(),
      }.entries) {
        await _show(tester, look, entry.key, entry.value);
      }
      handle.dispose();
      expect(_problems.join('\n'), isEmpty);
    });
  }
}

Future<TestPhone> _open(WidgetTester tester, Look look, String who, {bool signedIn = true}) =>
    TestPhone.open(
      tester,
      who: who,
      signedIn: signedIn,
      size: look.size,
      textScale: look.text,
      brightness: look.brightness,
    );

Future<void> _show(WidgetTester tester, Look look, String name, Widget screen) async {
  final navigator = navigatorKey.currentState!;
  navigator.push<void>(MaterialPageRoute(builder: (_) => screen));
  await tester.pumpAndSettle();
  await _check(tester, look, name);
  navigator.pop();
  await tester.pumpAndSettle();
}

Future<void> _check(WidgetTester tester, Look look, String name) async {
  final error = tester.takeException();
  if (error != null) {
    _problems.add('$name: ${'$error'.split('\n').first}');
  }
  if (find.text('No pudimos abrir esto').evaluate().isNotEmpty) {
    _problems.add('$name: no abre');
  }
  for (final rule in [
    labeledTapTargetGuideline,
    androidTapTargetGuideline,
    if (look.text > 1) textContrastGuideline,
  ]) {
    final result = await rule.evaluate(tester);
    if (!result.passed) {
      _problems.addAll(_split(result.reason!).map((problem) => '$name: $problem'));
    }
  }
}

Iterable<String> _split(String reason) => reason
    .split('SemanticsNode#')
    .map(
      (part) =>
          part.split('\n').map((line) => line.trim()).where((line) => line.isNotEmpty).join(' '),
    )
    .where((part) => part.isNotEmpty);

String _student(TestPhone phone) =>
    (phone.server.copy<Map<String, dynamic>>('assignments/3')['submissions'] as List)
            .first['student']['id']
        as String;
