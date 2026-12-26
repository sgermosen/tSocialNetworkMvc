import 'dart:async';

import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../models/notice.dart';
import '../state/session_state.dart';
import '../theme.dart';
import '../utils/dates.dart';
import '../utils/links.dart';
import '../widgets/dialogs.dart';
import '../widgets/forms.dart';
import '../widgets/pieces.dart';
import '../widgets/remote_view.dart';

class NoticesTab extends StatefulWidget {
  const NoticesTab({super.key});

  @override
  State<NoticesTab> createState() => _NoticesTabState();
}

class _NoticesTabState extends State<NoticesTab> {
  static const _pageSize = 30;

  late final Remote<List<Notice>> _remote = Remote(_load);
  bool _hasMore = false;

  @override
  void dispose() {
    _remote.dispose();
    super.dispose();
  }

  Future<List<Notice>> _load() async {
    final page = await context.read<SessionState>().api.getNotices();
    _hasMore = page.length == _pageSize;
    return page;
  }

  Future<void> _loadMore() async {
    final items = _remote.data!;
    final page = await context.read<SessionState>().api.getNotices(before: items.last.id);
    _hasMore = page.length == _pageSize;
    _remote.put([...items, ...page]);
  }

  Future<void> _readAll() async {
    final api = context.read<SessionState>().api;
    if (await attempt(api.readNotices)) {
      _remote.put([for (final item in _remote.data!) item.asRead()]);
    }
  }

  void _open(Notice notice) {
    if (!notice.isRead) {
      _remote.put([for (final item in _remote.data!) item.id == notice.id ? item.asRead() : item]);
      unawaited(attempt(() => context.read<SessionState>().api.readNotice(notice.id)));
    }
    openAddress(context, notice.url);
  }

  @override
  Widget build(BuildContext context) {
    return ListenableBuilder(
      listenable: _remote,
      builder: (context, _) => Scaffold(
        appBar: AppBar(
          title: const Text('Avisos'),
          actions: [
            if ((_remote.data ?? []).any((n) => !n.isRead))
              IconButton(
                tooltip: 'Marcar todo como leído',
                onPressed: _readAll,
                icon: const Icon(LucideIcons.checkCheck, size: 23),
              ),
          ],
        ),
        body: RemoteView<List<Notice>>(
          remote: _remote,
          builder: (context, items) => PageBody(
            lazy: true,
            children: items.isEmpty
                ? const [
                    EmptyState(
                      icon: LucideIcons.bell,
                      title: 'No hay nada nuevo',
                      text: 'Te avisamos aquí cuando haya tareas, notas, comentarios o solicitudes para entrar a tus clases.',
                    ),
                  ]
                : [
                    SheetList(
                      children: [
                        for (final item in items) _NoticeTile(item, onTap: () => _open(item)),
                      ],
                    ),
                    if (_hasMore)
                      ActionButton(
                        'Ver avisos anteriores',
                        look: ActionLook.plain,
                        onPressed: _loadMore,
                      ),
                  ],
          ),
        ),
      ),
    );
  }
}

class _NoticeTile extends StatelessWidget {
  final Notice item;
  final VoidCallback onTap;

  const _NoticeTile(this.item, {required this.onTap});

  @override
  Widget build(BuildContext context) {
    final p = Palette.of(context);
    return Material(
      color: item.isRead ? Colors.transparent : p.tint.withValues(alpha: .5),
      child: InkWell(
        onTap: onTap,
        child: Padding(
          padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 13),
          child: Row(
            children: [
              Container(
                width: 42,
                height: 42,
                decoration: BoxDecoration(color: p.tint, shape: BoxShape.circle),
                child: Icon(item.icon, size: 21, color: p.boardText),
              ),
              const SizedBox(width: 13),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      item.message,
                      style: TextStyle(
                        height: 1.35,
                        fontWeight: item.isRead ? FontWeight.w400 : FontWeight.w700,
                      ),
                    ),
                    Text(Dates.ago(item.createdAt), style: Theme.of(context).textTheme.bodySmall),
                  ],
                ),
              ),
              if (!item.isRead) ...[
                const SizedBox(width: 10),
                Semantics(
                  label: 'Sin leer',
                  child: Container(
                    width: 11,
                    height: 11,
                    decoration: const BoxDecoration(color: Palette.pencil, shape: BoxShape.circle),
                  ),
                ),
              ],
            ],
          ),
        ),
      ),
    );
  }
}
