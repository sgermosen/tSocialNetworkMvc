import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../services/api_client.dart';
import '../state/session_state.dart';
import '../utils/navigation.dart';
import '../widgets/forms.dart';
import '../widgets/pieces.dart';

class ProfileFormScreen extends StatefulWidget {
  const ProfileFormScreen({super.key});

  @override
  State<ProfileFormScreen> createState() => _ProfileFormScreenState();
}

class _ProfileFormScreenState extends State<ProfileFormScreen> {
  late final SessionState _session = context.read<SessionState>();
  final _form = GlobalKey<FormState>();
  late final _name = TextEditingController(text: _session.me.name);
  late final _lastname = TextEditingController(text: _session.me.lastname);
  late final _nickName = TextEditingController(text: _session.me.nickName);
  late final _bio = TextEditingController(text: _session.me.bio);
  late bool _isTeacher = _session.me.isTeacher;
  String? _error;

  @override
  void dispose() {
    _name.dispose();
    _lastname.dispose();
    _nickName.dispose();
    _bio.dispose();
    super.dispose();
  }

  Future<void> _save() async {
    if (!_form.currentState!.validate()) {
      return;
    }
    final navigator = Navigator.of(context);
    setState(() => _error = null);
    try {
      await _session.updateAccount(
        await _session.api.updateProfile(
          name: _name.text.trim(),
          lastname: _lastname.text.trim(),
          nickName: _nickName.text.trim(),
          bio: _bio.text.trim(),
          isTeacher: _isTeacher,
        ),
      );
      showMessage('Datos guardados.');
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
      appBar: AppBar(title: const Text('Tus datos')),
      body: Form(
        key: _form,
        child: PageBody(
          children: [
            if (_error != null) FormError(_error),
            TextBox(
              label: 'Nombre',
              controller: _name,
              capitals: TextCapitalization.words,
              maxLength: 50,
              validator: notEmpty('Escribe tu nombre.'),
            ),
            TextBox(
              label: 'Apellido',
              controller: _lastname,
              capitals: TextCapitalization.words,
              maxLength: 50,
              validator: notEmpty('Escribe tu apellido.'),
            ),
            TextBox(
              label: 'Cómo te dicen',
              optional: true,
              controller: _nickName,
              capitals: TextCapitalization.words,
              maxLength: 30,
            ),
            TextBox(
              label: 'Sobre ti',
              optional: true,
              controller: _bio,
              lines: 3,
              maxLength: 500,
              help: 'Lo ven las personas de tus clases.',
            ),
            Labeled(
              'Soy…',
              child: Row(
                children: [
                  Expanded(
                    child: ChoiceTile(
                      title: 'Docente',
                      selected: _isTeacher,
                      onTap: () => setState(() => _isTeacher = true),
                    ),
                  ),
                  const SizedBox(width: 8),
                  Expanded(
                    child: ChoiceTile(
                      title: 'Estudiante',
                      selected: !_isTeacher,
                      onTap: () => setState(() => _isTeacher = false),
                    ),
                  ),
                ],
              ),
            ),
            ActionButton('Guardar datos', wide: true, onPressed: _save),
          ],
        ),
      ),
    );
  }
}
