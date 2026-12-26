import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../models/post.dart';
import '../screens/class_screen.dart';
import '../screens/person_screen.dart';
import '../screens/post_form_screen.dart';
import '../state/session_state.dart';
import '../theme.dart';
import '../utils/dates.dart';
import '../utils/navigation.dart';
import 'attachments.dart';
import 'avatar.dart';
import 'dialogs.dart';
import 'forms.dart';
import 'linked_text.dart';
import 'pieces.dart';
import 'readers_sheet.dart';
import 'report_sheet.dart';

class PostCard extends StatefulWidget {
  final Post post;
  final bool showClass;
  final ValueChanged<Post>? onChanged;
  final VoidCallback? onDeleted;
  final VoidCallback? onPinned;

  const PostCard(
    this.post, {
    super.key,
    this.showClass = false,
    this.onChanged,
    this.onDeleted,
    this.onPinned,
  });

  @override
  State<PostCard> createState() => _PostCardState();
}

class _PostCardState extends State<PostCard> {
  late Post _post = widget.post;

  @override
  void didUpdateWidget(PostCard old) {
    super.didUpdateWidget(old);
    if (old.post != widget.post) {
      _post = widget.post;
    }
  }

  void _replace(Post post) {
    if (mounted) {
      setState(() => _post = post);
    }
    widget.onChanged?.call(post);
  }

  Future<void> _react(ReactionType type) async {
    final api = context.read<SessionState>().api;
    await attempt(() async {
      final next = await api.react(_post.id, type);
      if (mounted) {
        setState(() => _post.reactions = next.reactions);
      }
    });
  }

  Future<void> _pin() async {
    final api = context.read<SessionState>().api;
    final pinned = _post.pinned;
    final done = await attempt(
      () async => _replace(await api.pinPost(_post.id)),
      done: pinned ? 'Ya no está fijada.' : 'Quedó fijada arriba.',
    );
    if (done) {
      widget.onPinned?.call();
    }
  }

  Future<void> _edit() async {
    final next = await openScreen<Post>(context, PostFormScreen(post: _post));
    if (next != null) {
      _replace(next);
    }
  }

  Future<void> _delete() async {
    final api = context.read<SessionState>().api;
    final sure = await confirm(
      context,
      title: '¿Eliminar esta publicación?',
      detail: 'También se borran sus comentarios y archivos. No se puede deshacer.',
      yes: 'Eliminar',
    );
    if (sure && await attempt(() => api.deletePost(_post.id), done: 'Publicación eliminada.')) {
      widget.onDeleted?.call();
    }
  }

  Future<void> _showAllComments() async {
    final api = context.read<SessionState>().api;
    await attempt(() async => _replace(await api.getPost(_post.id)));
  }

  void _openHeader() {
    final classId = _post.classId;
    openScreen<void>(
      context,
      widget.showClass && classId != null
          ? ClassScreen(id: classId)
          : PersonScreen(id: _post.owner.id),
    );
  }

