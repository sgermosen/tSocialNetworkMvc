import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../models/post.dart';
import '../screens/post_form_screen.dart';
import '../state/session_state.dart';
import '../theme.dart';
import '../utils/navigation.dart';
import 'avatar.dart';
import 'forms.dart';
import 'pieces.dart';
import 'post_card.dart';
import 'remote_view.dart';

class PostFeed extends StatefulWidget {
  static const int pageSize = 15;

  final int? classId;
  final bool isStaff;
  final bool canPost;
  final String invitation;
  final Widget empty;
  final List<Widget> top;
  final List<Widget> bottom;

  const PostFeed({
    super.key,
    this.classId,
    this.isStaff = false,
    required this.canPost,
    required this.invitation,
    required this.empty,
    this.top = const [],
    this.bottom = const [],
  });

  @override
  State<PostFeed> createState() => _PostFeedState();
}

class _PostFeedState extends State<PostFeed> {
  final _scroll = ScrollController();
  late final Remote<List<Post>> _remote = Remote(_load);
  bool _hasMore = false;

  @override
  void dispose() {
    _remote.dispose();
    _scroll.dispose();
    super.dispose();
  }

  Future<List<Post>> _load() async {
    final page = await context.read<SessionState>().api.getPosts(widget.classId);
    final recent = page.where((p) => !p.pinned).toList();
    if (recent.length < PostFeed.pageSize) {
      _hasMore = false;
      return page;
    }

    final older = (_remote.data ?? []).where((p) => !p.pinned && p.id < recent.last.id);
    if (older.isEmpty) {
      _hasMore = true;
    }
    return [...page, ...older];
  }

  Future<void> _loadMore() async {
    final posts = _remote.data!;
    final last = posts.lastWhere((p) => !p.pinned);
    final page = await context.read<SessionState>().api.getPosts(widget.classId, before: last.id);
    _hasMore = page.length == PostFeed.pageSize;
    _remote.put([...posts, ...page]);
  }

  Future<void> _write() async {
    final post = await openScreen<Post>(
      context,
      PostFormScreen(classId: widget.classId, isStaff: widget.isStaff),
    );
    if (post == null) {
      return;
    }
    final posts = _remote.data ?? [];
    if (!posts.any((p) => p.id == post.id)) {
      final position = posts.where((p) => p.pinned).length;
      _remote.put([...posts.take(position), post, ...posts.skip(position)]);
    }
  }

  @override
  Widget build(BuildContext context) {
    return RemoteView<List<Post>>(
      remote: _remote,
      builder: (context, posts) => PageBody(
        lazy: true,
        controller: _scroll,
        children: [
          ...widget.top,
          if (widget.canPost) _Invitation(text: widget.invitation, onTap: _write),
          if (posts.isEmpty) widget.empty,
          for (final post in posts)
            PostCard(
              post,
              key: ValueKey(post.id),
              onDeleted: () => _remote.put(posts.where((p) => p.id != post.id).toList()),
              onPinned: _remote.load,
            ),
          if (_hasMore)
            ActionButton(
              'Ver publicaciones anteriores',
              look: ActionLook.plain,
              onPressed: _loadMore,
            ),
          ...widget.bottom,
        ],
      ),
    );
  }
}

class _Invitation extends StatelessWidget {
  final String text;
  final VoidCallback onTap;

  const _Invitation({required this.text, required this.onTap});

  @override
  Widget build(BuildContext context) {
    final p = Palette.of(context);
    return Material(
      color: p.sheet,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(12),
        side: BorderSide(color: p.lineStrong),
      ),
      clipBehavior: Clip.antiAlias,
      child: InkWell(
        onTap: onTap,
        child: Padding(
          padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 12),
          child: Row(
            children: [
              Avatar(context.watch<SessionState>().me.person, size: 38),
              const SizedBox(width: 12),
              Expanded(
                child: Text(text, style: TextStyle(color: p.inkSoft)),
              ),
              Icon(LucideIcons.squarePen, size: 22, color: p.boardText),
            ],
          ),
        ),
      ),
    );
  }
}
