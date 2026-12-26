import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../models/classroom.dart';
import '../models/session.dart';
import '../services/api_client.dart';
import '../state/session_state.dart';
import '../utils/navigation.dart';
import '../utils/words.dart';
import '../widgets/avatar.dart';
import '../widgets/cover.dart';
import '../widgets/forms.dart';
import '../widgets/pieces.dart';
import 'class_screen.dart';
import 'login_screen.dart';
import 'register_screen.dart';
import 'welcome_screen.dart';

class JoinScreen extends StatefulWidget {
  final String? code;

  const JoinScreen({super.key, this.code});

  @override
  State<JoinScreen> createState() => _JoinScreenState();
}

class _JoinScreenState extends State<JoinScreen> {
  late final _code = TextEditingController(text: widget.code);
  ClassPreview? _preview;
  String? _error;
  bool _searching = false;

  bool get _signedIn => context.read<SessionState>().status == SessionStatus.signedIn;

  @override
  void initState() {
    super.initState();
    if (widget.code != null) {
      _find();
    }
  }

  @override
  void dispose() {
    _code.dispose();
    super.dispose();
  }

  Future<void> _find() async {
    final code = _code.text.trim();
    if (code.isEmpty) {
      setState(() => _error = 'Escribe el código que te dio tu docente.');
      return;
    }
    FocusManager.instance.primaryFocus?.unfocus();
    setState(() {
      _searching = true;
      _error = null;
    });
    try {
      final preview = await context.read<SessionState>().api.previewClass(code);
      if (mounted) {
        setState(() => _preview = preview);
      }
    } on ApiException catch (error) {
      if (mounted) {
        setState(() => _error = error.message);
      }
    } finally {
      if (mounted) {
        setState(() => _searching = false);
      }
    }
  }

  Future<void> _join() async {
    final answer = await context.read<SessionState>().api.joinClass(_preview!.code);
    if (!mounted) {
      return;
    }
    finishJoin(context, answer);
  }

  @override
  Widget build(BuildContext context) {
    final preview = _preview;
    return Scaffold(
      appBar: AppBar(title: const Text('Entra a una clase')),
      body: PageBody(children: preview == null ? _search(context) : _found(context, preview)),
    );
  }

  List<Widget> _search(BuildContext context) => [
    const Text('Pídele el código a tu docente. Son 6 letras y números, como K7M2QX.'),
    CodeInput(controller: _code, onSubmitted: _find, autofocus: widget.code == null),
    if (_error != null) FormError(_error),
    _searching
        ? const Center(child: CircularProgressIndicator())
        : ActionButton('Buscar la clase', wide: true, onPressed: _find),
  ];

  List<Widget> _found(BuildContext context, ClassPreview preview) => [
    Center(
      child: SizedBox(
        width: 176,
        child: NotebookCover(
          name: preview.name,
          subtitle: subtitleOf(preview),
          color: preview.color,
          pattern: preview.pattern,
        ),
      ),
    ),
    Text(
      preview.name,
      textAlign: TextAlign.center,
      style: Theme.of(context).textTheme.headlineMedium,
    ),
    Row(
      mainAxisAlignment: MainAxisAlignment.center,
      children: [
        Avatar(preview.owner, size: 32),
        const SizedBox(width: 10),
        Flexible(
          child: Text(
            preview.studentCount == 0
                ? preview.owner.name
                : '${preview.owner.name} · ${Words.count(preview.studentCount, 'estudiante', 'estudiantes')}',
          ),
        ),
      ],
    ),
    if (!_signedIn) ...[
      const Text(
        'Para entrar necesitas una cuenta. Es gratis y no te pedimos el teléfono.',
        textAlign: TextAlign.center,
      ),
      ActionButton(
        'Crear mi cuenta y entrar',
        wide: true,
        onPressed: () async => openScreen<void>(context, RegisterScreen(code: preview.code)),
      ),
      ActionButton(
        'Ya tengo cuenta',
        look: ActionLook.outlined,
        wide: true,
        onPressed: () async => openScreen<void>(context, LoginScreen(code: preview.code)),
      ),
    ] else if (preview.isMember)
      ActionButton(
        'Ir a la clase',
        wide: true,
        onPressed: () async => Navigator.of(context)
            .pushReplacement(MaterialPageRoute<void>(builder: (_) => ClassScreen(id: preview.id))),
      )
    else if (preview.isPending)
      NoticeBox.text(
        'Ya pediste entrar. Te avisamos cuando te acepten.',
        icon: LucideIcons.clock,
        tone: TagTone.yellow,
      )
    else ...[
      ActionButton(
        preview.requireApproval ? 'Pedir entrar' : 'Entrar a la clase',
        wide: true,
        onPressed: _join,
      ),
      if (preview.requireApproval)
        Text(
          'Tu docente revisa cada solicitud.',
          textAlign: TextAlign.center,
          style: Theme.of(context).textTheme.bodySmall,
        ),
    ],
    TextButton(
      onPressed: () => setState(() => _preview = null),
      child: const Text('Usar otro código'),
    ),
  ];
}

void finishJoin(BuildContext context, JoinAnswer answer) {
  final navigator = Navigator.of(context);
  if (answer.isInside) {
    navigator.popUntil((route) => route.isFirst);
    navigator.push(MaterialPageRoute<void>(builder: (_) => ClassScreen(id: answer.groupId)));
  } else if (answer.isPending) {
    navigator.popUntil((route) => route.isFirst);
  }
  if (answer.message != null) {
    showMessage(answer.message!, bad: !answer.isInside && !answer.isPending);
  }
}
