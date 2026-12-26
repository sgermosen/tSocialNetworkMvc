import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../models/quiz.dart';
import '../services/api_client.dart';
import '../state/session_state.dart';
import '../theme.dart';
import '../widgets/dialogs.dart';
import '../widgets/forms.dart';
import '../widgets/pieces.dart';
import '../widgets/remote_view.dart';

class QuizFormScreen extends StatefulWidget {
  final int classId;
  final int? quizId;

  const QuizFormScreen({super.key, required this.classId, this.quizId});

  @override
  State<QuizFormScreen> createState() => _QuizFormScreenState();
}

class _QuizFormScreenState extends State<QuizFormScreen> {
  late final Remote<QuizDraft> _remote = Remote(
    () async => widget.quizId == null
        ? QuizDraft()
        : await context.read<SessionState>().api.getQuizForm(widget.quizId!),
  );

  @override
  void dispose() {
    _remote.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return RemoteView<QuizDraft>(
      remote: _remote,
      live: false,
      refreshable: false,
      placeholder: (content) => Scaffold(
        appBar: AppBar(title: const Text('Editar quiz')),
        body: content,
      ),
      builder: (context, draft) =>
          _Editor(draft: draft, classId: widget.classId, quizId: widget.quizId),
    );
  }
}

class _Editor extends StatefulWidget {
  final QuizDraft draft;
  final int classId;
  final int? quizId;

  const _Editor({required this.draft, required this.classId, this.quizId});

  @override
  State<_Editor> createState() => _EditorState();
}

class _EditorState extends State<_Editor> {
  final _scroll = ScrollController();
  late final QuizDraft _draft = widget.draft;
  late final _name = TextEditingController(text: _draft.name);
  late final _description = TextEditingController(text: _draft.description);
  late final List<_QuestionFields> _questions = _draft.questions.map(_QuestionFields.new).toList();
  String? _error;
  bool _changed = false;
  bool _done = false;

  @override
  void dispose() {
    _scroll.dispose();
    _name.dispose();
    _description.dispose();
    for (final question in _questions) {
      question.dispose();
    }
    super.dispose();
  }

  String? _review() {
    if (_name.text.trim().isEmpty) {
      return 'Ponle un título al quiz.';
    }
    if (_questions.isEmpty) {
      return 'Agrega al menos una pregunta.';
    }
    for (var i = 0; i < _questions.length; i++) {
      final options = _questions[i].options.where((o) => o.text.trim().isNotEmpty).length;
      if (_questions[i].text.text.trim().isEmpty) {
        return 'Escribe la pregunta ${i + 1}.';
      }
      if (options < 2) {
        return 'La pregunta ${i + 1} necesita al menos dos opciones.';
      }
      if (_questions[i].correctText.isEmpty) {
        return 'Marca la respuesta correcta de la pregunta ${i + 1}.';
      }
    }
    return null;
  }

  void _fail(String message) {
    setState(() => _error = message);
    _scroll.jumpTo(0);
  }

  Future<void> _save(bool published) async {
    final problem = _review();
    if (problem != null) {
      _fail(problem);
      return;
    }
    final navigator = Navigator.of(context);
    final draft = _draft
      ..name = _name.text
      ..description = _description.text
      ..published = published
      ..questions = _questions.map((q) => q.toDraft()).toList();
    setState(() => _error = null);
    try {
      final quiz = await context.read<SessionState>().api.saveQuiz(
        widget.quizId,
        widget.classId,
        draft,
      );
      _done = true;
      navigator.pop(quiz);
    } on ApiException catch (error) {
      if (mounted) {
        _fail(error.message);
      }
    }
  }

  Future<void> _close() async {
    final navigator = Navigator.of(context);
    final sure =
        !_changed ||
        await confirm(
          context,
          title: '¿Salir sin guardar?',
          detail: 'Se pierde lo que escribiste en este quiz.',
          yes: 'Salir sin guardar',
          no: 'Seguir escribiendo',
        );
    if (sure) {
      _done = true;
      navigator.pop();
    }
  }

  void _touch() => _changed = true;

  void _add() {
    setState(() => _questions.add(_QuestionFields(QuestionDraft())));
    _touch();
  }

  Future<void> _remove(int index) async {
    final sure =
        _questions[index].isEmpty ||
        await confirm(context, title: '¿Quitar la pregunta ${index + 1}?', yes: 'Quitar');
    if (sure) {
      final question = _questions[index];
      setState(() => _questions.removeAt(index));
      _touch();
      WidgetsBinding.instance.addPostFrameCallback((_) => question.dispose());
    }
  }

