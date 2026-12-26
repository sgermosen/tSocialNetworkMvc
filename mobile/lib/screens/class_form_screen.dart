import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../models/classroom.dart';
import '../services/api_client.dart';
import '../state/session_state.dart';
import '../theme.dart';
import '../widgets/cover.dart';
import '../widgets/forms.dart';
import '../widgets/remote_view.dart';
import 'invite_screen.dart';

class ClassFormScreen extends StatefulWidget {
  final ClassDetail? item;

  const ClassFormScreen({super.key, this.item});

  @override
  State<ClassFormScreen> createState() => _ClassFormScreenState();
}

class _ClassFormScreenState extends State<ClassFormScreen> {
  final _form = GlobalKey<FormState>();
  final _top = ScrollController();
  late final _name = TextEditingController(text: widget.item?.name);
  late final _section = TextEditingController(text: widget.item?.section);
  late final _description = TextEditingController(text: widget.item?.description);
  late final Remote<List<ClassType>> _types = Remote(
    () => context.read<SessionState>().api.getClassTypes(),
  );
  late String _color = widget.item?.color ?? 'azul';
  late bool _codeEnabled = widget.item?.codeEnabled ?? true;
  late bool _requireApproval = widget.item?.requireApproval ?? false;
  late bool _studentsCanPost = widget.item?.studentsCanPost ?? true;
  late bool _studentsCanMessage = widget.item?.studentsCanMessage ?? false;
  int? _typeId;
  String? _error;

  @override
  void dispose() {
    _top.dispose();
    _name.dispose();
    _section.dispose();
    _description.dispose();
    _types.dispose();
    super.dispose();
  }

  int? _currentType(List<ClassType> types) =>
      _typeId ??
      types.where((t) => t.name == widget.item?.type).firstOrNull?.id ??
      types.firstOrNull?.id;

  Future<void> _save() async {
    if (!_form.currentState!.validate()) {
      return;
    }
    final navigator = Navigator.of(context);
    final api = context.read<SessionState>().api;
    setState(() => _error = null);
    try {
      final saved = await api.saveClass(widget.item?.id, {
        'name': _name.text.trim(),
        'section': _section.text.trim(),
        'description': _description.text.trim(),
        'color': _color,
        'typeId': _currentType(_types.data ?? []) ?? 0,
        'codeEnabled': _codeEnabled,
        'requireApproval': _requireApproval,
        'studentsCanPost': _studentsCanPost,
        'studentsCanMessage': _studentsCanMessage,
      });
      if (widget.item == null) {
        await navigator.pushReplacement(
          MaterialPageRoute<void>(builder: (_) => InviteScreen(item: saved, isNew: true)),
        );
      } else {
        navigator.pop(saved);
      }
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
      appBar: AppBar(title: Text(isNew ? 'Crear clase' : 'Ajustes de la clase')),
      body: RemoteView<List<ClassType>>(
        remote: _types,
        refreshable: false,
        live: false,
        builder: (context, types) => SingleChildScrollView(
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
                    Center(
                      child: SizedBox(
                        width: 148,
                        child: ExcludeSemantics(
                          child: ListenableBuilder(
                            listenable: Listenable.merge([_name, _section]),
                            builder: (_, _) => NotebookCover(
                              name: _name.text.trim().isEmpty ? 'Tu clase' : _name.text.trim(),
                              subtitle: _section.text.trim(),
                              color: _color,
                              pattern: widget.item?.pattern ?? 2,
                            ),
                          ),
                        ),
                      ),
                    ),
                    if (_error != null) FormError(_error),
                    TextBox(
                      label: 'Nombre de la clase',
                      controller: _name,
                      hint: 'Matemática',
                      maxLength: 100,
                      validator: notEmpty('Escribe el nombre de la clase.'),
                    ),
                    TextBox(
                      label: 'Curso o sección',
                      optional: true,
                      controller: _section,
                      hint: '4.º B',
                      maxLength: 60,
                    ),
                    Labeled('Color del cuaderno', child: _colors(context)),
                    if (types.length > 1)
                      Labeled(
                        'Tipo',
                        child: DropdownButtonFormField<int>(
                          initialValue: _currentType(types),
                          isExpanded: true,
                          borderRadius: BorderRadius.circular(8),
                          items: [
                            for (final type in types)
                              DropdownMenuItem(value: type.id, child: Text(type.name)),
                          ],
                          onChanged: (value) => _typeId = value,
                        ),
                      ),
                    TextBox(
                      label: 'Descripción',
                      optional: true,
                      controller: _description,
                      hint: 'Horario, aula, materiales que hacen falta…',
                      lines: 3,
                      maxLength: 1000,
                    ),
                    Labeled(
                      'Cómo funciona la clase',
                      child: Column(
                        children: [
                          if (!isNew)
                            CheckRow(
                              value: _codeEnabled,
                              onChanged: (value) => setState(() => _codeEnabled = value),
                              child: const Text('Permitir entrar con el código'),
                            ),
                          CheckRow(
                            value: _requireApproval,
                            onChanged: (value) => setState(() => _requireApproval = value),
                            child: const Text('Revisar cada solicitud antes de dejar entrar'),
                          ),
                          CheckRow(
                            value: _studentsCanPost,
                            onChanged: (value) => setState(() => _studentsCanPost = value),
                            child: const Text('Los estudiantes pueden publicar en el muro'),
                          ),
                          CheckRow(
                            value: _studentsCanMessage,
                            onChanged: (value) => setState(() => _studentsCanMessage = value),
                            child: Column(
                              crossAxisAlignment: CrossAxisAlignment.start,
                              children: [
                                const Text('Los estudiantes pueden escribirse entre ellos'),
                                Text(
                                  'Siempre pueden escribirte a ti.',
                                  style: Theme.of(context).textTheme.bodySmall,
                                ),
                              ],
                            ),
                          ),
                        ],
                      ),
                    ),
                    ActionButton(
                      isNew ? 'Crear clase' : 'Guardar cambios',
                      wide: true,
                      onPressed: _save,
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

  Widget _colors(BuildContext context) {
    final p = Palette.of(context);
    final colors = ClassColor.all.entries.toList();

    Widget swatch(MapEntry<String, ClassColor> entry) => Expanded(
      child: Semantics(
        button: true,
        inMutuallyExclusiveGroup: true,
        checked: entry.key == _color,
        label: entry.key,
        child: InkWell(
          borderRadius: BorderRadius.circular(10),
          onTap: () => setState(() => _color = entry.key),
          child: Container(
            height: 50,
            padding: const EdgeInsets.all(4),
            decoration: BoxDecoration(
              borderRadius: BorderRadius.circular(10),
              border: Border.all(
                color: entry.key == _color ? p.ink : Colors.transparent,
                width: 2.5,
              ),
            ),
            child: Container(
              decoration: BoxDecoration(
                color: entry.value.color,
                borderRadius: BorderRadius.circular(6),
                border: Border(left: BorderSide(color: entry.value.deep, width: 9)),
              ),
              child: entry.key == _color
                  ? Icon(LucideIcons.check, color: entry.value.on, size: 22)
                  : null,
            ),
          ),
        ),
      ),
    );

    return Column(
      spacing: 6,
      children: [
        for (var i = 0; i < colors.length; i += 4)
          Row(spacing: 6, children: [for (final entry in colors.skip(i).take(4)) swatch(entry)]),
      ],
    );
  }
}
