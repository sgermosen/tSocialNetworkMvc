import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../models/quiz.dart';
import '../services/api_client.dart';
import '../state/session_state.dart';
import '../theme.dart';
import '../utils/dates.dart';
import '../utils/navigation.dart';
import '../widgets/dialogs.dart';
import '../widgets/forms.dart';
import '../widgets/notice_toast.dart';
import '../widgets/pieces.dart';
import '../widgets/remote_view.dart';

class AttemptScreen extends StatefulWidget {
  static bool answering = false;

  final int id;

  const AttemptScreen({super.key, required this.id});

  @override
  State<AttemptScreen> createState() => _AttemptScreenState();
}

class _AttemptScreenState extends State<AttemptScreen> {
  late final Remote<Attempt> _remote = Remote(
    () => context.read<SessionState>().api.getAttempt(widget.id),
  );

  @override
  void dispose() {
    _remote.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return ListenableBuilder(
      listenable: _remote,
      builder: (context, _) {
        final item = _remote.data;
        return Scaffold(
          appBar: AppBar(title: Text(item?.quiz?.title ?? 'Quiz')),
          body: RemoteView<Attempt>(
            remote: _remote,
            live: false,
            refreshable: item?.finishedAt != null,
            builder: (context, item) =>
                item.finishedAt == null ? _Answering(item, onFinished: _remote.put) : _Review(item),
          ),
        );
      },
    );
  }
}

class _Answering extends StatefulWidget {
  final Attempt attempt;
  final ValueChanged<Attempt> onFinished;

  const _Answering(this.attempt, {required this.onFinished});

  @override
  State<_Answering> createState() => _AnsweringState();
}

class _AnsweringState extends State<_Answering> {
  late final List<Question> _questions = widget.attempt.questions;
  late int _index = _questions.indexWhere((q) => q.chosenId == null).clamp(0, 999);
  late final PageController _pages = PageController(initialPage: _index);
  int? _saving;

  int get _answered => _questions.where((q) => q.chosenId != null).length;

  @override
  void initState() {
    super.initState();
    AttemptScreen.answering = true;
    NoticeToast.hide();
  }

  @override
  void dispose() {
    AttemptScreen.answering = false;
    _pages.dispose();
    super.dispose();
  }

  Future<void> _choose(Question question, QuizOption option) async {
    if (question.chosenId == option.id) {
      return;
    }
    final previous = question.chosenId;
    setState(() {
      question.chosenId = option.id;
      _saving = question.id;
    });
    try {
      await context.read<SessionState>().api.answer(widget.attempt.id, question.id, option.id);
    } on ApiException catch (error) {
      if (question.chosenId == option.id) {
        question.chosenId = previous;
      }
      showMessage(error.message, bad: true);
    } finally {
      if (mounted) {
        setState(() => _saving = null);
      }
    }
  }

  void _go(int index) {
    if (MediaQuery.disableAnimationsOf(context)) {
      _pages.jumpToPage(index);
    } else {
      _pages.animateToPage(
        index,
        duration: const Duration(milliseconds: 240),
        curve: Curves.easeOut,
      );
    }
  }

  Future<void> _finish() async {
    final api = context.read<SessionState>().api;
    final missing = _questions.length - _answered;
    final sure = await confirm(
      context,
      title: missing == 0
          ? '¿Entregar el quiz?'
          : missing == 1
          ? 'Te falta 1 pregunta'
          : 'Te faltan $missing preguntas',
      detail: missing == 0
          ? 'Ya no podrás cambiar tus respuestas.'
          : 'Si lo entregas así, cuentan como incorrectas.',
      yes: 'Entregar',
      no: missing == 0 ? 'Revisar' : 'Seguir respondiendo',
      danger: missing > 0,
    );
    if (sure) {
      widget.onFinished(await api.finishAttempt(widget.attempt.id));
    } else if (missing > 0) {
      _go(_questions.indexWhere((q) => q.chosenId == null));
    }
  }

  @override
  Widget build(BuildContext context) {
    final p = Palette.of(context);
    final last = _index == _questions.length - 1;
    return Column(
      children: [
        Padding(
          padding: const EdgeInsets.fromLTRB(16, 14, 16, 8),
          child: Column(
            children: [
              LinearProgressIndicator(
                value: _questions.isEmpty ? 0 : _answered / _questions.length,
                semanticsLabel: 'Preguntas respondidas',
              ),
              const SizedBox(height: 8),
              Row(
                children: [
                  Expanded(
                    child: Text(
                      'Pregunta ${_index + 1} de ${_questions.length}',
                      style: Theme.of(context).textTheme.bodySmall,
                    ),
                  ),
                  Text(
                    _saving != null
                        ? 'Guardando…'
                        : _answered == 0
                        ? 'Puedes salir y seguir después'
                        : 'Guardado',
                    style: Theme.of(context).textTheme.bodySmall,
                  ),
                ],
              ),
            ],
          ),
        ),
        Expanded(
          child: PageView(
            controller: _pages,
            onPageChanged: (index) => setState(() => _index = index),
            children: [
              for (final question in _questions)
                SingleChildScrollView(
                  padding: const EdgeInsets.fromLTRB(16, 10, 16, 24),
                  child: Center(
                    child: ConstrainedBox(
                      constraints: const BoxConstraints(maxWidth: 620),
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Text(question.text, style: Theme.of(context).textTheme.headlineMedium),
                          const SizedBox(height: 18),
                          for (final option in question.options)
                            Padding(
                              padding: const EdgeInsets.only(bottom: 10),
                              child: ChoiceTile(
                                title: option.text,
                                selected: question.chosenId == option.id,
                                onTap: () => _choose(question, option),
                              ),
                            ),
                        ],
                      ),
                    ),
                  ),
                ),
            ],
          ),
        ),
        Material(
          color: p.sheet,
          shape: Border(top: BorderSide(color: p.line)),
          child: SafeArea(
            top: false,
            child: Padding(
              padding: const EdgeInsets.fromLTRB(16, 10, 16, 10),
              child: Row(
                children: [
                  Expanded(
                    child: OutlinedButton(
                      onPressed: _index == 0 ? null : () => _go(_index - 1),
                      child: const Text('Anterior'),
                    ),
                  ),
                  const SizedBox(width: 12),
                  Expanded(
                    flex: 2,
                    child: last
                        ? ActionButton('Entregar el quiz', onPressed: _finish)
                        : FilledButton(
                            onPressed: () => _go(_index + 1),
                            child: const Text('Siguiente'),
                          ),
                  ),
                ],
              ),
            ),
          ),
        ),
      ],
    );
  }
}

