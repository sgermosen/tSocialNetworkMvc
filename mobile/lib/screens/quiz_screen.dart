import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../models/quiz.dart';
import '../state/session_state.dart';
import '../theme.dart';
import '../utils/dates.dart';
import '../utils/navigation.dart';
import '../utils/words.dart';
import '../widgets/dialogs.dart';
import '../widgets/forms.dart';
import '../widgets/lines.dart';
import '../widgets/linked_text.dart';
import '../widgets/pieces.dart';
import '../widgets/remote_view.dart';
import 'attempt_screen.dart';
import 'class_screen.dart';
import 'live_screen.dart';
import 'quiz_form_screen.dart';

class QuizPage {
  final Quiz quiz;
  final QuizReport? report;

  const QuizPage(this.quiz, this.report);
}

class QuizScreen extends StatefulWidget {
  final int id;

  const QuizScreen({super.key, required this.id});

  @override
  State<QuizScreen> createState() => _QuizScreenState();
}

class _QuizScreenState extends State<QuizScreen> {
  late final Remote<QuizPage> _remote = Remote(_load);

  @override
  void dispose() {
    _remote.dispose();
    super.dispose();
  }

  Future<QuizPage> _load() async {
    final api = context.read<SessionState>().api;
    final quiz = await api.getQuiz(widget.id);
    if (!quiz.isStaff) {
      return QuizPage(quiz, null);
    }
    final report = await api.getQuizReport(widget.id);
    return QuizPage(report.quiz, report);
  }

  Future<void> _edit(Quiz quiz) async {
    final next = await openScreen<Quiz>(
      context,
      QuizFormScreen(classId: quiz.classId, quizId: quiz.id),
    );
    if (next != null) {
      await _remote.load();
    }
  }

  Future<void> _publish(Quiz quiz, bool published) async {
    final api = context.read<SessionState>().api;
    await api.publishQuiz(quiz.id, published);
    showMessage(
      published ? 'Publicado. La clase recibió un aviso.' : 'Oculto. La clase ya no lo ve.',
    );
    await _remote.load();
  }

  Future<void> _delete(Quiz quiz) async {
    final api = context.read<SessionState>().api;
    final navigator = Navigator.of(context);
    final sure = await confirm(
      context,
      title: '¿Eliminar este quiz?',
      detail: 'Se pierden también los resultados de la clase.',
      yes: 'Eliminar quiz',
    );
    if (sure && await attempt(() => api.deleteQuiz(quiz.id), done: 'Quiz eliminado.')) {
      navigator.pop();
    }
  }

  Future<void> _start(Quiz quiz) async {
    final api = context.read<SessionState>().api;
    final started = await api.startAttempt(quiz.id);
    if (mounted) {
      await openScreen<void>(context, AttemptScreen(id: started.id));
    }
  }

  Future<void> _play(Quiz quiz) async {
    final api = context.read<SessionState>().api;
    if (!quiz.isLive) {
      await api.startLive(quiz.id);
    }
    if (mounted) {
      await openScreen<void>(context, LiveScreen(quizId: quiz.id, title: quiz.title));
    }
  }

  @override
  Widget build(BuildContext context) {
    return ListenableBuilder(
      listenable: _remote,
      builder: (context, _) {
        final quiz = _remote.data?.quiz;
        return Scaffold(
          appBar: AppBar(
            title: const Text('Quiz'),
            actions: [
              if (quiz != null && quiz.canManage)
                MoreButton(
                  tooltip: 'Opciones del quiz',
                  icon: Icons.more_vert,
                  color: Colors.white,
                  actions: [
                    MenuAction(LucideIcons.pencil, 'Editar', () => _edit(quiz)),
                    if (quiz.published)
                      MenuAction(
                        LucideIcons.eyeOff,
                        'Ocultar a la clase',
                        () => attempt(() => _publish(quiz, false)),
                      ),
                    MenuAction(LucideIcons.trash2, 'Eliminar', () => _delete(quiz), danger: true),
                  ],
                ),
            ],
          ),
          body: RemoteView<QuizPage>(
            remote: _remote,
            builder: (context, page) => PageBody(
              children: page.report == null
                  ? [_door(context, page.quiz)]
                  : _report(context, page.report!),
            ),
          ),
        );
      },
    );
  }

