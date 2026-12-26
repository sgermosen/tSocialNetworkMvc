import 'package:flutter/services.dart';
import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../services/api_client.dart';
import '../state/session_state.dart';
import '../utils/navigation.dart';
import '../widgets/forms.dart';
import '../widgets/pieces.dart';
import 'forgot_screen.dart';
import 'register_screen.dart';

class LoginScreen extends StatefulWidget {
  final String? code;

  const LoginScreen({super.key, this.code});

  @override
  State<LoginScreen> createState() => _LoginScreenState();
}

class _LoginScreenState extends State<LoginScreen> {
  final _form = GlobalKey<FormState>();
  final _email = TextEditingController();
  final _password = TextEditingController();
  String? _error;

  @override
  void dispose() {
    _email.dispose();
    _password.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    if (!_form.currentState!.validate()) {
      return;
    }
    final navigator = Navigator.of(context);
    setState(() => _error = null);
    try {
      await context.read<SessionState>().login(
        _email.text.trim(),
        _password.text,
        code: widget.code,
      );
      TextInput.finishAutofillContext();
      navigator.popUntil((route) => route.isFirst);
    } on ApiException catch (error) {
      if (mounted) {
        setState(() => _error = error.message);
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Entra a tus clases')),
      body: AutofillGroup(
        child: Form(
          key: _form,
          child: PageBody(
            children: [
              if (widget.code != null)
                NoticeBox.text(
                  'Al entrar te llevamos a la clase con el código ${widget.code!.toUpperCase()}.',
                  icon: LucideIcons.keyRound,
                ),
              if (_error != null) FormError(_error),
              TextBox(
                label: 'Correo',
                controller: _email,
                keyboard: TextInputType.emailAddress,
                capitals: TextCapitalization.none,
                autofill: const [AutofillHints.username, AutofillHints.email],
                validator: validateEmail,
              ),
              PasswordBox(controller: _password, onSubmitted: _submit),
              ActionButton('Entrar', wide: true, onPressed: _submit),
              TextButton(
                onPressed: () => openScreen<void>(context, ForgotScreen(email: _email.text.trim())),
                child: const Text('Olvidé mi contraseña'),
              ),
              TextButton(
                onPressed: () => Navigator.of(context).pushReplacement(
                  MaterialPageRoute<void>(builder: (_) => RegisterScreen(code: widget.code)),
                ),
                child: const Text('No tengo cuenta. Crearla'),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
