import 'package:material_ui/material_ui.dart';

import '../screens/assignment_screen.dart';
import '../screens/attempt_screen.dart';
import '../screens/chat_screen.dart';
import '../screens/class_screen.dart';
import '../screens/grade_screen.dart';
import '../screens/live_screen.dart';
import '../screens/post_screen.dart';
import '../screens/quiz_screen.dart';
import 'navigation.dart';

Widget? screenFor(String address) {
  final parts = Uri.parse(address).pathSegments;
  final id = parts.length > 1 ? int.tryParse(parts[1]) : null;
  if (id == null) {
    return null;
  }

  return switch (parts.first) {
    'clases' => ClassScreen(
      id: id,
      tab: parts.contains('personas') ? ClassTab.people : ClassTab.wall,
    ),
    'publicaciones' => PostScreen(id: id),
    'tareas' when parts.length > 3 => GradeScreen(assignmentId: id, studentId: parts[3]),
    'tareas' => AssignmentScreen(id: id),
    'quizzes' when parts.last == 'en-vivo' => LiveScreen(quizId: id),
    'quizzes' => QuizScreen(id: id),
    'intentos' => AttemptScreen(id: id),
    'mensajes' => ChatScreen(id: id),
    _ => null,
  };
}

Future<void> openAddress(BuildContext context, String address) async {
  final screen = screenFor(address);
  final isOpen = switch (screen) {
    ChatScreen(:final id) => ChatScreen.openId == id,
    LiveScreen(:final quizId) => LiveScreen.openId == quizId,
    _ => false,
  };
  if (screen != null && !isOpen) {
    await openScreen<void>(context, screen);
  }
}
