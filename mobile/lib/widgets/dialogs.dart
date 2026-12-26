import 'package:material_ui/material_ui.dart';

import '../services/api_client.dart';
import '../theme.dart';
import '../utils/navigation.dart';

Future<bool> confirm(
  BuildContext context, {
  required String title,
  String? detail,
  required String yes,
  String no = 'Cancelar',
  bool danger = true,
}) async {
  final p = Palette.of(context);
  final answer = await showDialog<bool>(
    context: context,
    builder: (context) => AlertDialog(
      title: Text(title),
      content: detail == null ? null : Text(detail),
      actionsOverflowButtonSpacing: 4,
      actions: [
        TextButton(onPressed: () => Navigator.pop(context, false), child: Text(no)),
        FilledButton(
          onPressed: () => Navigator.pop(context, true),
          style: danger
              ? FilledButton.styleFrom(
                  backgroundColor: p.pen,
                  foregroundColor: Theme.of(context).brightness == Brightness.dark
                      ? p.boardDeep
                      : Colors.white,
                )
              : null,
          child: Text(yes),
        ),
      ],
    ),
  );
  return answer ?? false;
}

Future<bool> attempt(Future<void> Function() action, {String? done}) async {
  try {
    await action();
    if (done != null) {
      showMessage(done);
    }
    return true;
  } on ApiException catch (error) {
    showMessage(error.message, bad: true);
    return false;
  }
}

class MenuAction {
  final IconData icon;
  final String text;
  final bool danger;
  final VoidCallback onTap;

  const MenuAction(this.icon, this.text, this.onTap, {this.danger = false});
}

class MoreButton extends StatelessWidget {
  final String tooltip;
  final IconData icon;
  final Color? color;
  final List<MenuAction> actions;

  const MoreButton({
    super.key,
    this.tooltip = 'Más opciones',
    this.icon = Icons.more_horiz,
    this.color,
    required this.actions,
  });

  @override
  Widget build(BuildContext context) {
    final p = Palette.of(context);
    if (actions.isEmpty) {
      return const SizedBox.shrink();
    }
    return PopupMenuButton<MenuAction>(
      tooltip: tooltip,
      icon: Icon(icon, color: color ?? p.inkSoft),
      onSelected: (action) => action.onTap(),
      itemBuilder: (_) => [
        for (final action in actions)
          PopupMenuItem(
            value: action,
            child: Row(
              children: [
                Icon(action.icon, size: 20, color: action.danger ? p.pen : p.inkSoft),
                const SizedBox(width: 12),
                Flexible(
                  child: Text(action.text, style: TextStyle(color: action.danger ? p.pen : p.ink)),
                ),
              ],
            ),
          ),
      ],
    );
  }
}