  @override
  Widget build(BuildContext context) {
    final isNew = widget.quizId == null;
    final locked = _draft.locked;
    return PopScope(
      canPop: false,
      onPopInvokedWithResult: (popped, _) {
        if (!popped && !_done) {
          _close();
        }
      },
      child: Scaffold(
        appBar: AppBar(title: Text(isNew ? 'Crear quiz' : 'Editar quiz')),
        body: PageBody(
          lazy: true,
          controller: _scroll,
          children: [
            if (_error != null) FormError(_error),
            if (locked)
              NoticeBox.text(
                'Ya hay estudiantes que lo hicieron, así que las preguntas no se pueden cambiar. Puedes cambiar el título, los intentos y la fecha de cierre.',
                icon: LucideIcons.lock,
                tone: TagTone.yellow,
              ),
            TextBox(
              label: 'Título',
              controller: _name,
              hint: 'Repaso de fracciones',
              maxLength: 150,
              autofocus: isNew,
              onChanged: (_) => _touch(),
            ),
            TextBox(
              label: 'Indicaciones',
              optional: true,
              controller: _description,
              lines: 2,
              maxLength: 1000,
              onChanged: (_) => _touch(),
            ),
            for (var i = 0; i < _questions.length; i++)
              _QuestionEditor(
                key: ObjectKey(_questions[i]),
                number: i + 1,
                fields: _questions[i],
                locked: locked,
                onChanged: _touch,
                onRemove: _questions.length == 1 ? null : () => _remove(i),
              ),
            if (!locked && _questions.length < 50)
              OutlinedButton.icon(
                onPressed: _add,
                icon: const Icon(LucideIcons.plus, size: 20),
                label: const Text('Agregar pregunta'),
              ),
            Sheet(child: _rules(context)),
            if (_draft.published)
              ActionButton('Guardar cambios', wide: true, onPressed: () => _save(true))
            else ...[
              ActionButton('Publicar', wide: true, onPressed: () => _save(true)),
              ActionButton(
                'Guardar borrador',
                look: ActionLook.outlined,
                wide: true,
                onPressed: () => _save(false),
              ),
            ],
          ],
        ),
      ),
    );
  }

  Widget _rules(BuildContext context) {
    Widget choice(String label, int value, Map<int, String> values, ValueChanged<int> save) =>
        Labeled(
          label,
          child: DropdownButtonFormField<int>(
            initialValue: value,
            isExpanded: true,
            borderRadius: BorderRadius.circular(8),
            items: [
              for (final entry in {
                ...values,
                if (!values.containsKey(value)) value: '$value',
              }.entries)
                DropdownMenuItem(value: entry.key, child: Text(entry.value)),
            ],
            onChanged: (next) {
              if (next != null) {
                save(next);
                _touch();
              }
            },
          ),
        );

    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      spacing: 16,
      children: [
        Text('Cómo se hace', style: Theme.of(context).textTheme.titleLarge),
        choice('Intentos en casa', _draft.maxAttempts, const {
          1: '1 intento',
          2: '2 intentos',
          3: '3 intentos',
          0: 'Sin límite, para practicar',
        }, (value) => _draft.maxAttempts = value),
        choice('Tiempo por pregunta en vivo', _draft.secondsPerQuestion, const {
          10: '10 segundos',
          20: '20 segundos',
          30: '30 segundos',
          60: '1 minuto',
          120: '2 minutos',
        }, (value) => _draft.secondsPerQuestion = value),
        DateTimeBox(
          label: 'Cierra el',
          value: _draft.closesAt,
          onChanged: (value) {
            setState(() => _draft.closesAt = value);
            _touch();
          },
        ),
        CheckRow(
          value: _draft.shuffleQuestions,
          onChanged: (value) {
            setState(() => _draft.shuffleQuestions = value);
            _touch();
          },
          child: const Text('Mezclar el orden de las preguntas para cada estudiante'),
        ),
      ],
    );
  }
}

class _QuestionFields {
  final int id;
  final TextEditingController text;
  final TextEditingController explanation;
  final List<TextEditingController> options;
  final List<int> optionIds;
  int? correct;

