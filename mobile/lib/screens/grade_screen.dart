import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../models/assignment.dart';
import '../state/session_state.dart';
import '../utils/dates.dart';
import '../utils/navigation.dart';
import '../utils/words.dart';
import '../widgets/attachments.dart';
import '../widgets/avatar.dart';
import '../widgets/forms.dart';
import '../widgets/linked_text.dart';
import '../widgets/pieces.dart';
import '../widgets/remote_view.dart';

class GradeScreen extends StatefulWidget {
  final int assignmentId;
  final String studentId;

  const GradeScreen({super.key, required this.assignmentId, required this.studentId});

  @override
  State<GradeScreen> createState() => _GradeScreenState();
}

class _GradeScreenState extends State<GradeScreen> {
  late final Remote<AssignmentDetail> _remote = Remote(
    () => context.read<SessionState>().api.getAssignment(widget.assignmentId),
  );
  final _scroll = ScrollController();
  late String _studentId = widget.studentId;

  @override
  void dispose() {
    _remote.dispose();
    _scroll.dispose();
    super.dispose();
  }

  void _go(String studentId) {
    setState(() => _studentId = studentId);
    if (_scroll.hasClients) {
      _scroll.jumpTo(0);
    }
  }

  Future<void> _saved(AssignmentDetail next, {required bool follow}) async {
    _remote.put(next);
    final waiting = next.submissions
        .where((s) => s.waitsForGrade && s.student.id != _studentId)
        .firstOrNull;
    if (follow && waiting != null) {
      _go(waiting.student.id);
    } else {
      Navigator.of(context).pop();
    }
  }

  @override
  Widget build(BuildContext context) {
    return ListenableBuilder(
      listenable: _remote,
      builder: (context, _) {
        final item = _remote.data;
        final list = item?.submissions ?? [];
        final position = list.indexWhere((s) => s.student.id == _studentId);
        final previous = position > 0 ? list[position - 1].student : null;
        final next = position >= 0 && position < list.length - 1
            ? list[position + 1].student
            : null;
        return Scaffold(
          appBar: AppBar(
            title: Text(item?.title ?? 'Calificar'),
            actions: [
              IconButton(
                tooltip: previous == null ? 'Es la primera' : 'Anterior: ${previous.name}',
                onPressed: previous == null ? null : () => _go(previous.id),
                icon: const Icon(LucideIcons.chevronLeft),
              ),
              IconButton(
                tooltip: next == null ? 'Es la última' : 'Siguiente: ${next.name}',
                onPressed: next == null ? null : () => _go(next.id),
                icon: const Icon(LucideIcons.chevronRight),
              ),
            ],
          ),
          body: RemoteView<AssignmentDetail>(
            remote: _remote,
            live: false,
            builder: (context, item) {
              if (position < 0) {
                return const PageBody(
                  children: [
                    EmptyState(
                      icon: LucideIcons.userX,
                      text: 'Esta persona ya no está en la clase.',
                    ),
                  ],
                );
              }
              final work = item.submissions[position];
              return PageBody(
                controller: _scroll,
                children: [
                  Text(
                    '${position + 1} de ${item.submissions.length}',
                    style: Theme.of(context).textTheme.bodySmall,
                  ),
                  _Work(work),
                  if (item.canManage)
                    _GradeForm(
                      key: ValueKey(work.student.id),
                      item: item,
                      work: work,
                      waiting: item.submissions
                          .where((s) => s.waitsForGrade && s.student.id != _studentId)
                          .length,
                      onSaved: _saved,
                    ),
                ],
              );
            },
          ),
        );
      },
    );
  }
}

class _Work extends StatelessWidget {
  final Submission work;

  const _Work(this.work);

  @override
  Widget build(BuildContext context) {
    return Sheet(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Avatar(work.student, size: 46),
              const SizedBox(width: 12),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(work.student.name, style: Theme.of(context).textTheme.titleLarge),
                    Text(
                      work.submittedAt == null
                          ? 'Todavía no ha entregado'
                          : 'Entregó ${Dates.when(work.submittedAt!)}',
                      style: Theme.of(context).textTheme.bodySmall,
                    ),
                  ],
                ),
              ),
              if (work.status == WorkStatus.submittedLate) const Tag('Tarde', tone: TagTone.red),
            ],
          ),
          if (work.body?.isNotEmpty == true) ...[
            const SizedBox(height: 14),
            LinkedText(work.body!),
          ],
          if (work.attachments.isNotEmpty) ...[
            const SizedBox(height: 12),
            AttachmentList(work.attachments),
          ],
          if (work.submittedAt == null) ...[
            const SizedBox(height: 14),
            const EmptyState(
              icon: LucideIcons.inbox,
              text:
                  'No hay nada que revisar. Si la entregó en papel, puedes ponerle la nota igual.',
            ),
          ],
        ],
      ),
    );
  }
}

