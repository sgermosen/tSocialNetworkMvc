import 'dart:async';

import 'package:flutter/services.dart';
import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../models/chat.dart';
import '../models/person.dart';
import '../state/session_state.dart';
import '../theme.dart';
import '../utils/dates.dart';
import '../utils/navigation.dart';
import '../widgets/attachments.dart';
import '../widgets/avatar.dart';
import '../widgets/dialogs.dart';
import '../widgets/linked_text.dart';
import '../widgets/pieces.dart';
import '../widgets/remote_view.dart';
import '../widgets/report_sheet.dart';
import 'person_screen.dart';

Future<void> openChatWith(BuildContext context, String userId) async {
  final api = context.read<SessionState>().api;
  await attempt(() async {
    final id = await api.openChat(userId);
    if (context.mounted) {
      await openScreen<void>(context, ChatScreen(id: id));
    }
  });
}

class ChatScreen extends StatefulWidget {
  static int? openId;

  final int id;
  final Person? person;

  const ChatScreen({super.key, required this.id, this.person});

  @override
  State<ChatScreen> createState() => _ChatScreenState();
}

class _ChatScreenState extends State<ChatScreen> with WidgetsBindingObserver {
  late final SessionState _session = context.read<SessionState>();
  late final Remote<Chat> _remote = Remote(_load);
  final List<StreamSubscription<Object?>> _subscriptions = [];
  final _text = TextEditingController();
  final _files = PickedFiles();
  List<Message> _messages = [];
  bool _hasMore = false;
  bool _sending = false;
  bool _loadingOlder = false;

  @override
  void initState() {
    super.initState();
    ChatScreen.openId = widget.id;
    WidgetsBinding.instance.addObserver(this);
    _subscriptions.addAll([
      _session.live.messages.where((m) => m.conversationId == widget.id).listen(_receive),
      _session.live.reads.where((id) => id == widget.id).listen((_) => _markRead()),
      _session.live.deletedMessages.listen(_markDeleted),
    ]);
  }

