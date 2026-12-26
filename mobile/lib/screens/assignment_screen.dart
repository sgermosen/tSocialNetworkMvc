import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../models/assignment.dart';
import '../state/session_state.dart';
import '../state/settings_state.dart';
import '../theme.dart';
import '../utils/dates.dart';
import '../utils/navigation.dart';
import '../utils/words.dart';
import '../widgets/attachments.dart';
import '../widgets/dialogs.dart';
import '../widgets/forms.dart';
import '../widgets/lines.dart';
import '../widgets/linked_text.dart';
import '../widgets/pieces.dart';
import '../widgets/remote_view.dart';
import 'assignment_form_screen.dart';
import 'class_screen.dart';
import 'grade_screen.dart';

class AssignmentScreen extends StatefulWidget {
  final int id;

  const AssignmentScreen({super.key, required this.id});

  @override
  State<AssignmentScreen> createState() => _AssignmentScreenState();
}

class _AssignmentScreenState extends State<AssignmentScreen> {
  late final Remote<AssignmentDetail> _remote = Remote(
    () => context.read<SessionState>().api.getAssignment(widget.id),
  );

  @override
  void dispose() {
    _remote.dispose();
    super.dispose();
  }

  Future<void> _edit(AssignmentDetail item) async {
    final next = await openScreen<AssignmentDetail>(
      context,
      AssignmentFormScreen(classId: item.classId, item: item),
    );
    if (next != null) {
      _remote.put(next);
    }
  }

  Future<void> _delete(AssignmentDetail item) async {
    final api = context.read<SessionState>().api;
    final navigator = Navigator.of(context);
    final sure = await confirm(
      context,
      title: '¿Eliminar esta tarea?',
      detail: 'Se pierden también las entregas y las notas de toda la clase.',
      yes: 'Eliminar tarea',
    );
    if (sure && await attempt(() => api.deleteAssignment(item.id), done: 'Tarea eliminada.')) {
      navigator.pop();
    }
  }

  @override
  Widget build(BuildContext context) {
    return ListenableBuilder(
      listenable: _remote,
      builder: (context, _) {
        final item = _remote.data;
        return Scaffold(
          appBar: AppBar(
            title: const Text('Tarea'),
            actions: [
              if (item != null && item.canManage)
                MoreButton(
                  tooltip: 'Opciones de la tarea',
                  icon: Icons.more_vert,
                  color: Colors.white,
                  actions: [
                    MenuAction(LucideIcons.pencil, 'Editar', () => _edit(item)),
                    MenuAction(LucideIcons.trash2, 'Eliminar', () => _delete(item), danger: true),
                  ],
                ),
            ],
          ),
          body: RemoteView<AssignmentDetail>(
            remote: _remote,
            builder: (context, item) => PageBody(
              children: [
                _About(item),
                if (item.isStaff)
                  _Submissions(item)
                else
                  ..._MyWork.pieces(context, item, _remote.put),
              ],
            ),
          ),
        );
      },
    );
  }
}

class _About extends StatelessWidget {
  final AssignmentDetail item;

  const _About(this.item);

  @override
  Widget build(BuildContext context) {
    final instructions = item.instructions ?? '';
    return Sheet(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          ClassLink(
            item.className,
            item.classColor,
            onTap: () =>
                openScreen<void>(context, ClassScreen(id: item.classId, tab: ClassTab.work)),
          ),
          Text(item.title, style: Theme.of(context).textTheme.headlineMedium),
          const SizedBox(height: 12),
          Fact(LucideIcons.calendarClock, item.dueText),
          const SizedBox(height: 6),
          Fact(LucideIcons.award, 'Vale ${Words.score(item.maxScore)} puntos'),
          if (instructions.isNotEmpty) ...[const SizedBox(height: 14), LinkedText(instructions)],
          if (item.attachments.isNotEmpty) ...[
            const SizedBox(height: 12),
            AttachmentList(item.attachments),
          ],
          const SizedBox(height: 14),
          Text(
            '${item.owner.name}, ${Dates.ago(item.createdAt)}',
            style: Theme.of(context).textTheme.bodySmall,
          ),
        ],
      ),
    );
  }
}

class _Submissions extends StatelessWidget {
  final AssignmentDetail item;

