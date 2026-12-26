import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../state/session_state.dart';
import '../utils/navigation.dart';
import 'forms.dart';

enum ReportTarget {
  post('esta publicación'),
  comment('este comentario'),
  message('este mensaje'),
  user('a esta persona');

  final String text;

  const ReportTarget(this.text);
}

Future<void> openReport(BuildContext context, ReportTarget target, String id) =>
    showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      useSafeArea: true,
      builder: (_) => ReportSheet(target: target, id: id),
    );

class ReportSheet extends StatefulWidget {
  final ReportTarget target;
  final String id;

  const ReportSheet({super.key, required this.target, required this.id});

  @override
  State<ReportSheet> createState() => _ReportSheetState();
}

class _ReportSheetState extends State<ReportSheet> {
  static const _reasons = [
    'Acoso o insultos',
    'Contenido sexual o violento',
    'Se hace pasar por otra persona',
    'Publicidad o engaño',
  ];

  final _form = GlobalKey<FormState>();
  final _reason = TextEditingController();

  @override
  void dispose() {
    _reason.dispose();
    super.dispose();
  }

  Future<void> _send() async {
    if (!_form.currentState!.validate()) {
      return;
    }
    await context.read<SessionState>().api.report(
      widget.target.name,
      widget.id,
      _reason.text.trim(),
    );
    if (mounted) {
      Navigator.pop(context);
    }
    showMessage('Gracias. Lo vamos a revisar.');
  }

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: EdgeInsets.only(bottom: MediaQuery.viewInsetsOf(context).bottom),
      child: SingleChildScrollView(
        padding: const EdgeInsets.fromLTRB(18, 0, 18, 20),
        child: Form(
          key: _form,
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(
                'Denunciar ${widget.target.text}',
                style: Theme.of(context).textTheme.titleLarge,
              ),
              const SizedBox(height: 6),
              Text(
                'La otra persona no sabrá quién la denunció.',
                style: Theme.of(context).textTheme.bodySmall,
              ),
              const SizedBox(height: 14),
              for (final reason in _reasons)
                Padding(
                  padding: const EdgeInsets.only(bottom: 8),
                  child: ChoiceTile(
                    title: reason,
                    selected: _reason.text.startsWith(reason),
                    onTap: () => setState(() => _reason.text = '$reason. '),
                  ),
                ),
              const SizedBox(height: 8),
              TextBox(
                label: 'Cuéntanos qué pasó',
                controller: _reason,
                lines: 3,
                maxLength: 500,
                validator: notEmpty('Cuéntanos qué pasó.'),
                onChanged: (_) => setState(() {}),
              ),
              const SizedBox(height: 16),
              ActionButton('Enviar denuncia', wide: true, onPressed: _send),
            ],
          ),
        ),
      ),
    );
  }
}