  @override
  Widget build(BuildContext context) {
    final p = Palette.of(context);
    final post = _post;
    final title = post.title ?? '';
    final body = post.body ?? '';
    final hidden = post.commentCount - post.comments.length;

    return Sheet(
      highlight: post.isNew ? Palette.pencil : null,
      padding: const EdgeInsets.fromLTRB(16, 14, 8, 10),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Expanded(
                child: InkWell(
                  onTap: _openHeader,
                  borderRadius: BorderRadius.circular(8),
                  child: ConstrainedBox(
                    constraints: const BoxConstraints(minHeight: 48),
                    child: Row(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Avatar(post.owner),
                        const SizedBox(width: 12),
                        Expanded(child: _byline(context, post)),
                      ],
                    ),
                  ),
                ),
              ),
              MoreButton(
                actions: [
                  if (widget.showClass && post.classId != null)
                    MenuAction(
                      LucideIcons.userRound,
                      'Ver a ${post.owner.name}',
                      () => openScreen<void>(context, PersonScreen(id: post.owner.id)),
                    ),
                  if (post.canPin)
                    MenuAction(
                      post.pinned ? LucideIcons.pinOff : LucideIcons.pin,
                      post.pinned ? 'Quitar de arriba' : 'Fijar arriba',
                      _pin,
                    ),
                  if (post.canEdit) MenuAction(LucideIcons.pencil, 'Editar', _edit),
                  if (post.canDelete)
                    MenuAction(LucideIcons.trash2, 'Eliminar', _delete, danger: true),
                  if (!post.isMine)
                    MenuAction(
                      LucideIcons.flag,
                      'Denunciar',
                      () => openReport(context, ReportTarget.post, '${post.id}'),
                      danger: true,
                    ),
                ],
              ),
            ],
          ),
          Padding(
            padding: const EdgeInsets.only(top: 10, right: 8),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                if (title.isNotEmpty) ...[
                  post.kind == PostKind.announcement
                      ? Marker(title)
                      : Text(title, style: Theme.of(context).textTheme.titleLarge),
                  const SizedBox(height: 6),
                ],
                if (body.isNotEmpty) LinkedText(body),
                if (post.attachments.isNotEmpty) ...[
                  const SizedBox(height: 10),
                  AttachmentList(post.attachments),
                ],
              ],
            ),
          ),
          const SizedBox(height: 6),
          Wrap(
            spacing: 6,
            crossAxisAlignment: WrapCrossAlignment.center,
            children: [
              ReactionBar(post.reactions, onReact: _react),
              if (post.showReads && post.audienceCount > 0)
                TextButton.icon(
                  onPressed: () => showModalBottomSheet<void>(
                    context: context,
                    isScrollControlled: true,
                    useSafeArea: true,
                    builder: (_) => ReadersSheet(postId: post.id),
                  ),
                  style: TextButton.styleFrom(foregroundColor: p.inkSoft),
                  icon: const Icon(LucideIcons.eye, size: 19),
                  label: Text(
                    '${post.readCount} de ${post.audienceCount}',
                    semanticsLabel:
                        'La vieron ${post.readCount} de ${post.audienceCount} estudiantes',
                  ),
                ),
            ],
          ),
          if (hidden > 0)
            TextButton.icon(
              onPressed: _showAllComments,
              icon: const Icon(LucideIcons.messageSquare, size: 19),
              label: Text('Ver los ${post.commentCount} comentarios'),
            ),
          for (final comment in post.comments)
            CommentTile(
              comment,
              key: ValueKey(comment.id),
              onChanged: (next) => setState(() {
                post.comments = [
                  for (final item in post.comments) item.id == next.id ? next : item,
                ];
              }),
              onDeleted: () => setState(() {
                post.comments = post.comments.where((c) => c.id != comment.id).toList();
                post.commentCount--;
              }),
            ),
          if (post.canComment)
            CommentBox(
              postId: post.id,
              onSent: (comment) => setState(() {
                post.comments = [...post.comments, comment];
                post.commentCount++;
              }),
            ),
        ],
      ),
    );
  }

  Widget _byline(BuildContext context, Post post) {
    final kind = post.kind.label;
    final teaching = post.kind == PostKind.announcement || post.kind == PostKind.material;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Wrap(
          spacing: 8,
          runSpacing: 4,
          crossAxisAlignment: WrapCrossAlignment.center,
          children: [
            Text(post.owner.name, style: const TextStyle(fontWeight: FontWeight.w700)),
            if (post.ownerIsStaff && !teaching) const Tag('Docente', tone: TagTone.brand),
            if (kind != null)
              Tag(
                kind,
                icon: switch (post.kind) {
                  PostKind.announcement => LucideIcons.megaphone,
                  PostKind.material => LucideIcons.bookOpen,
                  _ => LucideIcons.circleQuestionMark,
                },
                tone: post.kind == PostKind.announcement ? TagTone.yellow : TagTone.plain,
              ),
            if (post.pinned) const Tag('Fijada', icon: LucideIcons.pin),
          ],
        ),
        const SizedBox(height: 2),
        DefaultTextStyle.merge(
          style: Theme.of(context).textTheme.bodySmall!,
          child: Wrap(
            spacing: 6,
            children: [
              Text('${Dates.ago(post.date)}${post.edited ? ' · editada' : ''}'),
              if (widget.showClass && post.classId != null)
                ClassDot(post.className ?? '', post.classColor),
            ],
          ),
        ),
      ],
    );
  }
}

class ReactionBar extends StatelessWidget {
  final List<ReactionCount> reactions;
  final ValueChanged<ReactionType> onReact;