  _QuestionFields(QuestionDraft draft)
    : id = draft.id,
      text = TextEditingController(text: draft.text),
      explanation = TextEditingController(text: draft.explanation),
      options = draft.options.map((o) => TextEditingController(text: o.text)).toList(),
      optionIds = draft.options.map((o) => o.id).toList() {
    final index = draft.options.indexWhere((o) => o.isCorrect);
    correct = index < 0 ? null : index;
  }

  bool get isEmpty => text.text.trim().isEmpty && options.every((o) => o.text.trim().isEmpty);

  String get correctText => correct == null ? '' : options[correct!].text.trim();

  QuestionDraft toDraft() => QuestionDraft(
    id: id,
    text: text.text,
    explanation: explanation.text,
    options: [
      for (var i = 0; i < options.length; i++)
        OptionDraft(id: optionIds[i], text: options[i].text, isCorrect: i == correct),
    ],
  );

  void dispose() {
    text.dispose();
    explanation.dispose();
    for (final option in options) {
      option.dispose();
    }
  }
}

class _QuestionEditor extends StatefulWidget {
  final int number;
  final _QuestionFields fields;
  final bool locked;
  final VoidCallback onChanged;
  final VoidCallback? onRemove;

  const _QuestionEditor({
    super.key,
    required this.number,
    required this.fields,
    required this.locked,
    required this.onChanged,
    required this.onRemove,
  });

  @override
  State<_QuestionEditor> createState() => _QuestionEditorState();
}

class _QuestionEditorState extends State<_QuestionEditor> with AutomaticKeepAliveClientMixin {
  @override
  bool get wantKeepAlive => true;

  void _mark(int index) {
    setState(() => widget.fields.correct = index);
    widget.onChanged();
  }

  @override
  Widget build(BuildContext context) {
    super.build(context);
    final p = Palette.of(context);
    final fields = widget.fields;
    return Sheet(
      padding: const EdgeInsets.fromLTRB(16, 8, 16, 16),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Expanded(
                child: Text(
                  'Pregunta ${widget.number}',
                  style: Theme.of(context).textTheme.titleMedium,
                ),
              ),
              if (widget.onRemove != null && !widget.locked)
                IconButton(
                  tooltip: 'Quitar pregunta ${widget.number}',
                  onPressed: widget.onRemove,
                  icon: Icon(LucideIcons.trash2, size: 20, color: p.inkSoft),
                )
              else
                const SizedBox(height: 48),
            ],
          ),
          TextBox(
            label: 'Pregunta ${widget.number}',
            showLabel: false,
            controller: fields.text,
            hint: 'Escribe la pregunta',
            lines: 2,
            maxLength: 500,
            enabled: !widget.locked,
            onChanged: (_) => widget.onChanged(),
          ),
          const SizedBox(height: 14),
          Text('Marca la respuesta correcta', style: Theme.of(context).textTheme.bodySmall),
          const SizedBox(height: 4),
          for (var i = 0; i < fields.options.length; i++)
            Padding(
              padding: const EdgeInsets.symmetric(vertical: 4),
              child: Row(
                children: [
                  Semantics(
                    container: true,
                    excludeSemantics: true,
                    label: 'Opción ${i + 1} es la correcta',
                    checked: fields.correct == i,
                    inMutuallyExclusiveGroup: true,
                    onTap: widget.locked ? null : () => _mark(i),
                    child: IconButton(
                      onPressed: widget.locked ? null : () => _mark(i),
                      icon: Icon(
                        fields.correct == i ? LucideIcons.circleCheckBig : LucideIcons.circle,
                        size: 25,
                        color: fields.correct == i ? p.ok : p.lineStrong,
                      ),
                    ),
                  ),
                  Expanded(
                    child: TextBox(
                      label: 'Opción ${i + 1}',
                      showLabel: false,
                      controller: fields.options[i],
                      hint: i < 2 ? 'Opción ${i + 1}' : 'Opción ${i + 1} (si hace falta)',
                      maxLength: 200,
                      enabled: !widget.locked,
                      onChanged: (_) => widget.onChanged(),
                    ),
                  ),
                ],
              ),
            ),
          const SizedBox(height: 10),
          TextBox(
            label: 'Explicación',
            showLabel: false,
            controller: fields.explanation,
            hint: 'Explicación (opcional)',
            maxLength: 500,
            enabled: !widget.locked,
            onChanged: (_) => widget.onChanged(),
          ),
        ],
      ),
    );
  }
}