class _GradeForm extends StatefulWidget {
  final AssignmentDetail item;
  final Submission work;
  final int waiting;
  final Future<void> Function(AssignmentDetail next, {required bool follow}) onSaved;

  const _GradeForm({
    super.key,
    required this.item,
    required this.work,
    required this.waiting,
    required this.onSaved,
  });

  @override
  State<_GradeForm> createState() => _GradeFormState();
}

class _GradeFormState extends State<_GradeForm> {
  final _form = GlobalKey<FormState>();
  late final _score = TextEditingController(text: Words.score(widget.work.score));
  late final _feedback = TextEditingController(
    text: widget.work.isNewVersion ? '' : widget.work.feedback,
  );

  @override
  void dispose() {
    _score.dispose();
    _feedback.dispose();
    super.dispose();
  }

  String? _validate(String? text) {
    if (text == null || text.trim().isEmpty) {
      return null;
    }
    final value = Words.parseScore(text);
    return value == null || value < 0 || value > widget.item.maxScore
        ? 'La nota va de 0 a ${Words.score(widget.item.maxScore)}.'
        : null;
  }

  Future<void> _save({bool follow = false, bool giveBack = false}) async {
    if (!giveBack && !_form.currentState!.validate()) {
      return;
    }
    FocusScope.of(context).unfocus();
    final next = await context.read<SessionState>().api.grade(
      widget.item.id,
      widget.work.student.id,
      score: giveBack ? null : Words.parseScore(_score.text),
      feedback: _feedback.text.trim(),
      giveBack: giveBack,
    );
    showMessage(
      giveBack
          ? 'Se la devolviste a ${widget.work.student.name}.'
          : _score.text.trim().isEmpty
          ? 'Comentario guardado.'
          : 'Nota guardada.',
    );
    await widget.onSaved(next, follow: follow);
  }

  @override
  Widget build(BuildContext context) {
    final waiting = widget.waiting;
    return Sheet(
      child: Form(
        key: _form,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          spacing: 14,
          children: [
            if (widget.work.isNewVersion)
              NoticeBox(
                icon: LucideIcons.messageSquare,
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    const Text(
                      'Antes de esta versión le escribiste',
                      style: TextStyle(fontWeight: FontWeight.w700),
                    ),
                    LinkedText(widget.work.feedback!),
                  ],
                ),
              ),
            Labeled(
              'Nota sobre ${Words.score(widget.item.maxScore)}',
              child: Semantics(
                label: 'Nota sobre ${Words.score(widget.item.maxScore)}',
                child: TextFormField(
                  controller: _score,
                  validator: _validate,
                  keyboardType: const TextInputType.numberWithOptions(decimal: true),
                  textInputAction: TextInputAction.next,
                  style: const TextStyle(
                    fontFamily: 'Gabarito',
                    fontWeight: FontWeight.w700,
                    fontSize: 27,
                  ),
                ),
              ),
            ),
            TextBox(
              label: 'Comentario',
              optional: true,
              controller: _feedback,
              hint: 'Qué hizo bien y qué puede mejorar',
              lines: 3,
              maxLength: 2000,
            ),
            ActionButton(
              waiting > 0 ? 'Guardar y seguir ($waiting)' : 'Guardar nota',
              wide: true,
              onPressed: () => _save(follow: waiting > 0),
            ),
            if (waiting > 0)
              ActionButton('Guardar', look: ActionLook.outlined, wide: true, onPressed: _save),
            if (widget.work.submittedAt != null)
              ActionButton(
                'Devolver para corregir',
                icon: LucideIcons.undo2,
                look: ActionLook.plain,
                wide: true,
                onPressed: () => _save(giveBack: true),
              ),
          ],
        ),
      ),
    );
  }
}
