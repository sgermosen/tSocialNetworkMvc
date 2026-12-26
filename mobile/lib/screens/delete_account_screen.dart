import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../services/api_client.dart';
import '../state/session_state.dart';
import '../state/settings_state.dart';
import '../utils/navigation.dart';
import '../widgets/forms.dart';
import '../widgets/pieces.dart';

class DeleteAccountScreen extends StatefulWidget {
  const DeleteAccountScreen({super.key});

  @override
  State<DeleteAccountScreen> createState() => _DeleteAccountScreenState();
}

class _DeleteAccountScreenState extends State<DeleteAccountScreen> {
  final _password = TextEditingController();
  String? _error;

  @override
  void dispose() {
    _password.dispose();
    super.dispose();
  }

  Future<void> _delete() async {
    if (_password.text.isEmpty) {
      setState(() => _error = 'Escribe tu contraseña.');
      return;
    }
    final navigator = Navigator.of(context);
    final settings = context.read<SettingsState>();
    setState(() => _error = null);
    try {
      await context.read<SessionState>().deleteAccount(_password.text);
      await settings.clearDrafts();
      navigator.popUntil((route) => route.isFirst);
      showMessage('Tu cuenta y tus datos se borraron.');
    } on ApiException catch (error) {
      if (mounted) {
        setState(() => _error = error.message);
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Eliminar cuenta')),
      body: PageBody(
        children: [
          const Text(
            'Borramos para siempre tu nombre, correo, foto, mensajes, comentarios, entregas, notas y resultados de quizzes. No se puede deshacer.',
          ),
          const Text(
            'Si creaste clases, quedan archivadas para que tus estudiantes conserven su trabajo. Tu nombre aparecerá como «Cuenta eliminada».',
          ),
          const Text(
            'Si quieres guardar las notas de una clase, compártelas antes desde la sección Notas.',
          ),
          if (_error != null) FormError(_error),
          PasswordBox(label: 'Escribe tu contraseña para confirmar', controller: _password),
          ActionButton(
            'Eliminar mi cuenta para siempre',
            look: ActionLook.danger,
            wide: true,
            onPressed: _delete,
          ),
          TextButton(onPressed: () => Navigator.pop(context), child: const Text('Conservarla')),
        ],
      ),
    );
  }
}
