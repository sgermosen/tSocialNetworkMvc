import 'dart:async';

import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';

import '../theme.dart';
import '../utils/navigation.dart';

class NoticeObserver extends NavigatorObserver {
  @override
  void didPush(Route<dynamic> route, Route<dynamic>? previousRoute) {
    if (route is PageRoute) {
      NoticeToast.hide();
    }
  }
}

class NoticeToast extends StatefulWidget {
  static OverlayEntry? _current;

  final IconData icon;
  final String text;
  final VoidCallback onOpen;
  final VoidCallback onClosed;

  const NoticeToast._({
    super.key,
    required this.icon,
    required this.text,
    required this.onOpen,
    required this.onClosed,
  });

  static void show(String text, VoidCallback onOpen, {IconData icon = LucideIcons.bell}) {
    final overlay = navigatorKey.currentState?.overlay;
    if (overlay == null) {
      return;
    }
    hide();
    late final OverlayEntry entry;
    entry = OverlayEntry(
      builder: (_) => NoticeToast._(
        key: ObjectKey(entry),
        icon: icon,
        text: text,
        onOpen: onOpen,
        onClosed: () {
          if (_current == entry) {
            hide();
          }
        },
      ),
    );
    _current = entry;
    overlay.insert(entry);
  }

  static void hide() {
    _current?.remove();
    _current = null;
  }

  @override
  State<NoticeToast> createState() => _NoticeToastState();
}

class _NoticeToastState extends State<NoticeToast> with SingleTickerProviderStateMixin {
  late final AnimationController _slide = AnimationController(
    vsync: this,
    duration: const Duration(milliseconds: 220),
  );
  Timer? _timer;

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    if (_timer == null) {
      _slide.forward();
      final calm = MediaQuery.accessibleNavigationOf(context);
      _timer = Timer(Duration(seconds: calm ? 15 : 6), _close);
    }
  }

  @override
  void dispose() {
    _timer?.cancel();
    _slide.dispose();
    super.dispose();
  }

  Future<void> _close() async {
    await _slide.reverse();
    if (mounted) {
      widget.onClosed();
    }
  }

  void _open() {
    widget.onClosed();
    widget.onOpen();
  }

  @override
  Widget build(BuildContext context) {
    final dark = Theme.of(context).brightness == Brightness.dark;
    return Positioned(
      bottom: MediaQuery.viewInsetsOf(context).bottom + MediaQuery.paddingOf(context).bottom + 82,
      left: 12,
      right: 12,
      child: FadeTransition(
        opacity: _slide,
        child: SlideTransition(
          position: Tween(
            begin: const Offset(0, .35),
            end: Offset.zero,
          ).animate(CurvedAnimation(parent: _slide, curve: Curves.easeOut)),
          child: Center(
            child: ConstrainedBox(
              constraints: const BoxConstraints(maxWidth: 560),
              child: Dismissible(
                key: const ValueKey('aviso'),
                direction: DismissDirection.horizontal,
                onDismissed: (_) => widget.onClosed(),
                child: Semantics(
                  container: true,
                  liveRegion: true,
                  child: Material(
                    color: dark ? Palette.dark.well : Palette.labelInk,
                    elevation: 8,
                    borderRadius: BorderRadius.circular(12),
                    clipBehavior: Clip.antiAlias,
                    child: InkWell(
                      onTap: _open,
                      child: Padding(
                        padding: const EdgeInsets.fromLTRB(16, 6, 6, 6),
                        child: Row(
                          children: [
                            Icon(widget.icon, size: 21, color: Palette.pencil),
                            const SizedBox(width: 13),
                            Expanded(
                              child: Padding(
                                padding: const EdgeInsets.symmetric(vertical: 8),
                                child: Text(
                                  widget.text,
                                  maxLines: 3,
                                  overflow: TextOverflow.ellipsis,
                                  style: const TextStyle(
                                    color: Colors.white,
                                    height: 1.35,
                                    fontWeight: FontWeight.w600,
                                  ),
                                ),
                              ),
                            ),
                            IconButton(
                              tooltip: 'Cerrar aviso',
                              onPressed: _close,
                              icon: const Icon(LucideIcons.x, size: 20, color: Colors.white),
                            ),
                          ],
                        ),
                      ),
                    ),
                  ),
                ),
              ),
            ),
          ),
        ),
      ),
    );
  }
}
