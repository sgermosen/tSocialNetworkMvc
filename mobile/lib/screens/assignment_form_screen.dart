import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../models/assignment.dart';
import '../services/api_client.dart';
import '../state/session_state.dart';
import '../utils/words.dart';
import '../widgets/attachments.dart';
import '../widgets/forms.dart';

class AssignmentFormScreen extends StatefulWidget {
  final int classId;
  final AssignmentDetail? item;

  const AssignmentFormScreen({super.key, required this.classId, this.item});

  @override
  State<AssignmentFormScreen> createState() => _AssignmentFormScreenState();
}

class _AssignmentFormScreenState extends State<AssignmentFormScreen> {
  final _form = GlobalKey<FormState>();
  final _top = ScrollController();
  late final _name = TextEditingController(text: widget.item?.title);
  late final _instructions = TextEditingController(text: widget.item?.instructions);
  late final _maxScore = TextEditingController(text: Words.score(widget.item?.maxScore ?? 100));
  late final _files = PickedFiles(widget.item?.attachments ?? const []);
  late DateTime? _dueAt = widget.item?.dueAt;
  late bool _allowLate = widget.item?.allowLate ?? true;
  String? _error;

  @override
  void dispose() {
    _top.dispose();
    _name.dispose();
    _instructions.dispose();
    _maxScore.dispose();
    _files.dispose();
    super.dispose();
  }

  String? _validateScore(String? text) {
    final value = Words.parseScore(text ?? '');
    return value == null || value < 1 || value > 1000 ? 'Escribe un número entre 1 y 1000.' : null;
  }

  Future<void> _save() async {
    if (!_form.currentState!.validate()) {
      return;
    }
    final navigator = Navigator.of(context);
    setState(() => _error = null);
    try {
      navigator.pop(
        await context.read<SessionState>().api.saveAssignment(
          id: widget.item?.id,
          classId: widget.classId,
          name: _name.text.trim(),
          instructions: _instructions.text.trim(),
          dueAt: _dueAt,
          maxScore: Words.parseScore(_maxScore.text)!,
          allowLate: _allowLate,
          keep: _files.keptKeys,
          files: _files.added,
        ),
      );
    } on ApiException catch (error) {
      if (mounted) {
        setState(() => _error = error.message);
        _top.jumpTo(0);
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    final isNew = widget.item == null;
    return Scaffold(
      appBar: AppBar(title: Text(isNew ? 'Poner tarea' : 'Editar tarea')),
      body: SingleChildScrollView(
        controller: _top,
        padding: const EdgeInsets.fromLTRB(16, 18, 16, 28),
        child: Center(
          child: ConstrainedBox(
            constraints: const BoxConstraints(maxWidth: 560),
            child: Form(
              key: _form,
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                spacing: 16,
                children: [
                  if (_error != null) FormError(_error),
                  TextBox(
                    label: 'Título',
                    controller: _name,
                    hint: 'Problemas de fracciones, página 42',
                    maxLength: 150,
                    autofocus: isNew,
                    validator: notEmpty('Ponle un título a la tarea.'),
                  ),
                  TextBox(
                    label: 'Instrucciones',
                    optional: true,
                    controller: _instructions,
                    hint: 'Qué hay que hacer y cómo lo vas a evaluar',
                    lines: 5,
                    maxLength: 4000,
                  ),
                  FileField(files: _files, hint: 'Guías, imágenes, audio o documentos'),
                  DateTimeBox(
                    label: 'Fecha de entrega',
                    value: _dueAt,
                    onChanged: (value) => setState(() => _dueAt = value),
                  ),
                  TextBox(
                    label: 'Vale (puntos)',
                    controller: _maxScore,
                    keyboard: const TextInputType.numberWithOptions(decimal: true),
                    action: TextInputAction.done,
                    validator: _validateScore,
                  ),
                  CheckRow(
                    value: _allowLate,
                    onChanged: (value) => setState(() => _allowLate = value),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        const Text('Aceptar entregas después de la fecha'),
                        Text(
                          'Quedan marcadas como «entregada tarde».',
                          style: Theme.of(context).textTheme.bodySmall,
                        ),
                      ],
                    ),
                  ),
                  ActionButton(
                    isNew ? 'Publicar tarea' : 'Guardar cambios',
                    wide: true,
                    onPressed: _save,
                  ),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }
}
