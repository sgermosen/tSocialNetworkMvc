import 'dart:async';

import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';
import 'package:wakelock_plus/wakelock_plus.dart';

import '../models/quiz.dart';
import '../services/api_client.dart';
import '../state/session_state.dart';
import '../theme.dart';
import '../utils/navigation.dart';
import '../utils/words.dart';
import '../widgets/avatar.dart';
import '../widgets/dialogs.dart';
import '../widgets/forms.dart';
import '../widgets/notice_toast.dart';
import 'quiz_screen.dart';

class LiveScreen extends StatefulWidget {
  static int? openId;

  final int quizId;
  final String? title;

  const LiveScreen({super.key, required this.quizId, this.title});

  @override
  State<LiveScreen> createState() => _LiveScreenState();
}

class _LiveScreenState extends State<LiveScreen> {
  static const _answerColors = [
    (Color(0xFFCF3F37), Colors.white),
    (Color(0xFF2F6FC4), Colors.white),
    (Color(0xFFF0B429), Color(0xFF2E2100)),
    (Color(0xFF2C7A49), Colors.white),
  ];

  late final SessionState _session = context.read<SessionState>();
  final List<StreamSubscription<Object?>> _subscriptions = [];
  LiveState? _state;
  DateTime _endsAt = DateTime.now();
  String? _problem;
  bool _joining = false;

  @override
  void initState() {
    super.initState();
    LiveScreen.openId = widget.quizId;
    NoticeToast.hide();
    unawaited(_keepScreenOn(true));
    _subscriptions.addAll([
      _session.live.quiz.where((s) => s.quizId == widget.quizId).listen(_receive),
      _session.live.progress.where((p) => p.quizId == widget.quizId).listen((progress) {
        final state = _state;
        if (state != null && state.phase == LivePhase.question && mounted) {
          setState(() {
            state.answeredCount = progress.answered;
            state.playerCount = progress.players;
          });
        }
      }),
      _session.live.reconnections.listen((_) => _join()),
    ]);
    _join();
  }

  @override
  void dispose() {
    LiveScreen.openId = null;
    unawaited(_keepScreenOn(false));
    for (final subscription in _subscriptions) {
      subscription.cancel();
    }
    super.dispose();
  }

  Future<void> _keepScreenOn(bool value) async {
    try {
      await WakelockPlus.toggle(enable: value);
    } on Exception catch (error) {
      debugPrint('Pantalla encendida: $error');
    }
  }

  Future<void> _join() async {
    if (_joining) {
      return;
    }
    _joining = true;
    try {
      final state = await _session.live.joinQuiz(widget.quizId);
      if (!mounted) {
        return;
      }
      if (state != null) {
        _receive(state);
      } else if (_state?.phase != LivePhase.finished) {
        await Navigator.of(
          context,
        ).pushReplacement(MaterialPageRoute<void>(builder: (_) => QuizScreen(id: widget.quizId)));
      }
    } on ApiException catch (error) {
      if (mounted) {
        setState(() => _problem = error.message);
      }
    } finally {
      _joining = false;
    }
  }

  void _receive(LiveState next) {
    if (!mounted || (_state?.phase == LivePhase.finished && next.phase == LivePhase.finished)) {
      return;
    }
    setState(() {
      _state = next;
      _problem = null;
      _endsAt = DateTime.now().add(Duration(milliseconds: next.remainingMs));
    });
    if (next.phase == LivePhase.finished && next.isHost) {
      unawaited(attempt(() => _session.live.closeQuiz(widget.quizId)));
    }
  }

  Future<void> _answer(QuizOption option) async {
    final state = _state!;
    if (state.myOptionId != null) {
      return;
    }
    setState(() => state.myOptionId = option.id);
    try {
      final accepted = await _session.live.answerQuiz(widget.quizId, state.question!.id, option.id);
      if (!accepted && mounted && _state == state && state.phase == LivePhase.question) {
        setState(() => state.myOptionId = null);
        showMessage('No llegó a tiempo.', bad: true);
      }
    } on ApiException catch (error) {
      if (mounted) {
        setState(() => state.myOptionId = null);
      }
      showMessage(error.message, bad: true);
    }
  }