  const _Submissions(this.item);

  void _open(BuildContext context, Submission submission) => openScreen<void>(
    context,
    GradeScreen(assignmentId: item.id, studentId: submission.student.id),
  );

  Widget? _result(Submission submission) {
    if (submission.score != null) {
      return GradeCircle.score(submission.score, item.maxScore);
    }
    return switch (submission.status) {
      WorkStatus.submittedLate => const Tag('Tarde · calificar', tone: TagTone.yellow),
      WorkStatus.submitted => Tag(
        submission.isNewVersion ? 'Nueva versión' : 'Calificar',
        tone: TagTone.yellow,
      ),
      WorkStatus.pending => null,
      _ => Tag(submission.status.label, tone: TagTone.red),
    };
  }

  @override
  Widget build(BuildContext context) {
    final waiting = item.submissions.where((s) => s.waitsForGrade).toList();
    int order(Submission s) => s.score != null
        ? 1
        : s.submittedAt != null
        ? 0
        : 2;
    final sorted = [...item.submissions]
      ..sort(
        (a, b) => order(a) != order(b)
            ? order(a).compareTo(order(b))
            : a.student.name.compareTo(b.student.name),
      );

    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        const SizedBox(height: 4),
        SectionTitle('Entregas', count: '${item.submittedCount} de ${item.studentCount}'),
        if (item.submissions.isEmpty)
          const EmptyState(
            icon: LucideIcons.usersRound,
            text: 'Todavía no hay estudiantes en la clase.',
          )
        else ...[
          LinearProgressIndicator(
            value: item.studentCount == 0 ? 0 : item.submittedCount / item.studentCount,
            semanticsLabel: 'Entregas recibidas',
          ),
          const SizedBox(height: 14),
          if (waiting.isNotEmpty && item.canManage)
            Padding(
              padding: const EdgeInsets.only(bottom: 14),
              child: ActionButton(
                'Calificar ${waiting.length}',
                icon: LucideIcons.penLine,
                wide: true,
                onPressed: () async => _open(context, waiting.first),
              ),
            ),
          SheetList(
            children: [
              for (final submission in sorted)
                PersonLine(
                  submission.student,
                  detail: submission.submittedAt == null
                      ? 'Sin entregar'
                      : 'Entregó ${Dates.when(submission.submittedAt!)}',
                  trailing: _result(submission),
                  onTap: () => _open(context, submission),
                ),
            ],
          ),
        ],
      ],
    );
  }
}

class _MyWork {
  static List<Widget> pieces(
    BuildContext context,
    AssignmentDetail item,
    ValueChanged<AssignmentDetail> onChanged,
  ) {
    final mine = item.mySubmission;
    final feedback = mine?.feedback ?? '';
    final submitted = mine?.submittedAt != null;
    final returned = mine?.status == WorkStatus.returned;
    final text = Theme.of(context).textTheme;

    return [
      if (mine?.score != null)
        Sheet(
          padding: const EdgeInsets.all(20),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                children: [
                  GradeCircle.score(mine!.score, item.maxScore, big: true),
                  const SizedBox(width: 18),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text('Tu nota', style: text.titleLarge),
                        Text(
                          [
                            ?mine.gradedBy?.name,
                            if (mine.gradedAt != null) Dates.ago(mine.gradedAt!),
                          ].join(', '),
                          style: text.bodySmall,
                        ),
                      ],
                    ),
                  ),
                ],
              ),
              if (feedback.isNotEmpty) ...[
                const SizedBox(height: 14),
                LinkedText(
                  feedback,
                  style: TextStyle(
                    color: Palette.of(context).pen,
                    fontStyle: FontStyle.italic,
                    height: 1.5,
                  ),
                ),
              ],
            ],
          ),
        )
      else if (feedback.isNotEmpty)
        NoticeBox(
          icon: returned ? LucideIcons.undo2 : LucideIcons.messageSquare,
          tone: returned ? TagTone.red : TagTone.brand,
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(
                returned
                    ? 'Tu docente te la devolvió para que la corrijas'
                    : 'Comentario de tu docente',
                style: const TextStyle(fontWeight: FontWeight.w700),
              ),
              const SizedBox(height: 4),
              LinkedText(feedback),
            ],
          ),
        ),
      if (submitted)
        Sheet(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                children: [
                  Expanded(child: Text('Tu entrega', style: text.titleLarge)),
                  Tag(
                    (mine!.status == WorkStatus.graded ? WorkStatus.submitted : mine.status).label,
                    icon: LucideIcons.circleCheck,
                    tone: returned ? TagTone.red : TagTone.green,
                  ),
                ],
              ),
              Text(Dates.capital(Dates.when(mine.submittedAt!)), style: text.bodySmall),
              if (mine.body?.isNotEmpty == true) ...[
                const SizedBox(height: 10),
                LinkedText(mine.body!),
              ],
              if (mine.attachments.isNotEmpty) ...[
                const SizedBox(height: 10),
                AttachmentList(mine.attachments),
              ],
            ],
          ),
        ),
      if (item.canSubmit)
        _SubmitForm(key: ValueKey('${mine?.submittedAt}'), item: item, onSent: onChanged)
      else if (!submitted && mine?.score == null)
        NoticeBox.text(
          'Esta tarea ya no recibe entregas. Si tuviste un problema, escríbele a tu docente.',
          icon: LucideIcons.lock,
          tone: TagTone.red,
        ),
    ];
  }
}