class _Review extends StatelessWidget {
  final Attempt attempt;

  const _Review(this.attempt);

  String get _praise {
    final percent = attempt.total == 0 ? 0 : 100 * attempt.correct / attempt.total;
    return percent >= 90
        ? '¡Excelente!'
        : percent >= 70
        ? '¡Muy bien!'
        : percent >= 50
        ? 'Vas por buen camino'
        : 'Toca repasar';
  }

  @override
  Widget build(BuildContext context) {
    final p = Palette.of(context);
    final staff = attempt.quiz?.isStaff ?? false;
    return PageBody(
      lazy: true,
      children: [
        Sheet(
          padding: const EdgeInsets.all(20),
          child: Row(
            children: [
              GradeCircle(value: '${attempt.correct}', total: '/${attempt.total}', big: true),
              const SizedBox(width: 18),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      staff ? attempt.person.name : _praise,
                      style: Theme.of(context).textTheme.titleLarge,
                    ),
                    Text(
                      '${Dates.capital(Dates.when(attempt.finishedAt!))}${attempt.live ? ' · en vivo' : ''}',
                      style: Theme.of(context).textTheme.bodySmall,
                    ),
                  ],
                ),
              ),
            ],
          ),
        ),
        for (var i = 0; i < attempt.questions.length; i++)
          Sheet(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  '${i + 1}. ${attempt.questions[i].text}',
                  style: Theme.of(context).textTheme.titleMedium,
                ),
                const SizedBox(height: 12),
                for (final option in attempt.questions[i].options)
                  _option(p, attempt.questions[i], option, staff),
                if (attempt.questions[i].chosenId == null)
                  Text('Sin responder.', style: Theme.of(context).textTheme.bodySmall),
                if (attempt.questions[i].explanation?.isNotEmpty == true) ...[
                  const SizedBox(height: 6),
                  NoticeBox.text(attempt.questions[i].explanation!, icon: LucideIcons.lightbulb),
                ],
              ],
            ),
          ),
        if (!staff && attempt.quiz != null && attempt.quiz!.canStart)
          Text(
            'Puedes volver a intentarlo: ${attemptsLeft(attempt.quiz!)}.',
            textAlign: TextAlign.center,
            style: Theme.of(context).textTheme.bodySmall,
          ),
      ],
    );
  }

  Widget _option(Palette p, Question question, QuizOption option, bool staff) {
    final correct = option.id == question.correctId;
    final chosen = option.id == question.chosenId;
    final (background, color, icon) = correct
        ? (p.okSoft, p.ok, LucideIcons.circleCheck)
        : chosen
        ? (p.penSoft, p.pen, LucideIcons.circleX)
        : (p.sheet, p.inkSoft, LucideIcons.circle);
    return Container(
      margin: const EdgeInsets.only(bottom: 8),
      padding: const EdgeInsets.symmetric(horizontal: 13, vertical: 11),
      decoration: BoxDecoration(
        color: background,
        borderRadius: BorderRadius.circular(8),
        border: Border.all(color: correct || chosen ? color : p.line),
      ),
      child: Row(
        children: [
          Icon(
            icon,
            size: 21,
            color: color,
            semanticLabel: correct
                ? 'Correcta'
                : chosen
                ? 'Incorrecta'
                : null,
          ),
          const SizedBox(width: 11),
          Expanded(
            child: Text(
              option.text,
              style: TextStyle(fontWeight: correct || chosen ? FontWeight.w700 : FontWeight.w400),
            ),
          ),
          if (chosen) ...[
            const SizedBox(width: 8),
            Text(
              staff ? 'Respondió esta' : 'Tu respuesta',
              style: TextStyle(fontSize: 14, color: p.inkSoft),
            ),
          ],
        ],
      ),
    );
  }
}

String attemptsLeft(Quiz quiz) {
  final left = quiz.maxAttempts - quiz.attemptsUsed;
  if (quiz.maxAttempts == 0) {
    return 'no hay límite de intentos';
  }
  return left == 1 ? 'te queda 1 intento' : 'te quedan $left intentos';
}