  @override
  void dispose() {
    if (ChatScreen.openId == widget.id) {
      ChatScreen.openId = null;
    }
    WidgetsBinding.instance.removeObserver(this);
    for (final subscription in _subscriptions) {
      subscription.cancel();
    }
    _remote.dispose();
    _text.dispose();
    _files.dispose();
    super.dispose();
  }

  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    if (state == AppLifecycleState.resumed) {
      ChatScreen.openId = widget.id;
      _remote.load();
    } else if (state == AppLifecycleState.paused) {
      ChatScreen.openId = null;
    }
  }

  Future<Chat> _load() async {
    final chat = await _session.api.getChat(widget.id);
    final recent = chat.messages;
    final older = recent.isEmpty
        ? <Message>[]
        : _messages.where((m) => m.id < recent.first.id).toList();
    if (older.isEmpty) {
      _hasMore = chat.hasMore;
    }
    _messages = [...older, ...recent];
    return chat;
  }

  Future<void> _loadOlder() async {
    if (_loadingOlder || !_hasMore || _messages.isEmpty) {
      return;
    }
    _loadingOlder = true;
    await attempt(() async {
      final page = await _session.api.getChat(widget.id, before: _messages.first.id);
      if (mounted) {
        setState(() {
          _messages = [...page.messages, ..._messages];
          _hasMore = page.hasMore;
        });
      }
    });
    _loadingOlder = false;
  }

  void _receive(Message message) {
    if (!mounted || _messages.any((m) => m.id == message.id)) {
      return;
    }
    setState(() => _messages = [..._messages, message]);
    if (!message.isMine && ChatScreen.openId == widget.id) {
      unawaited(attempt(() => _session.api.readChat(widget.id)));
    }
  }

  void _markRead() {
    if (mounted) {
      setState(
        () => _messages = [
          for (final message in _messages) message.isMine ? message.asRead() : message,
        ],
      );
    }
  }

  void _markDeleted(int id) {
    if (mounted && _messages.any((m) => m.id == id)) {
      setState(
        () => _messages = [
          for (final message in _messages) message.id == id ? message.asDeleted() : message,
        ],
      );
    }
  }

  Future<void> _send() async {
    final body = _text.text.trim();
    if (_sending || (body.isEmpty && _files.isEmpty)) {
      return;
    }
    setState(() => _sending = true);
    await attempt(() async {
      final message = await _session.api.sendMessage(widget.id, body, [..._files.added]);
      _text.clear();
      _files.clear();
      _receive(message);
    });
    if (mounted) {
      setState(() => _sending = false);
    }
  }

  Future<void> _delete(Message message) async {
    final sure = await confirm(
      context,
      title: '¿Borrar este mensaje?',
      detail: 'Se borra también para la otra persona.',
      yes: 'Borrar',
    );
    if (sure && await attempt(() => _session.api.deleteMessage(message.id))) {
      _markDeleted(message.id);
    }
  }

  Future<void> _block(Person person) async {
    if (await confirmBlock(context, person)) {
      await _remote.load();
    }
  }

  void _options(Message message) {
    final p = Palette.of(context);
    showModalBottomSheet<void>(
      context: context,
      builder: (sheet) => SafeArea(
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            if (message.body?.isNotEmpty == true)
              ListTile(
                leading: const Icon(LucideIcons.copy),
                title: const Text('Copiar'),
                onTap: () {
                  Navigator.pop(sheet);
                  Clipboard.setData(ClipboardData(text: message.body!));
                },
              ),
            ListTile(
              iconColor: p.pen,
              textColor: p.pen,
              leading: Icon(message.isMine ? LucideIcons.trash2 : LucideIcons.flag),
              title: Text(message.isMine ? 'Borrar para todos' : 'Denunciar'),
              onTap: () {
                Navigator.pop(sheet);
                if (message.isMine) {
                  _delete(message);
                } else {
                  openReport(context, ReportTarget.message, '${message.id}');
                }
              },
            ),
            const SizedBox(height: 12),
          ],
        ),
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    return ListenableBuilder(
      listenable: _remote,
      builder: (context, _) {
        final chat = _remote.data;
        final person = chat?.person ?? widget.person;
        return Scaffold(
          appBar: AppBar(
            toolbarHeight: chat?.officeHours == null ? null : 68,
            titleSpacing: 0,
            title: person == null ? null : _title(person, chat?.officeHours),
            actions: [
              if (chat != null)
                MoreButton(
                  icon: Icons.more_vert,
                  color: Colors.white,
                  actions: [
                    MenuAction(
                      LucideIcons.userRound,
                      'Ver perfil',
                      () => openScreen<void>(context, PersonScreen(id: chat.person.id)),
                    ),
                    MenuAction(
                      LucideIcons.flag,
                      'Denunciar',
                      () => openReport(context, ReportTarget.user, chat.person.id),
                      danger: true,
                    ),
                    if (!chat.isBlocked)
                      MenuAction(
                        LucideIcons.ban,
                        'Bloquear',
                        () => _block(chat.person),
                        danger: true,
                      ),
                  ],
                ),
            ],
          ),
          body: RemoteView<Chat>(
            remote: _remote,
            live: false,
            refreshable: false,
            builder: (context, chat) => Column(
              children: [
                Expanded(child: _list(context, chat)),
                if (!chat.canWrite)
                  _Strip(
                    icon: LucideIcons.lock,
                    text: chat.isBlocked
                        ? 'Bloqueaste a esta persona.'
                        : 'Ya no comparten una clase, así que no pueden escribirse.',
                  )
                else ...[
                  if (chat.opensAt != null)
                    _Strip(
                      icon: LucideIcons.moon,
                      text:
                          'Fuera de su horario de atención. Le avisamos ${Dates.opening(chat.opensAt!)}, pero puedes escribir ya.',
                    ),
                  _composer(context),
                ],
              ],
            ),
          ),
        );
      },
    );
  }

  Widget _title(Person person, String? officeHours) => InkWell(
    onTap: () => openScreen<void>(context, PersonScreen(id: person.id)),
    child: Row(
      children: [
        Avatar(person, size: 38),
        const SizedBox(width: 10, height: 48),
        Expanded(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(
                person.name,
                maxLines: 1,
                overflow: TextOverflow.ellipsis,
                style: const TextStyle(fontSize: 18, height: 1.2),
              ),
              if (officeHours != null)
                Text(
                  'Atiende $officeHours',
                  maxLines: 2,
                  overflow: TextOverflow.ellipsis,
                  style: const TextStyle(
                    fontFamily: 'Atkinson',
                    fontWeight: FontWeight.w400,
                    fontSize: 14,
                    height: 1.2,
                    color: Palette.chalk,
                  ),
                ),
            ],
          ),
        ),
      ],
    ),
  );

  Widget _list(BuildContext context, Chat chat) {
    if (_messages.isEmpty) {
      return PageBody(
        children: [
          EmptyState(
            icon: LucideIcons.messageCircle,
            text: 'Escribe el primer mensaje. ${chat.person.name} no verá tu número ni tu correo.',
          ),
        ],
      );
    }
    return NotificationListener<ScrollNotification>(
      onNotification: (scroll) {
        if (scroll.metrics.extentAfter < 300) {
          _loadOlder();
        }
        return false;
      },
      child: ListView.builder(
        reverse: true,
        keyboardDismissBehavior: ScrollViewKeyboardDismissBehavior.onDrag,
        padding: const EdgeInsets.fromLTRB(12, 14, 12, 10),
        itemCount: _messages.length + (_hasMore ? 1 : 0),
        itemBuilder: (context, index) {
          if (index == _messages.length) {
            return const Padding(
              padding: EdgeInsets.all(16),
              child: Center(child: CircularProgressIndicator()),
            );
          }
          final position = _messages.length - 1 - index;
          final message = _messages[position];
          final previous = position > 0 ? _messages[position - 1] : null;
          final newDay = previous == null || !DateUtils.isSameDay(previous.sentAt, message.sentAt);
          return Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              if (newDay)
                Padding(
                  padding: const EdgeInsets.symmetric(vertical: 12),
                  child: Text(
                    Dates.day(message.sentAt),
                    textAlign: TextAlign.center,
                    style: Theme.of(context).textTheme.bodySmall!
                        .copyWith(fontWeight: FontWeight.w700),
                  ),
                ),
              _Bubble(message, onOptions: () => _options(message)),
            ],
          );
        },
      ),
    );
  }

  Widget _composer(BuildContext context) {
    final p = Palette.of(context);
    return Material(
      color: p.sheet,
      shape: Border(top: BorderSide(color: p.line)),
      child: SafeArea(
        top: false,
        child: Padding(
          padding: const EdgeInsets.fromLTRB(4, 8, 6, 8),
          child: Column(
            children: [
              ListenableBuilder(
                listenable: _files,
                builder: (_, _) => Padding(
                  padding: const EdgeInsets.symmetric(horizontal: 8),
                  child: PickedList(files: _files),
                ),
              ),
              Row(
                crossAxisAlignment: CrossAxisAlignment.end,
                children: [
                  IconButton(
                    tooltip: 'Adjuntar',
                    onPressed: _sending ? null : () async => _files.add(await pickFiles(context)),
                    icon: Icon(LucideIcons.paperclip, size: 22, color: p.inkSoft),
                  ),
                  Expanded(
                    child: Semantics(
                      label: 'Mensaje',
                      child: TextField(
                        controller: _text,
                        minLines: 1,
                        maxLines: 6,
                        maxLength: 4000,
                        textCapitalization: TextCapitalization.sentences,
                        decoration: const InputDecoration(
                          hintText: 'Escribe un mensaje',
                          counterText: '',
                          contentPadding: EdgeInsets.symmetric(horizontal: 14, vertical: 11),
                        ),
                      ),
                    ),
                  ),
                  const SizedBox(width: 6),
                  IconButton.filled(
                    tooltip: 'Enviar',
                    onPressed: _sending ? null : _send,
                    icon: _sending
                        ? const SizedBox(
                            width: 20,
                            height: 20,
                            child: CircularProgressIndicator(strokeWidth: 2.4),
                          )
                        : const Icon(LucideIcons.send, size: 21),
                  ),
                ],
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _Strip extends StatelessWidget {
  final IconData icon;
  final String text;

  const _Strip({required this.icon, required this.text});

  @override
  Widget build(BuildContext context) => SafeArea(
    top: false,
    bottom: false,
    child: Padding(
      padding: const EdgeInsets.fromLTRB(10, 4, 10, 8),
      child: NoticeBox.text(text, icon: icon),
    ),
  );
}

class _Bubble extends StatelessWidget {
  final Message message;
  final VoidCallback onOptions;

  const _Bubble(this.message, {required this.onOptions});

  @override
  Widget build(BuildContext context) {
    final p = Palette.of(context);
    final mine = message.isMine;
    final body = message.body ?? '';
    return Align(
      alignment: mine ? Alignment.centerRight : Alignment.centerLeft,
      child: ConstrainedBox(
        constraints: BoxConstraints(
          maxWidth: (MediaQuery.sizeOf(context).width * .8).clamp(0, 520),
        ),
        child: Padding(
          padding: const EdgeInsets.symmetric(vertical: 3),
          child: Material(
            color: mine ? p.tint : p.sheet,
            shape: RoundedRectangleBorder(
              borderRadius: BorderRadius.only(
                topLeft: const Radius.circular(12),
                topRight: const Radius.circular(12),
                bottomLeft: Radius.circular(mine ? 12 : 3),
                bottomRight: Radius.circular(mine ? 3 : 12),
              ),
              side: mine ? BorderSide.none : BorderSide(color: p.line),
            ),
            clipBehavior: Clip.antiAlias,
            child: InkWell(
              onLongPress: message.deleted ? null : onOptions,
              child: Padding(
                padding: const EdgeInsets.fromLTRB(13, 9, 13, 7),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    if (message.deleted)
                      Text(
                        'Mensaje eliminado',
                        style: TextStyle(color: p.inkSoft, fontStyle: FontStyle.italic),
                      )
                    else ...[
                      if (body.isNotEmpty) LinkedText(body),
                      if (message.attachments.isNotEmpty)
                        Padding(
                          padding: EdgeInsets.only(top: body.isEmpty ? 0 : 8),
                          child: AttachmentList(message.attachments),
                        ),
                    ],
                    const SizedBox(height: 3),
                    Row(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        Text(
                          Dates.time(message.sentAt),
                          style: TextStyle(fontSize: 13, height: 1.2, color: p.inkSoft),
                        ),
                        if (mine && !message.deleted) ...[
                          const SizedBox(width: 5),
                          Icon(
                            message.readAt == null ? LucideIcons.check : LucideIcons.checkCheck,
                            size: 16,
                            color: message.readAt == null ? p.inkSoft : p.boardText,
                            semanticLabel: message.readAt == null ? 'Enviado' : 'Leído',
                          ),
                        ],
                      ],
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