class _SubmitForm extends StatefulWidget {
  final AssignmentDetail item;
  final ValueChanged<AssignmentDetail> onSent;

  const _SubmitForm({super.key, required this.item, required this.onSent});

  @override
  State<_SubmitForm> createState() => _SubmitFormState();
}

class _SubmitFormState extends State<_SubmitForm> {
  late final SettingsState _settings;
  late final String _draftKey;
  late final TextEditingController _body;
  late final PickedFiles _files;
  late bool _open;

  @override
  void initState() {
    super.initState();
    final mine = widget.item.mySubmission;
    _settings = context.read<SettingsState>();
    _draftKey = 'tarea-${widget.item.id}-${context.read<SessionState>().me.person.id}';
    _body = TextEditingController(text: _settings.readDraft(_draftKey) ?? mine?.body);
    _files = PickedFiles(mine?.attachments ?? const []);
    _open = mine?.submittedAt == null;
    recoverPhotos().then((photos) {
      if (mounted && photos.isNotEmpty) {
        setState(() => _open = true);
        _files.add(photos);
      }
    });
  }

  @override
  void dispose() {
    _body.dispose();
    _files.dispose();
    super.dispose();
  }

  Future<void> _send() async {
    if (_body.text.trim().isEmpty && _files.isEmpty) {
      showMessage('Escribe tu respuesta o adjunta tu trabajo.', bad: true);
      return;
    }
    final next = await context.read<SessionState>().api.submit(
      widget.item.id,
      body: _body.text.trim(),
      keep: _files.keptKeys,
      files: _files.added,
    );
    await _settings.saveDraft(_draftKey, null);
    showMessage('Entregada. ¡Buen trabajo!');
    widget.onSent(next);
  }

  @override
  Widget build(BuildContext context) {
    final first = widget.item.mySubmission?.submittedAt == null;
    if (!_open) {
      return ActionButton(
        'Cambiar mi entrega',
        icon: LucideIcons.pencil,
        look: ActionLook.outlined,
        wide: true,
        onPressed: () async => setState(() => _open = true),
      );
    }
    return Sheet(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        spacing: 14,
        children: [
          Text(
            first ? 'Entrega tu tarea' : 'Cambia tu entrega',
            style: Theme.of(context).textTheme.titleLarge,
          ),
          if (widget.item.status == WorkStatus.missing)
            NoticeBox.text(
              'La fecha ya pasó. Puedes entregarla, pero quedará marcada como tarde.',
              icon: LucideIcons.clock,
              tone: TagTone.yellow,
            ),
          TextBox(
            label: 'Tu respuesta',
            controller: _body,
            lines: 4,
            maxLength: 8000,
            onChanged: (text) => _settings.saveDraft(_draftKey, text),
          ),
          FileField(files: _files, hint: 'Una foto del cuaderno también vale'),
          ActionButton('Entregar', icon: LucideIcons.send, wide: true, onPressed: _send),
        ],
      ),
    );
  }
}
