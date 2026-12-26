import 'dart:async';

import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../models/chat.dart';
import '../state/session_state.dart';
import '../theme.dart';
import '../utils/dates.dart';
import '../utils/navigation.dart';
import '../widgets/avatar.dart';
import '../widgets/pieces.dart';
import '../widgets/remote_view.dart';
import 'chat_screen.dart';
import 'contacts_screen.dart';

class ChatsTab extends StatefulWidget {
  const ChatsTab({super.key});

  @override
  State<ChatsTab> createState() => _ChatsTabState();
}

class _ChatsTabState extends State<ChatsTab> {
  late final Remote<List<Conversation>> _remote = Remote(
    () => context.read<SessionState>().api.getConversations(),
  );
  late final StreamSubscription<Message> _messages;

  @override
  void initState() {
    super.initState();
    _messages = context.read<SessionState>().live.messages.listen((_) => _remote.load());
  }

  @override
  void dispose() {
    _messages.cancel();
    _remote.dispose();
    super.dispose();
  }

  void _write() => openScreen<void>(context, const ContactsScreen());

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Mensajes'),
        actions: [
          IconButton(
            tooltip: 'Escribir un mensaje',
            onPressed: _write,
            icon: const Icon(LucideIcons.squarePen, size: 22),
          ),
        ],
      ),
      body: RemoteView<List<Conversation>>(
        remote: _remote,
        builder: (context, items) => PageBody(
          lazy: true,
          children: items.isEmpty
              ? [
                  EmptyState(
                    icon: LucideIcons.messageCircle,
                    title: 'Aún no hay conversaciones',
                    text: 'Escríbele a tu docente o a tus estudiantes sin compartir tu número.',
                    actions: [
                      FilledButton(onPressed: _write, child: const Text('Escribir a alguien')),
                    ],
                  ),
                ]
              : [
                  SheetList(children: [for (final item in items) _ConversationTile(item)]),
                ],
        ),
      ),
    );
  }
}

class _ConversationTile extends StatelessWidget {
  final Conversation item;

  const _ConversationTile(this.item);

  @override
  Widget build(BuildContext context) {
    final p = Palette.of(context);
    final unread = item.unread > 0;
    return InkWell(
      onTap: () => openScreen<void>(context, ChatScreen(id: item.id, person: item.person)),
      child: Padding(
        padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 12),
        child: Row(
          children: [
            Avatar(item.person, size: 46),
            const SizedBox(width: 12),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Row(
                    children: [
                      Expanded(
                        child: Text(
                          item.person.name,
                          maxLines: 1,
                          overflow: TextOverflow.ellipsis,
                          style: const TextStyle(fontWeight: FontWeight.w700),
                        ),
                      ),
                      const SizedBox(width: 8),
                      Text(
                        Dates.ago(item.lastMessageAt),
                        style: Theme.of(context).textTheme.bodySmall,
                      ),
                    ],
                  ),
                  const SizedBox(height: 2),
                  Row(
                    children: [
                      Expanded(
                        child: Text(
                          '${item.lastIsMine ? 'Tú: ' : ''}${item.lastMessage}',
                          maxLines: 1,
                          overflow: TextOverflow.ellipsis,
                          style: TextStyle(
                            color: unread ? p.ink : p.inkSoft,
                            fontWeight: unread ? FontWeight.w700 : FontWeight.w400,
                          ),
                        ),
                      ),
                      if (unread) ...[
                        const SizedBox(width: 8),
                        Semantics(
                          label: '${item.unread} sin leer',
                          excludeSemantics: true,
                          child: CountBadge(item.unread),
                        ),
                      ],
                    ],
                  ),
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }
}