  const ReactionBar(this.reactions, {super.key, required this.onReact});

  Future<void> _choose(BuildContext context) async {
    final options = [for (final type in ReactionType.values) _ReactionOption(type)];
    final type = await showModalBottomSheet<ReactionType>(
      context: context,
      builder: (context) => SafeArea(
        child: Padding(
          padding: const EdgeInsets.fromLTRB(12, 0, 12, 18),
          child: isRoomy(context)
              ? Row(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [for (final option in options) Expanded(child: option)],
                )
              : Wrap(alignment: WrapAlignment.center, children: options),
        ),
      ),
    );
    if (type != null) {
      onReact(type);
    }
  }

  @override
  Widget build(BuildContext context) {
    final p = Palette.of(context);
    return Wrap(
      spacing: 6,
      crossAxisAlignment: WrapCrossAlignment.center,
      children: [
        for (final reaction in reactions.where((r) => r.count > 0))
          Semantics(
            button: true,
            selected: reaction.mine,
            label: '${reaction.type.label}: ${reaction.count}',
            excludeSemantics: true,
            child: InkWell(
              onTap: () => onReact(reaction.type),
              borderRadius: BorderRadius.circular(18),
              child: Container(
                margin: const EdgeInsets.symmetric(vertical: 6),
                padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 6),
                decoration: BoxDecoration(
                  color: reaction.mine ? p.tint : null,
                  borderRadius: BorderRadius.circular(18),
                  border: Border.all(color: reaction.mine ? p.boardText : p.line),
                ),
                child: Text(
                  '${reaction.type.emoji}  ${reaction.count}',
                  style: const TextStyle(fontSize: 14.5, fontWeight: FontWeight.w700, height: 1.3),
                ),
              ),
            ),
          ),
        IconButton(
          tooltip: 'Reaccionar',
          onPressed: () => _choose(context),
          icon: Icon(LucideIcons.smilePlus, size: 21, color: p.inkSoft),
        ),
      ],
    );
  }
}

class _ReactionOption extends StatelessWidget {
  final ReactionType type;

  const _ReactionOption(this.type);

  @override
  Widget build(BuildContext context) => InkWell(
    borderRadius: BorderRadius.circular(12),
    onTap: () => Navigator.pop(context, type),
    child: Padding(
      padding: const EdgeInsets.symmetric(horizontal: 4, vertical: 12),
      child: Column(
        children: [
          ExcludeSemantics(child: Text(type.emoji, style: const TextStyle(fontSize: 30))),
          Text(
            type.label,
            textAlign: TextAlign.center,
            style: Theme.of(context).textTheme.bodySmall,
          ),
        ],
      ),
    ),
  );
}

class CommentTile extends StatefulWidget {
  final Comment comment;
  final ValueChanged<Comment> onChanged;
  final VoidCallback onDeleted;

  const CommentTile(this.comment, {super.key, required this.onChanged, required this.onDeleted});

  @override
  State<CommentTile> createState() => _CommentTileState();
}

class _CommentTileState extends State<CommentTile> with AutomaticKeepAliveClientMixin {
  TextEditingController? _editor;

  @override
  bool get wantKeepAlive => _editor != null;

  void _edit(TextEditingController? editor) {
    setState(() => _editor = editor);
    updateKeepAlive();
  }

  @override
  void dispose() {
    _editor?.dispose();
    super.dispose();
  }

  void _openOwner() => openScreen<void>(context, PersonScreen(id: widget.comment.owner.id));

  Future<void> _save() async {
    final api = context.read<SessionState>().api;
    final next = await api.updateComment(widget.comment.id, _editor!.text.trim());
    if (mounted) {
      _edit(null);
    }
    widget.onChanged(next);
  }

  Future<void> _delete() async {
    final api = context.read<SessionState>().api;
    final sure = await confirm(context, title: '¿Eliminar este comentario?', yes: 'Eliminar');
    if (sure && await attempt(() => api.deleteComment(widget.comment.id))) {
      widget.onDeleted();
    }
  }