  Widget _title(BuildContext context, Quiz quiz) => Column(
    crossAxisAlignment: CrossAxisAlignment.start,
    children: [
      ClassLink(
        quiz.className,
        quiz.classColor,
        onTap: () =>
            openScreen<void>(context, ClassScreen(id: quiz.classId, tab: ClassTab.quizzes)),
      ),
      Text(quiz.title, style: Theme.of(context).textTheme.headlineMedium),
      if (quiz.description?.isNotEmpty == true) ...[
        const SizedBox(height: 8),
        LinkedText(quiz.description!),
      ],
    ],
  );

  Widget _door(BuildContext context, Quiz quiz) => Sheet(
    padding: const EdgeInsets.all(20),
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        _title(context, quiz),
        const SizedBox(height: 14),
        Fact(LucideIcons.listChecks, Words.count(quiz.questionCount, 'pregunta', 'preguntas')),
        const SizedBox(height: 6),
        Fact(LucideIcons.rotateCcw, attemptsText(quiz)),
        if (quiz.closesAt != null) ...[
          const SizedBox(height: 6),
          Fact(
            LucideIcons.calendarClock,
            '${quiz.isClosed ? 'Cerró' : 'Cierra'} ${Dates.when(quiz.closesAt!)}',
          ),
        ],
        if (quiz.bestTotal != null) ...[
          const SizedBox(height: 20),
          Row(
            children: [
              GradeCircle(value: '${quiz.bestCorrect}', total: '/${quiz.bestTotal}', big: true),
              const SizedBox(width: 18),
              const Expanded(child: Text('Tu mejor resultado.')),
            ],
          ),
        ],
        const SizedBox(height: 22),
        if (quiz.isLive)
          ActionButton(
            'Entrar al quiz en vivo',
            icon: LucideIcons.radio,
            look: ActionLook.yellow,
            wide: true,
            onPressed: () => _play(quiz),
          )
        else if (quiz.canStart)
          ActionButton(
            quiz.openAttemptId != null
                ? 'Continuar'
                : quiz.attemptsUsed > 0
                ? 'Intentar otra vez'
                : 'Empezar',
            icon: LucideIcons.play,
            wide: true,
            onPressed: () => _start(quiz),
          )
        else if (quiz.isClosed)
          NoticeBox.text('Este quiz ya cerró.', icon: LucideIcons.lock, tone: TagTone.yellow),
        if (quiz.lastAttemptId != null) ...[
          const SizedBox(height: 10),
          ActionButton(
            'Ver mis respuestas',
            look: ActionLook.outlined,
            wide: true,
            onPressed: () async =>
                openScreen<void>(context, AttemptScreen(id: quiz.lastAttemptId!)),
          ),
        ],
      ],
    ),
  );

  List<Widget> _report(BuildContext context, QuizReport report) {
    final quiz = report.quiz;
    final played = report.attempts.isNotEmpty;
    final closes = quiz.closesAt;
    return [
      Sheet(
        padding: const EdgeInsets.all(20),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            _title(context, quiz),
            const SizedBox(height: 12),
            Fact(LucideIcons.listChecks, Words.count(quiz.questionCount, 'pregunta', 'preguntas')),
            const SizedBox(height: 6),
            Fact(
              quiz.published ? LucideIcons.eye : LucideIcons.eyeOff,
              quiz.published ? 'Publicado' : 'Borrador: tus estudiantes todavía no lo ven',
            ),
            if (closes != null) ...[
              const SizedBox(height: 6),
              Fact(
                LucideIcons.calendarClock,
                '${quiz.isClosed ? 'Cerró' : 'Cierra'} ${Dates.when(closes)}',
              ),
            ],
            if (quiz.canManage) ...[
              const SizedBox(height: 18),
              ActionButton(
                quiz.isLive ? 'Volver al vivo' : 'Jugar en vivo',
                icon: quiz.isLive ? LucideIcons.radio : LucideIcons.presentation,
                look: ActionLook.yellow,
                wide: true,
                onPressed: () => _play(quiz),
              ),
              if (!quiz.published) ...[
                const SizedBox(height: 10),
                ActionButton(
                  'Publicar para practicar en casa',
                  look: ActionLook.outlined,
                  wide: true,
                  onPressed: () => _publish(quiz, true),
                ),
              ],
            ],
          ],
        ),
      ),
      SectionTitle('Resultados', count: '${quiz.participantCount} de ${quiz.studentCount}'),
      if (!played)
        const EmptyState(
          icon: LucideIcons.trophy,
          text: 'Aquí verás la nota de cada estudiante cuando haga el quiz.',
        )
      else
        SheetList(
          children: [
            for (final item in report.attempts)
              PersonLine(
                item.person,
                detail: item.live ? 'En vivo' : null,
                trailing: Padding(
                  padding: const EdgeInsets.only(right: 8),
                  child: Text(
                    '${item.correct}/${item.total}',
                    style: const TextStyle(fontWeight: FontWeight.w700),
                  ),
                ),
                onTap: () => openScreen<void>(context, AttemptScreen(id: item.id)),
              ),
          ],
        ),
      if (played && report.missing.isNotEmpty)
        Sheet(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(
                'Faltan ${report.missing.length}',
                style: Theme.of(context).textTheme.titleMedium,
              ),
              const SizedBox(height: 4),
              Text(
                report.missing.map((person) => person.name).join(', '),
                style: Theme.of(context).textTheme.bodySmall,
              ),
            ],
          ),
        ),
      SectionTitle(played ? 'Cómo respondió la clase' : 'Preguntas'),
      for (var i = 0; i < report.questions.length; i++)
        _QuestionReport(number: i + 1, question: report.questions[i]),
    ];
  }
}

