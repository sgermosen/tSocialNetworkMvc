import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../models/assignment.dart';
import '../models/classroom.dart';
import '../models/quiz.dart';
import '../state/session_state.dart';
import '../utils/navigation.dart';
import '../widgets/lines.dart';
import '../widgets/pieces.dart';
import '../widgets/remote_view.dart';
import 'assignment_form_screen.dart';
import 'assignment_screen.dart';
import 'quiz_form_screen.dart';
import 'quiz_screen.dart';

class ClassAssignments extends StatefulWidget {
  final ClassDetail item;

  const ClassAssignments({super.key, required this.item});

  @override
  State<ClassAssignments> createState() => _ClassAssignmentsState();
}

class _ClassAssignmentsState extends State<ClassAssignments> {
  late final Remote<List<Assignment>> _remote = Remote(
    () => context.read<SessionState>().api.getAssignments(widget.item.id),
  );

  @override
  void dispose() {
    _remote.dispose();
    super.dispose();
  }

  Future<void> _create() async {
    final created = await openScreen<AssignmentDetail>(
      context,
      AssignmentFormScreen(classId: widget.item.id),
    );
    if (created != null && mounted) {
      await openScreen<void>(context, AssignmentScreen(id: created.id));
    }
  }

  @override
  Widget build(BuildContext context) {
    final staff = widget.item.isStaff;
    return RemoteView<List<Assignment>>(
      remote: _remote,
      builder: (context, items) {
        final far = DateTime(9999);
        final open = items.where((a) => a.isOpen).toList()
          ..sort((a, b) => (a.dueAt ?? far).compareTo(b.dueAt ?? far));
        final done = items.where((a) => !a.isOpen).toList();
        return PageBody(
          lazy: true,
          spacing: 20,
          children: [
            if (widget.item.canManage)
              FilledButton.icon(
                onPressed: _create,
                icon: const Icon(LucideIcons.plus, size: 20),
                label: const Text('Poner una tarea'),
              ),
            if (items.isEmpty)
              EmptyState(
                icon: LucideIcons.clipboardList,
                title: 'No hay tareas todavía',
                text: staff
                    ? 'Pon la primera con su fecha de entrega. La clase recibe un aviso y un recordatorio un día antes.'
                    : 'Cuando tu docente ponga una, te avisamos.',
              ),
            if (open.isNotEmpty)
              Column(
                children: [
                  SectionTitle(staff ? 'Activas' : 'Por entregar'),
                  SheetList(children: [for (final item in open) AssignmentLine(item)]),
                ],
              ),
            if (done.isNotEmpty)
              Column(
                children: [
                  SectionTitle(staff ? 'Terminadas' : 'Entregadas'),
                  SheetList(children: [for (final item in done) AssignmentLine(item)]),
                ],
              ),
          ],
        );
      },
    );
  }
}

class ClassQuizzes extends StatefulWidget {
  final ClassDetail item;

  const ClassQuizzes({super.key, required this.item});

  @override
  State<ClassQuizzes> createState() => _ClassQuizzesState();
}

class _ClassQuizzesState extends State<ClassQuizzes> {
  late final Remote<List<Quiz>> _remote = Remote(
    () => context.read<SessionState>().api.getQuizzes(widget.item.id),
  );

  @override
  void dispose() {
    _remote.dispose();
    super.dispose();
  }

  Future<void> _create() async {
    final created = await openScreen<Quiz>(context, QuizFormScreen(classId: widget.item.id));
    if (created != null && mounted) {
      await openScreen<void>(context, QuizScreen(id: created.id));
    }
  }

  @override
  Widget build(BuildContext context) {
    return RemoteView<List<Quiz>>(
      remote: _remote,
      builder: (context, items) => PageBody(
        lazy: true,
        spacing: 20,
        children: [
          if (widget.item.canManage)
            FilledButton.icon(
              onPressed: _create,
              icon: const Icon(LucideIcons.plus, size: 20),
              label: const Text('Crear un quiz'),
            ),
          if (items.isEmpty)
            EmptyState(
              icon: LucideIcons.trophy,
              title: 'No hay quizzes todavía',
              text: widget.item.isStaff
                  ? 'Crea uno para jugarlo en vivo en el aula o para que practiquen en casa.'
                  : 'Cuando tu docente publique uno, lo harás desde aquí.',
            )
          else
            SheetList(children: [for (final item in items) QuizLine(item)]),
        ],
      ),
    );
  }
}
