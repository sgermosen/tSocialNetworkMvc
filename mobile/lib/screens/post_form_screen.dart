import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../models/post.dart';
import '../services/api_client.dart';
import '../state/session_state.dart';
import '../theme.dart';
import '../widgets/attachments.dart';
import '../widgets/dialogs.dart';
import '../widgets/forms.dart';
import '../widgets/pieces.dart';

class PostFormScreen extends StatefulWidget {
  final int? classId;
  final bool isStaff;
  final Post? post;

  const PostFormScreen({super.key, this.classId, this.isStaff = false, this.post});

  @override
  State<PostFormScreen> createState() => _PostFormScreenState();
}

class _PostFormScreenState extends State<PostFormScreen> {
  late final _title = TextEditingController(text: widget.post?.title);
  late final _body = TextEditingController(text: widget.post?.body);
  final _files = PickedFiles();
  late PostKind _kind =
      widget.post?.kind ?? (widget.isStaff ? PostKind.announcement : PostKind.general);
  String? _error;
  bool _sent = false;

  bool get _isNew => widget.post == null;

  bool get _hasText =>
      _title.text.trim() != (widget.post?.title ?? '') ||
      _body.text.trim() != (widget.post?.body ?? '') ||
      !_files.isEmpty;

  @override
  void dispose() {
    _title.dispose();
    _body.dispose();
    _files.dispose();
    super.dispose();
  }

  Future<void> _send() async {
    final title = _title.text.trim();
    final body = _body.text.trim();
    final kept = widget.post?.attachments.isNotEmpty ?? false;
    if (title.isEmpty && body.isEmpty && _files.isEmpty && !kept) {
      setState(() => _error = 'Escribe algo o adjunta un archivo.');
      return;
    }
    final navigator = Navigator.of(context);
    final api = context.read<SessionState>().api;
    setState(() => _error = null);
    try {
      final post = _isNew
          ? await api.createPost(
              classId: widget.classId,
              title: title,
              body: body,
              kind: _kind,
              files: _files.added,
            )
          : await api.updatePost(widget.post!.id, title: title, body: body, kind: _kind);
      _sent = true;
      navigator.pop(post);
    } on ApiException catch (error) {
      if (mounted) {
        setState(() => _error = error.message);
      }
    }
  }

  Future<void> _close() async {
    final navigator = Navigator.of(context);
    final sure =
        !_hasText ||
        await confirm(
          context,
          title: _isNew ? '¿Descartar lo que escribiste?' : '¿Descartar los cambios?',
          yes: 'Descartar',
          no: 'Seguir escribiendo',
        );
    if (sure) {
      _sent = true;
      navigator.pop();
    }
  }

  @override
  Widget build(BuildContext context) {
    final community = _isNew && widget.classId == null;
    return PopScope(
      canPop: false,
      onPopInvokedWithResult: (popped, _) {
        if (!popped && !_sent) {
          _close();
        }
      },
      child: Scaffold(
        appBar: AppBar(
          title: Text(_isNew ? 'Publicar' : 'Editar publicación'),
          actions: [
            Padding(
              padding: const EdgeInsets.only(right: 12),
              child: ActionButton(
                _isNew ? 'Publicar' : 'Guardar',
                look: ActionLook.yellow,
                onPressed: _send,
              ),
            ),
          ],
        ),
        body: PageBody(
          children: [
            if (_error != null) FormError(_error),
            if (_isNew && !community)
              Column(
                spacing: 8,
                children: [
                  if (widget.isStaff)
                    Row(
                      spacing: 8,
                      children: [
                        _pill(PostKind.announcement, 'Aviso', LucideIcons.megaphone),
                        _pill(PostKind.material, 'Material', LucideIcons.bookOpen),
                      ],
                    ),
                  Row(
                    spacing: 8,
                    children: [
                      _pill(PostKind.general, 'Mensaje', LucideIcons.messageSquare),
                      _pill(PostKind.question, 'Pregunta', LucideIcons.circleQuestionMark),
                    ],
                  ),
                ],
              ),
            TextBox(
              label: 'Mensaje',
              showLabel: false,
              controller: _body,
              lines: 6,
              maxLength: 4000,
              autofocus: _isNew,
              hint: community
                  ? 'Comparte algo con todos'
                  : widget.isStaff
                  ? 'Escribe un aviso para la clase'
                  : 'Pregunta o comparte algo con la clase',
            ),
            TextBox(label: 'Título', optional: true, controller: _title, maxLength: 100),
            if (_isNew)
              FileField(files: _files, hint: 'Hasta 10 archivos de 20 MB')
            else if (widget.post!.attachments.isNotEmpty)
              AttachmentList(widget.post!.attachments),
          ],
        ),
      ),
    );
  }

  Widget _pill(PostKind kind, String text, IconData icon) {
    final p = Palette.of(context);
    final selected = kind == _kind;
    return Expanded(
      child: Semantics(
        inMutuallyExclusiveGroup: true,
        checked: selected,
        child: Material(
          color: selected ? p.tint : p.sheet,
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(8),
            side: BorderSide(color: selected ? p.boardText : p.lineStrong, width: selected ? 2 : 1),
          ),
          clipBehavior: Clip.antiAlias,
          child: InkWell(
            onTap: () => setState(() => _kind = kind),
            child: Padding(
              padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 12),
              child: Row(
                children: [
                  Icon(icon, size: 19, color: selected ? p.boardText : p.inkSoft),
                  const SizedBox(width: 9),
                  Flexible(
                    child: Text(
                      text,
                      style: TextStyle(
                        fontWeight: FontWeight.w700,
                        color: selected ? p.boardText : p.ink,
                      ),
                    ),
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