  Future<void> _leave() async {
    final state = _state;
    final playing =
        state != null && (state.phase == LivePhase.question || state.phase == LivePhase.reveal);
    final navigator = Navigator.of(context);
    final sure =
        !playing ||
        await confirm(
          context,
          title: '¿Salir del quiz?',
          detail: state.isHost
              ? 'El juego queda en pausa. Puedes volver desde el quiz.'
              : 'Puedes volver mientras siga en vivo, pero pierdes las preguntas que pasen.',
          yes: 'Salir',
          no: 'Seguir jugando',
        );
    if (sure) {
      navigator.pop();
    }
  }

  Future<void> _cancel() async {
    final navigator = Navigator.of(context);
    await _session.live.closeQuiz(widget.quizId);
    navigator.pop();
  }

  @override
  Widget build(BuildContext context) {
    final state = _state;
    return PopScope(
      canPop: false,
      onPopInvokedWithResult: (popped, _) {
        if (!popped) {
          _leave();
        }
      },
      child: Theme(
        data: buildTheme(Brightness.dark),
        child: Scaffold(
          backgroundColor: Palette.stage,
          appBar: AppBar(
            backgroundColor: const Color(0xFF0F3024),
            leading: IconButton(
              tooltip: 'Salir',
              onPressed: _leave,
              icon: const Icon(LucideIcons.x),
            ),
            title: Text(
              state?.title ?? widget.title ?? 'Quiz en vivo',
              maxLines: 2,
              style: const TextStyle(fontSize: 18, height: 1.15),
            ),
            actions: [
              if (state != null)
                Padding(
                  padding: const EdgeInsets.only(right: 16),
                  child: Row(
                    children: [
                      const Icon(LucideIcons.usersRound, size: 20),
                      const SizedBox(width: 6),
                      Text(
                        '${state.playerCount}',
                        semanticsLabel: Words.count(state.playerCount, 'persona', 'personas'),
                        style: const TextStyle(fontWeight: FontWeight.w700),
                      ),
                    ],
                  ),
                ),
            ],
          ),
          body: DefaultTextStyle.merge(
            style: const TextStyle(color: Palette.chalk, fontSize: 17),
            textAlign: TextAlign.center,
            child: SafeArea(
              top: false,
              child: Column(
                children: [
                  ValueListenableBuilder<bool>(
                    valueListenable: _session.live.isConnected,
                    builder: (_, connected, _) => connected || state == null
                        ? const SizedBox.shrink()
                        : Container(
                            width: double.infinity,
                            color: Palette.pencil,
                            padding: const EdgeInsets.all(8),
                            child: const Text(
                              'Se cortó la conexión. Volviendo a entrar…',
                              style: TextStyle(
                                color: Palette.onPencil,
                                fontSize: 15,
                                fontWeight: FontWeight.w700,
                              ),
                            ),
                          ),
                  ),
                  Expanded(
                    child: Center(
                      child: SingleChildScrollView(
                        padding: const EdgeInsets.fromLTRB(18, 18, 18, 22),
                        child: ConstrainedBox(
                          constraints: const BoxConstraints(maxWidth: 640),
                          child: Column(spacing: 16, children: _stage(context)),
                        ),
                      ),
                    ),
                  ),
                  if (_controls().isNotEmpty)
                    Container(
                      width: double.infinity,
                      color: const Color(0xFF0F3024),
                      padding: const EdgeInsets.fromLTRB(16, 12, 16, 12),
                      child: Center(
                        child: ConstrainedBox(
                          constraints: const BoxConstraints(maxWidth: 640),
                          child: Column(spacing: 8, children: _controls()),
                        ),
                      ),
                    ),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }

  List<Widget> _controls() {
    final state = _state;
    if (state == null) {
      return const [];
    }
    if (state.phase == LivePhase.finished) {
      return [
        ActionButton(
          state.isHost ? 'Ver el informe' : 'Ver mis respuestas',
          look: ActionLook.yellow,
          wide: true,
          onPressed: () async => Navigator.of(
            context,
          ).pushReplacement(MaterialPageRoute<void>(builder: (_) => QuizScreen(id: widget.quizId))),
        ),
      ];
    }
    if (!state.isHost) {
      return const [];
    }

    Future<void> next() => _session.live.nextQuestion(widget.quizId);
    return switch (state.phase) {
      LivePhase.lobby => [
        ActionButton(
          'Empezar',
          look: ActionLook.yellow,
          wide: true,
          onPressed: state.players.isEmpty ? null : next,
        ),
        TextButton(
          onPressed: () => attempt(_cancel),
          child: const Text('Cancelar', style: TextStyle(color: Colors.white)),
        ),
      ],
      LivePhase.question => [
        ActionButton(
          'Mostrar la respuesta',
          look: ActionLook.outlined,
          wide: true,
          onPressed: () => _session.live.revealAnswer(widget.quizId),
        ),
      ],
      _ => [
        ActionButton(
          state.number == state.total ? 'Ver resultados' : 'Siguiente pregunta',
          look: ActionLook.yellow,
          wide: true,
          onPressed: next,
        ),
      ],
    };
  }

  Widget _heading(String text, {double size = 27}) => Semantics(
    header: true,
    child: Text(
      text,
      style: TextStyle(
        fontFamily: 'Gabarito',
        fontWeight: FontWeight.w700,
        fontSize: size,
        height: 1.2,
        color: Colors.white,
      ),
    ),
  );

  List<Widget> _stage(BuildContext context) {
    final state = _state;
    if (state == null) {
      return _problem == null
          ? const [CircularProgressIndicator(color: Palette.pencil), Text('Conectando…')]
          : [
              const Icon(LucideIcons.wifiOff, size: 44, color: Palette.pencil),
              Text(_problem!),
              ActionButton('Intentar otra vez', look: ActionLook.yellow, onPressed: _join),
            ];
    }
    return switch (state.phase) {
      LivePhase.lobby => _lobby(state),
      LivePhase.question => _question(state),
      LivePhase.reveal => _reveal(state),
      LivePhase.finished => _finished(state),
    };
  }

  List<Widget> _lobby(LiveState state) => [
    _heading(
      !state.isHost
          ? '¡Ya estás dentro!'
          : state.players.isEmpty
          ? 'Esperando a la clase'
          : 'Ya están ${state.players.length}',
    ),
    Text(
      state.isHost
          ? 'Diles que abran la aplicación y toquen «Quiz en vivo». Empieza cuando estén todos.'
          : 'Empieza cuando tu docente lo decida. Mientras más rápido aciertes, más puntos.',
    ),
    Wrap(
      alignment: WrapAlignment.center,
      spacing: 8,
      runSpacing: 8,
      children: [
        for (final player in state.players)
          Container(
            padding: const EdgeInsets.fromLTRB(5, 5, 14, 5),
            decoration: BoxDecoration(
              color: const Color(0x24FFFFFF),
              borderRadius: BorderRadius.circular(24),
            ),
            child: Row(
              mainAxisSize: MainAxisSize.min,
              children: [
                Avatar(player.person, size: 32),
                const SizedBox(width: 8),
                Flexible(
                  child: Text(
                    player.person.name,
                    style: const TextStyle(color: Colors.white, fontWeight: FontWeight.w600),
                  ),
                ),
              ],
            ),
          ),
      ],
    ),
  ];

  List<Widget> _question(LiveState state) {
    final answered = state.myOptionId != null;
    return [
      _Clock(
        key: ValueKey('${state.number}-${state.remainingMs}'),
        endsAt: _endsAt,
        seconds: state.seconds,
      ),
      Text(
        state.isHost
            ? 'Pregunta ${state.number} de ${state.total} · respondieron ${state.answeredCount} de ${state.playerCount}'
            : answered
            ? 'Respuesta enviada. Esperando a los demás…'
            : 'Pregunta ${state.number} de ${state.total}',
      ),
      _heading(state.question!.text),
      _answers(state, active: !state.isHost && !answered),
    ];
  }

  List<Widget> _reveal(LiveState state) {
    final explanation = state.question!.explanation ?? '';
    final note = explanation.isEmpty
        ? null
        : Container(
            width: double.infinity,
            padding: const EdgeInsets.all(14),
            decoration: BoxDecoration(
              color: const Color(0x1FFFFFFF),
              borderRadius: BorderRadius.circular(8),
            ),
            child: Text(explanation),
          );
    if (state.isHost) {
      return [
        _heading(state.question!.text),
        _answers(state, active: false),
        ?note,
        _ranking(state),
      ];
    }

    final points = state.myLastPoints ?? 0;
    final good = points > 0;
    final answered = state.myOptionId != null;
    return [
      Container(
        width: double.infinity,
        padding: const EdgeInsets.all(18),
        decoration: BoxDecoration(
          color: good ? const Color(0xFF1B6E43) : const Color(0xFF7E2620),
          borderRadius: BorderRadius.circular(12),
        ),
        child: Column(
          children: [
            Icon(
              good
                  ? LucideIcons.circleCheck
                  : answered
                  ? LucideIcons.circleX
                  : LucideIcons.timer,
              size: 42,
              color: Colors.white,
            ),
            const SizedBox(height: 6),
            _heading(
              good
                  ? '¡Correcto!'
                  : answered
                  ? 'Esta vez no'
                  : 'Se acabó el tiempo',
            ),
            Text(
              good ? '+${Words.points(points)}' : 'Fíjate en la respuesta correcta.',
              style: const TextStyle(color: Colors.white),
            ),
          ],
        ),
      ),
      if (state.me != null)
        Text('Vas en el puesto ${state.me!.position} con ${Words.points(state.me!.points)}.'),
      _answers(state, active: false),
      ?note,
    ];
  }

  List<Widget> _finished(LiveState state) {
    if (state.players.isEmpty) {
      return [_heading('El quiz terminó'), const Text('Nadie llegó a jugar.')];
    }
    final me = state.me;
    return [
      const Icon(LucideIcons.trophy, size: 48, color: Palette.pencil),
      _heading(me == null ? 'Resultados' : 'Quedaste en el puesto ${me.position}', size: 31),
      if (me != null) Text('Acertaste ${me.correct} de ${state.total}.'),
      _ranking(state),
    ];
  }

  Widget _answers(LiveState state, {required bool active}) {
    final question = state.question!;
    final revealed = state.phase == LivePhase.reveal;
    return Column(
      spacing: 10,
      children: [
        for (var i = 0; i < question.options.length; i++)
          _AnswerTile(
            letter: 'ABCD'[i % 4],
            colors: _answerColors[i % 4],
            option: question.options[i],
            chosen: state.myOptionId == question.options[i].id,
            correct: revealed && question.options[i].id == question.correctId,
            faded: revealed
                ? question.options[i].id != question.correctId
                : state.myOptionId != null && state.myOptionId != question.options[i].id,
            showCount: revealed,
            onTap: active ? () => _answer(question.options[i]) : null,
          ),
      ],
    );
  }

  Widget _ranking(LiveState state) {
    final myId = _session.me.person.id;
    return Column(
      spacing: 6,
      children: [
        for (final player in state.players)
          Builder(
            builder: (context) {
              final first = player.position == 1;
              final me = player.person.id == myId;
              final color = first || me ? Palette.onPencil : Colors.white;
              return Container(
                padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 9),
                decoration: BoxDecoration(
                  color: first
                      ? Palette.pencil
                      : me
                      ? Palette.label
                      : const Color(0x1FFFFFFF),
                  borderRadius: BorderRadius.circular(8),
                ),
                child: DefaultTextStyle.merge(
                  style: TextStyle(color: color, fontWeight: FontWeight.w700),
                  textAlign: TextAlign.start,
                  child: Row(
                    children: [
                      SizedBox(width: 26, child: Text('${player.position}')),
                      Avatar(player.person, size: 32),
                      const SizedBox(width: 10),
                      Expanded(child: Text(me ? '${player.person.name} (tú)' : player.person.name)),
                      const SizedBox(width: 8),
                      Text(Words.points(player.points)),
                    ],
                  ),
                ),
              );
            },
          ),
      ],
    );
  }
}

class _AnswerTile extends StatelessWidget {
  final String letter;
  final (Color, Color) colors;
  final QuizOption option;
  final bool chosen;
  final bool correct;
  final bool faded;
  final bool showCount;
  final VoidCallback? onTap;

  const _AnswerTile({
    required this.letter,
    required this.colors,
    required this.option,
    required this.chosen,
    required this.correct,
    required this.faded,
    required this.showCount,
    required this.onTap,
  });

  @override
  Widget build(BuildContext context) {
    final (background, color) = colors;
    return Opacity(
      opacity: faded && !chosen
          ? .4
          : faded
          ? .62
          : 1,
      child: Semantics(
        button: onTap != null,
        selected: chosen,
        child: Material(
          color: background,
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(10),
            side: correct
                ? const BorderSide(color: Palette.pencil, width: 5)
                : chosen
                ? const BorderSide(color: Colors.white, width: 5)
                : BorderSide.none,
          ),
          clipBehavior: Clip.antiAlias,
          child: InkWell(
            onTap: onTap,
            child: ConstrainedBox(
              constraints: const BoxConstraints(minHeight: 66),
              child: Padding(
                padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
                child: Row(
                  children: [
                    Container(
                      width: 34,
                      height: 34,
                      alignment: Alignment.center,
                      decoration: BoxDecoration(
                        shape: BoxShape.circle,
                        border: Border.all(color: color.withValues(alpha: .7), width: 2),
                      ),
                      child: Text(
                        letter,
                        textScaler: TextScaler.noScaling,
                        style: TextStyle(color: color, fontSize: 16, fontWeight: FontWeight.w700),
                      ),
                    ),
                    const SizedBox(width: 13),
                    Expanded(
                      child: Text(
                        option.text,
                        textAlign: TextAlign.start,
                        style: TextStyle(
                          color: color,
                          fontSize: 18,
                          height: 1.25,
                          fontWeight: FontWeight.w700,
                        ),
                      ),
                    ),
                    if (correct)
                      Icon(
                        LucideIcons.circleCheck,
                        color: color,
                        size: 23,
                        semanticLabel: 'Respuesta correcta',
                      ),
                    if (showCount) ...[
                      const SizedBox(width: 8),
                      Text(
                        '${option.count}',
                        semanticsLabel: Words.count(option.count, 'respuesta', 'respuestas'),
                        style: TextStyle(color: color, fontSize: 18, fontWeight: FontWeight.w700),
                      ),
                    ],
                  ],
                ),
              ),
            ),
          ),
        ),
      ),
    );
  }
}

class _Clock extends StatefulWidget {
  final DateTime endsAt;
  final int seconds;

  const _Clock({super.key, required this.endsAt, required this.seconds});

  @override
  State<_Clock> createState() => _ClockState();
}

class _ClockState extends State<_Clock> with SingleTickerProviderStateMixin {
  late final AnimationController _time = AnimationController(
    vsync: this,
    duration: Duration(seconds: widget.seconds),
    animationBehavior: AnimationBehavior.preserve,
  );

  @override
  void initState() {
    super.initState();
    final left = widget.endsAt.difference(DateTime.now()).inMilliseconds;
    _time.value = (left / (widget.seconds * 1000)).clamp(0, 1);
    _time.reverse();
  }

  @override
  void dispose() {
    _time.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return AnimatedBuilder(
      animation: _time,
      builder: (context, _) {
        final left = _time.value * widget.seconds;
        final color = left < 5 ? const Color(0xFFFF8F85) : Palette.pencil;
        return Semantics(
          label: 'Tiempo',
          child: ExcludeSemantics(
            child: Row(
              children: [
                Expanded(
                  child: ClipRRect(
                    borderRadius: BorderRadius.circular(7),
                    child: Container(
                      height: 14,
                      color: const Color(0x2EFFFFFF),
                      alignment: Alignment.centerLeft,
                      child: FractionallySizedBox(
                        widthFactor: _time.value,
                        heightFactor: 1,
                        child: ColoredBox(color: color),
                      ),
                    ),
                  ),
                ),
                const SizedBox(width: 12),
                SizedBox(
                  width: 34,
                  child: Text(
                    '${left.ceil()}',
                    style: TextStyle(
                      fontFamily: 'Gabarito',
                      fontWeight: FontWeight.w700,
                      fontSize: 23,
                      color: color,
                    ),
                  ),
                ),
              ],
            ),
          ),
        );
      },
    );
  }
}
