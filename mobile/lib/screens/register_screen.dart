import 'package:flutter/services.dart';
import 'package:flutter_timezone/flutter_timezone.dart';
import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../services/api_client.dart';
import '../state/session_state.dart';
import '../widgets/forms.dart';
import '../widgets/linked_text.dart';
import '../widgets/pieces.dart';
import 'login_screen.dart';

Future<String?> deviceZone() async {
  try {
    return (await FlutterTimezone.getLocalTimezone()).identifier;
  } on Exception {
    return null;
  }
}

class RegisterScreen extends StatefulWidget {
  final String? code;

  const RegisterScreen({super.key, this.code});

  @override
  State<RegisterScreen> createState() => _RegisterScreenState();
}

class _RegisterScreenState extends State<RegisterScreen> {
  final _form = GlobalKey<FormState>();
  final _top = ScrollController();
  final _firstName = TextEditingController();
  final _lastName = TextEditingController();
  final _email = TextEditingController();
  final _password = TextEditingController();
  late bool? _isTeacher = widget.code == null ? null : false;
  bool _acceptTerms = false;
  String? _error;

  @override
  void dispose() {
    _top.dispose();
    _firstName.dispose();
    _lastName.dispose();
    _email.dispose();
    _password.dispose();
    super.dispose();
  }

  void _fail(String message) {
    if (mounted) {
      setState(() => _error = message);
      _top.animateTo(0, duration: const Duration(milliseconds: 250), curve: Curves.easeOut);
    }
  }

  Future<void> _submit() async {
    final valid = _form.currentState!.validate();
    if (_isTeacher == null) {
      _fail('Dinos si eres docente o estudiante.');
      return;
    }
    if (!valid) {
      _fail('Revisa los campos marcados.');
      return;
    }
    if (!_acceptTerms) {
      _fail('Para crear tu cuenta tienes que aceptar los términos.');
      return;
    }

    final navigator = Navigator.of(context);
    final session = context.read<SessionState>();
    setState(() => _error = null);
    try {
      await session.register(
        isTeacher: _isTeacher!,
        firstName: _firstName.text.trim(),
        lastName: _lastName.text.trim(),
        email: _email.text.trim(),
        password: _password.text,
        acceptTerms: _acceptTerms,
        timeZoneId: await deviceZone(),
        code: widget.code,
      );
      TextInput.finishAutofillContext();
      navigator.popUntil((route) => route.isFirst);
    } on ApiException catch (error) {
      _fail(error.message);
    }
  }

  @override
  Widget build(BuildContext context) {
    final client = context.read<SessionState>().api.client;
    Widget link(String text, String path) => TextButton(
      onPressed: () => openLink(client.url(path)),
      style: TextButton.styleFrom(
        padding: EdgeInsets.zero,
        textStyle: const TextStyle(
          fontFamily: 'Atkinson',
          fontWeight: FontWeight.w700,
          fontSize: 16.5,
          decoration: TextDecoration.underline,
        ),
      ),
      child: Text(text),
    );

    return Scaffold(
      appBar: AppBar(title: const Text('Crea tu cuenta')),
      body: AutofillGroup(
        child: Form(
          key: _form,
          child: SingleChildScrollView(
            controller: _top,
            padding: const EdgeInsets.fromLTRB(16, 18, 16, 28),
            child: Center(
              child: ConstrainedBox(
                constraints: const BoxConstraints(maxWidth: 560),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  spacing: 16,
                  children: [
                    if (widget.code != null)
                      NoticeBox.text(
                        'Al terminar entras directo a la clase con el código ${widget.code!.toUpperCase()}.',
                        icon: LucideIcons.keyRound,
                      ),
                    if (_error != null) FormError(_error),
                    Labeled(
                      'Soy…',
                      child: Column(
                        spacing: 8,
                        children: [
                          ChoiceTile(
                            title: 'Docente',
                            subtitle: 'Creo clases y califico',
                            selected: _isTeacher == true,
                            onTap: () => setState(() => _isTeacher = true),
                          ),
                          ChoiceTile(
                            title: 'Estudiante',
                            subtitle: 'Entro con un código',
                            selected: _isTeacher == false,
                            onTap: () => setState(() => _isTeacher = false),
                          ),
                        ],
                      ),
                    ),
                    TextBox(
                      label: 'Nombre',
                      controller: _firstName,
                      capitals: TextCapitalization.words,
                      autofill: const [AutofillHints.givenName],
                      maxLength: 50,
                      validator: notEmpty('Escribe tu nombre.'),
                    ),
                    TextBox(
                      label: 'Apellido',
                      controller: _lastName,
                      capitals: TextCapitalization.words,
                      autofill: const [AutofillHints.familyName],
                      maxLength: 50,
                      validator: notEmpty('Escribe tu apellido.'),
                    ),
                    TextBox(
                      label: 'Correo',
                      controller: _email,
                      keyboard: TextInputType.emailAddress,
                      capitals: TextCapitalization.none,
                      autofill: const [AutofillHints.newUsername, AutofillHints.email],
                      help: 'Nadie de tus clases lo verá. Sirve para entrar y recuperar tu cuenta.',
                      validator: validateEmail,
                    ),
                    PasswordBox(
                      controller: _password,
                      isNew: true,
                      help: 'Al menos 8 caracteres y un número.',
                      validator: validateNewPassword,
                    ),
                    CheckRow(
                      value: _acceptTerms,
                      onChanged: (value) => setState(() => _acceptTerms = value),
                      child: const Text(
                        'Acepto los términos y la política de privacidad. Si tengo menos de 13 años, mi madre, padre o tutor me dio permiso.',
                      ),
                    ),
                    Wrap(
                      spacing: 20,
                      children: [
                        link('Leer los términos', '/terminos'),
                        link('Leer la privacidad', '/privacidad'),
                      ],
                    ),
                    ActionButton('Crear mi cuenta', wide: true, onPressed: _submit),
                    Center(
                      child: TextButton(
                        onPressed: () => Navigator.of(context).pushReplacement(
                          MaterialPageRoute<void>(builder: (_) => LoginScreen(code: widget.code)),
                        ),
                        child: const Text('Ya tengo cuenta. Entrar'),
                      ),
                    ),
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