class _QuestionReport extends StatelessWidget {
  final int number;
  final Question question;

  const _QuestionReport({required this.number, required this.question});

  @override
  Widget build(BuildContext context) {
    final p = Palette.of(context);
    final answers = question.answerCount;
    final percent = answers == 0 ? 0 : (100 * question.correctCount / answers).round();
    return Sheet(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text('$number. ${question.text}', style: Theme.of(context).textTheme.titleMedium),
          if (answers > 0) ...[
            const SizedBox(height: 8),
            Tag(
              '$percent % acertó',
              tone: percent >= 70
                  ? TagTone.green
                  : percent >= 40
                  ? TagTone.yellow
                  : TagTone.red,
            ),
          ],
          for (final option in question.options) ...[
            const SizedBox(height: 11),
            Row(
              children: [
                if (option.id == question.correctId) ...[
                  Icon(
                    LucideIcons.check,
                    size: 19,
                    color: p.ok,
                    semanticLabel: 'Respuesta correcta',
                  ),
                  const SizedBox(width: 6),
                ],
                Expanded(
                  child: Text(
                    option.text,
                    style: TextStyle(
                      fontWeight: option.id == question.correctId
                          ? FontWeight.w700
                          : FontWeight.w400,
                    ),
                  ),
                ),
                if (answers > 0) Text('${option.count}', style: TextStyle(color: p.inkSoft)),
              ],
            ),
            if (answers > 0) ...[
              const SizedBox(height: 5),
              LinearProgressIndicator(
                value: option.count / answers,
                color: option.id == question.correctId ? p.ok : p.lineStrong,
              ),
            ],
          ],
          if (question.explanation?.isNotEmpty == true) ...[
            const SizedBox(height: 12),
            Text(question.explanation!, style: Theme.of(context).textTheme.bodySmall),
          ],
        ],
      ),
    );
  }
}
