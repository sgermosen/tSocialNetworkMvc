import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../services/api_client.dart';
import '../state/session_state.dart';
import '../utils/navigation.dart';
import '../widgets/forms.dart';
import '../widgets/pieces.dart';

class PasswordScreen extends StatefulWidget {
  const PasswordScreen({super.key});

  @override
  State<PasswordScreen> createState() => _PasswordScreenState();
}

class _PasswordScreenState extends State<PasswordScreen> {
  final _form = GlobalKey<FormState>();
  final _old = TextEditingController();
  final _new = TextEditingController();
  final _confirm = TextEditingController();
  String? _error;

  @override
  void dispose() {
    _old.dispose();
    _new.dispose();
    _confirm.dispose();
    super.dispose();
  }

  Future<void> _save() async {
    if (!_form.currentState!.validate()) {
      return;
    }
    final navigator = Navigator.of(context);
    setState(() => _error = null);
    try {
      await context.read<SessionState>().api.changePassword(
        oldPassword: _old.text,
        newPassword: _new.text,
        confirm: _confirm.text,
      );
      showMessage('Contraseña cambiada. Cerramos tus otras sesiones.');
      navigator.pop();
    } on ApiException catch (error) {
      if (mounted) {
        setState(() => _error = error.message);
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Cambiar contraseña')),
      body: Form(
        key: _form,
        child: PageBody(
          children: [
            if (_error != null) FormError(_error),
            PasswordBox(label: 'Contraseña actual', controller: _old, action: TextInputAction.next),
            PasswordBox(
              label: 'Contraseña nueva',
              controller: _new,
              isNew: true,
              help: 'Al menos 8 caracteres y un número.',
              action: TextInputAction.next,
              validator: validateNewPassword,
            ),
            PasswordBox(
              label: 'Repite la contraseña nueva',
              controller: _confirm,
              isNew: true,
              validator: (value) => value == _new.text ? null : 'Las contraseñas no coinciden.',
              onSubmitted: _save,
            ),
            ActionButton('Cambiar contraseña', wide: true, onPressed: _save),
          ],
        ),
      ),
    );
  }
}
