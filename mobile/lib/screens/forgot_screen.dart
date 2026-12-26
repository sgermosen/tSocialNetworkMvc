import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../services/api_client.dart';
import '../state/session_state.dart';
import '../widgets/forms.dart';
import '../widgets/pieces.dart';

class ForgotScreen extends StatefulWidget {
  final String email;

  const ForgotScreen({super.key, this.email = ''});

  @override
  State<ForgotScreen> createState() => _ForgotScreenState();
}

class _ForgotScreenState extends State<ForgotScreen> {
  final _form = GlobalKey<FormState>();
  late final _email = TextEditingController(text: widget.email);
  String? _error;
  bool _sent = false;

  @override
  void dispose() {
    _email.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    if (!_form.currentState!.validate()) {
      return;
    }
    setState(() => _error = null);
    try {
      await context.read<SessionState>().api.forgotPassword(_email.text.trim());
      if (mounted) {
        setState(() => _sent = true);
      }
    } on ApiException catch (error) {
      if (mounted) {
        setState(() => _error = error.message);
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Recupera tu cuenta')),
      body: Form(
        key: _form,
        child: PageBody(
          children: _sent
              ? [
                  EmptyState(
                    icon: LucideIcons.mail,
                    title: 'Revisa tu correo',
                    text:
                        'Si hay una cuenta con ${_email.text.trim()}, te llegará un enlace que sirve por 3 horas. Mira también en la carpeta de correo no deseado.',
                    actions: [
                      OutlinedButton(
                        onPressed: () => Navigator.pop(context),
                        child: const Text('Volver a entrar'),
                      ),
                    ],
                  ),
                ]
              : [
                  const Text(
                    'Escribe tu correo y te mandamos un enlace para crear una contraseña nueva.',
                  ),
                  if (_error != null) FormError(_error),
                  TextBox(
                    label: 'Correo',
                    controller: _email,
                    keyboard: TextInputType.emailAddress,
                    capitals: TextCapitalization.none,
                    autofill: const [AutofillHints.email],
                    action: TextInputAction.done,
                    validator: validateEmail,
                    onSubmitted: _submit,
                  ),
                  ActionButton('Enviar el enlace', wide: true, onPressed: _submit),
                ],
        ),
      ),
    );
  }
}