  @override
  Widget build(BuildContext context) {
    super.build(context);
    final p = Palette.of(context);
    final comment = widget.comment;
    return Padding(
      padding: const EdgeInsets.only(top: 8),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          GestureDetector(
            excludeFromSemantics: true,
            onTap: _openOwner,
            child: Avatar(comment.owner, size: 32),
          ),
          const SizedBox(width: 10),
          Expanded(
            child: Container(
              padding: const EdgeInsets.symmetric(horizontal: 13, vertical: 9),
              decoration: BoxDecoration(color: p.well, borderRadius: BorderRadius.circular(10)),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Wrap(
                    spacing: 8,
                    crossAxisAlignment: WrapCrossAlignment.center,
                    children: [
                      Text(
                        comment.owner.name,
                        style: const TextStyle(fontSize: 14.5, fontWeight: FontWeight.w700),
                      ),
                      if (comment.ownerIsStaff) const Tag('Docente', tone: TagTone.brand),
                      Text(
                        '${Dates.ago(comment.date)}${comment.edited ? ' · editado' : ''}',
                        style: Theme.of(context).textTheme.bodySmall,
                      ),
                    ],
                  ),
                  const SizedBox(height: 2),
                  if (_editor == null)
                    LinkedText(comment.body)
                  else ...[
                    TextBox(
                      label: 'Editar comentario',
                      showLabel: false,
                      controller: _editor!,
                      lines: 2,
                      maxLength: 2000,
                      autofocus: true,
                    ),
                    Row(
                      children: [
                        ActionButton('Guardar', look: ActionLook.plain, onPressed: _save),
                        TextButton(onPressed: () => _edit(null), child: const Text('Cancelar')),
                      ],
                    ),
                  ],
                ],
              ),
            ),
          ),
          MoreButton(
            tooltip: 'Opciones del comentario',
            actions: [
              if (!comment.isMine)
                MenuAction(LucideIcons.userRound, 'Ver a ${comment.owner.name}', _openOwner),
              if (comment.isMine)
                MenuAction(
                  LucideIcons.pencil,
                  'Editar',
                  () => _edit(TextEditingController(text: comment.body)),
                ),
              if (comment.canDelete)
                MenuAction(LucideIcons.trash2, 'Eliminar', _delete, danger: true),
              if (!comment.isMine)
                MenuAction(
                  LucideIcons.flag,
                  'Denunciar',
                  () => openReport(context, ReportTarget.comment, '${comment.id}'),
                  danger: true,
                ),
            ],
          ),
        ],
      ),
    );
  }
}

class CommentBox extends StatefulWidget {
  final int postId;
  final ValueChanged<Comment> onSent;

  const CommentBox({super.key, required this.postId, required this.onSent});

  @override
  State<CommentBox> createState() => _CommentBoxState();
}

class _CommentBoxState extends State<CommentBox> with AutomaticKeepAliveClientMixin {
  final _text = TextEditingController();
  bool _busy = false;

  @override
  bool get wantKeepAlive => _text.text.isNotEmpty;

  @override
  void initState() {
    super.initState();
    _text.addListener(updateKeepAlive);
  }

  @override
  void dispose() {
    _text.dispose();
    super.dispose();
  }

  Future<void> _send() async {
    final body = _text.text.trim();
    if (body.isEmpty || _busy) {
      return;
    }
    final api = context.read<SessionState>().api;
    setState(() => _busy = true);
    await attempt(() async {
      final comment = await api.addComment(widget.postId, body);
      _text.clear();
      widget.onSent(comment);
    });
    if (mounted) {
      setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    super.build(context);
    final p = Palette.of(context);
    return Padding(
      padding: const EdgeInsets.only(top: 10),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.end,
        children: [
          Expanded(
            child: Semantics(
              label: 'Tu comentario',
              child: TextField(
                controller: _text,
                minLines: 1,
                maxLines: 6,
                maxLength: 2000,
                textCapitalization: TextCapitalization.sentences,
                decoration: const InputDecoration(
                  hintText: 'Escribe un comentario',
                  counterText: '',
                ),
              ),
            ),
          ),
          IconButton(
            tooltip: 'Comentar',
            onPressed: _busy ? null : _send,
            icon: _busy
                ? const SizedBox(
                    width: 20,
                    height: 20,
                    child: CircularProgressIndicator(strokeWidth: 2.4),
                  )
                : Icon(LucideIcons.send, size: 21, color: p.boardText),
          ),
        ],
      ),
    );
  }
}
