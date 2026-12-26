import 'dart:async';

import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../models/notice.dart';
import '../state/counters_state.dart';
import '../state/phone_state.dart';
import '../state/session_state.dart';
import '../theme.dart';
import '../utils/links.dart';
import '../utils/navigation.dart';
import '../widgets/notice_toast.dart';
import '../widgets/pieces.dart';
import 'account_tab.dart';
import 'attempt_screen.dart';
import 'chat_screen.dart';
import 'chats_tab.dart';
import 'classes_tab.dart';
import 'join_screen.dart';
import 'live_screen.dart';
import 'notices_tab.dart';
import 'today_tab.dart';

class ShellScreen extends StatefulWidget {
  const ShellScreen({super.key});

  @override
  State<ShellScreen> createState() => _ShellScreenState();
}

class _ShellScreenState extends State<ShellScreen> with WidgetsBindingObserver {
  final List<StreamSubscription<Object?>> _subscriptions = [];
  final Set<int> _opened = {0};
  late final PhoneState _phone = context.read<PhoneState>();
  int _index = 0;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addObserver(this);
    final session = context.read<SessionState>();
    _subscriptions.addAll([
      session.live.notices.listen(_announce),
      session.live.messages.listen((message) {
        final reading = ChatScreen.openId == message.conversationId;
        if (!message.isMine && !message.quiet && !reading) {
          _notify(
            '${message.senderName ?? 'Mensaje nuevo'}: ${message.body?.isNotEmpty == true ? message.body : 'te envió un archivo'}',
            () => navigatorKey.currentState?.push(
              MaterialPageRoute<void>(builder: (_) => ChatScreen(id: message.conversationId)),
            ),
            icon: LucideIcons.messageCircle,
          );
        }
      }),
    ]);

    _phone.addListener(_openFromPhone);
    WidgetsBinding.instance.addPostFrameCallback((_) {
      final joined = session.takeJoined();
      if (joined != null && mounted) {
        finishJoin(context, joined);
      }
      _openFromPhone();
    });
  }

  @override
  void dispose() {
    NoticeToast.hide();
    _phone.removeListener(_openFromPhone);
    WidgetsBinding.instance.removeObserver(this);
    for (final subscription in _subscriptions) {
      subscription.cancel();
    }
    super.dispose();
  }

  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    final session = context.read<SessionState>();
    if (state == AppLifecycleState.resumed) {
      unawaited(session.live.start());
      context.read<CountersState>().refreshSoon();
      unawaited(_phone.refresh());
    }
  }

  void _openFromPhone() {
    final url = _phone.takeOpened();
    if (url == null) {
      return;
    }

    final tab = ['/', '/clases', '/mensajes', '/avisos', '/cuenta'].indexOf(url);
    if (tab < 0) {
      openAddress(navigatorKey.currentContext!, url);
      return;
    }

    navigatorKey.currentState?.popUntil((route) => route.isFirst);
    _go(tab);
  }

  void _announce(Notice notice) {
    if (!notice.quiet) {
      _notify(
        notice.message,
        () => openAddress(navigatorKey.currentContext!, notice.url),
        icon: notice.icon,
      );
    }
  }

  void _notify(String text, VoidCallback open, {required IconData icon}) {
    if (LiveScreen.openId == null && !AttemptScreen.answering) {
      NoticeToast.show(text, open, icon: icon);
    }
  }

  void _go(int index) => setState(() {
    _index = index;
    _opened.add(index);
  });

  @override
  Widget build(BuildContext context) {
    final counters = context.watch<CountersState>().value;
    final tabs = [
      TodayTab(onSeeClasses: () => _go(1)),
      const ClassesTab(),
      const ChatsTab(),
      const NoticesTab(),
      const AccountTab(),
    ];

    return PopScope(
      canPop: _index == 0,
      onPopInvokedWithResult: (popped, _) {
        if (!popped) {
          _go(0);
        }
      },
      child: Scaffold(
        body: IndexedStack(
          index: _index,
          children: [
            for (var i = 0; i < tabs.length; i++)
              TabScope(
                active: i == _index,
                child: _opened.contains(i) ? tabs[i] : const SizedBox.shrink(),
              ),
          ],
        ),
        bottomNavigationBar: _BottomBar(
          index: _index,
          onSelect: _go,
          messages: counters.messages,
          notices: counters.notifications,
        ),
      ),
    );
  }
}

class _BottomBar extends StatelessWidget {
  final int index;
  final ValueChanged<int> onSelect;
  final int messages;
  final int notices;

  const _BottomBar({
    required this.index,
    required this.onSelect,
    required this.messages,
    required this.notices,
  });

  @override
  Widget build(BuildContext context) {
    final p = Palette.of(context);
    final items = [
      (LucideIcons.house, 'Hoy', 0),
      (LucideIcons.notebookText, 'Clases', 0),
      (LucideIcons.messageCircle, 'Mensajes', messages),
      (LucideIcons.bell, 'Avisos', notices),
      (LucideIcons.userRound, 'Tú', 0),
    ];

    return Material(
      color: p.sheet,
      shape: Border(top: BorderSide(color: p.line)),
      child: SafeArea(
        top: false,
        child: MediaQuery.withClampedTextScaling(
          maxScaleFactor: 1.3,
          child: Row(
            children: [
              for (var i = 0; i < items.length; i++)
                Expanded(
                  child: Semantics(
                    selected: i == index,
                    button: true,
                    label: items[i].$3 > 0
                        ? '${items[i].$2}, ${items[i].$3} sin leer'
                        : items[i].$2,
                    excludeSemantics: true,
                    child: InkWell(
                      onTap: () => onSelect(i),
                      child: Column(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          Container(
                            width: 34,
                            height: 4,
                            decoration: BoxDecoration(
                              color: i == index ? Palette.pencil : Colors.transparent,
                              borderRadius: const BorderRadius.vertical(bottom: Radius.circular(3)),
                            ),
                          ),
                          const SizedBox(height: 7),
                          Stack(
                            clipBehavior: Clip.none,
                            children: [
                              Icon(
                                items[i].$1,
                                size: 24,
                                color: i == index ? p.boardText : p.inkSoft,
                              ),
                              if (items[i].$3 > 0)
                                Positioned(left: 13, top: -7, child: CountBadge(items[i].$3)),
                            ],
                          ),
                          const SizedBox(height: 3),
                          FittedBox(
                            fit: BoxFit.scaleDown,
                            child: Text(
                              items[i].$2,
                              maxLines: 1,
                              style: TextStyle(
                                fontSize: 13,
                                height: 1.3,
                                fontWeight: i == index ? FontWeight.w700 : FontWeight.w600,
                                color: i == index ? p.boardText : p.inkSoft,
                              ),
                            ),
                          ),
                          const SizedBox(height: 7),
                        ],
                      ),
                    ),
                  ),
                ),
            ],
          ),
        ),
      ),
    );
  }
}
