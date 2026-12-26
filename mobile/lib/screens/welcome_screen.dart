import 'package:flutter/foundation.dart';
import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../config.dart';
import '../models/classroom.dart';
import '../state/session_state.dart';
import '../theme.dart';
import '../utils/navigation.dart';
import '../widgets/cover.dart';
import '../widgets/forms.dart';
import '../widgets/pieces.dart';
import 'join_screen.dart';
import 'login_screen.dart';
import 'register_screen.dart';
import 'server_screen.dart';

class WelcomeScreen extends StatefulWidget {
  const WelcomeScreen({super.key});

  @override
  State<WelcomeScreen> createState() => _WelcomeScreenState();
}

class _WelcomeScreenState extends State<WelcomeScreen> {
  final _code = TextEditingController();

  @override
  void dispose() {
    _code.dispose();
    super.dispose();
  }

  Future<void> _find() async {
    final code = _code.text.trim();
    if (code.isEmpty) {
      showMessage('Escribe el código que te dio tu docente.', bad: true);
      return;
    }
    if (context.read<SessionState>().api.client.server.isEmpty) {
      showMessage('Esta app todavía no está conectada a un servidor.', bad: true);
      return;
    }
    await openScreen<void>(context, JoinScreen(code: code));
  }

  @override
  Widget build(BuildContext context) {
    final text = Theme.of(context).textTheme;
    final p = Palette.of(context);
    return Scaffold(
      backgroundColor: Palette.stage,
      body: SafeArea(
        child: Center(
          child: ConstrainedBox(
            constraints: const BoxConstraints(maxWidth: 520),
            child: ListView(
              padding: const EdgeInsets.fromLTRB(22, 14, 22, 24),
              children: [
                Row(
                  children: [
                    const Icon(LucideIcons.notebookText, color: Palette.pencil),
                    const SizedBox(width: 10),
                    Expanded(
                      child: Text(
                        AppConfig.name,
                        style: text.titleLarge!.copyWith(color: Colors.white),
                      ),
                    ),
                    if (kDebugMode)
                      IconButton(
                        tooltip: 'Servidor',
                        color: Colors.white,
                        onPressed: () => openScreen<void>(context, const ServerScreen()),
                        icon: const Icon(LucideIcons.server, size: 21),
                      ),
                    TextButton(
                      style: TextButton.styleFrom(foregroundColor: Colors.white),
                      onPressed: () => openScreen<void>(context, const LoginScreen()),
                      child: const Text('Entrar'),
                    ),
                  ],
                ),
                const SizedBox(height: 22),
                const _Desk(),
                const SizedBox(height: 26),
                Text.rich(
                  const TextSpan(
                    children: [
                      TextSpan(text: 'Tu clase, organizada.\nTu número, '),
                      TextSpan(
                        text: 'privado',
                        style: TextStyle(
                          decoration: TextDecoration.underline,
                          decorationColor: Palette.pencil,
                          decorationThickness: 2,
                        ),
                      ),
                      TextSpan(text: '.'),
                    ],
                  ),
                  style: text.displaySmall!.copyWith(color: Colors.white),
                ),
                const SizedBox(height: 10),
                const Text(
                  'Avisos, tareas, notas y quizzes de cada clase en un solo lugar.',
                  style: TextStyle(color: Palette.chalk, fontSize: 17),
                ),
                const SizedBox(height: 22),
                YellowButton(
                  'Crear mi cuenta',
                  onPressed: () => openScreen<void>(context, const RegisterScreen()),
                ),
                const SizedBox(height: 26),
                const Text(
                  '¿Tu docente te dio un código?',
                  style: TextStyle(color: Colors.white, fontWeight: FontWeight.w700),
                ),
                const SizedBox(height: 8),
                Row(
                  children: [
                    Expanded(
                      child: CodeInput(controller: _code, onSubmitted: _find),
                    ),
                    const SizedBox(width: 10),
                    ActionButton('Buscar', look: ActionLook.yellow, onPressed: _find),
                  ],
                ),
                if (kReleaseMode && context.read<SessionState>().api.client.server.isEmpty)
                  Padding(
                    padding: const EdgeInsets.only(top: 18),
                    child: Text(
                      'Falta la dirección del servidor en esta compilación.',
                      style: TextStyle(color: p.warnSoft),
                    ),
                  ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}

class _Desk extends StatelessWidget {
  const _Desk();

  @override
  Widget build(BuildContext context) {
    final height = MediaQuery.sizeOf(context).height > 760 ? 236.0 : 184.0;
    final width = height * .68;
    Widget book(double angle, NotebookCover cover) => Transform.rotate(
      angle: angle,
      child: SizedBox(width: width, child: cover),
    );

    return ExcludeSemantics(
      child: SizedBox(
        height: height,
        child: Stack(
          alignment: Alignment.center,
          children: [
            Transform.translate(
              offset: Offset(-width * .72, 6),
              child: book(
                -.12,
                const NotebookCover(
                  name: 'Ciencias',
                  subtitle: '3.º C',
                  color: 'turquesa',
                  pattern: 3,
                ),
              ),
            ),
            Transform.translate(
              offset: Offset(width * .72, 8),
              child: book(
                .1,
                const NotebookCover(name: 'Lengua', subtitle: '5.º A', color: 'rojo', pattern: 1),
              ),
            ),
            book(
              -.02,
              const NotebookCover(name: 'Mate', subtitle: '4.º B', color: 'azul', pattern: 2),
            ),
          ],
        ),
      ),
    );
  }
}

class CodeInput extends StatelessWidget {
  final TextEditingController controller;
  final VoidCallback onSubmitted;
  final bool autofocus;

  const CodeInput({
    super.key,
    required this.controller,
    required this.onSubmitted,
    this.autofocus = false,
  });

  @override
  Widget build(BuildContext context) {
    return Semantics(
      label: 'Código de la clase',
      child: TextField(
        controller: controller,
        autofocus: autofocus,
        autocorrect: false,
        enableSuggestions: false,
        maxLength: 12,
        textCapitalization: TextCapitalization.characters,
        textInputAction: TextInputAction.search,
        onSubmitted: (_) => onSubmitted(),
        style: const TextStyle(
          fontFamily: 'AtkinsonMono',
          fontWeight: FontWeight.w700,
          fontSize: 21,
          letterSpacing: 3,
        ),
        decoration: const InputDecoration(hintText: 'K7M2QX', counterText: ''),
      ),
    );
  }
}

String subtitleOf(ClassPreview item) {
  final section = item.section;
  return section == null || section.isEmpty ? item.owner.name : section;
}
