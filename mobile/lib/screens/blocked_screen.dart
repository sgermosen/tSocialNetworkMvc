import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../models/person.dart';
import '../state/session_state.dart';
import '../utils/navigation.dart';
import '../widgets/forms.dart';
import '../widgets/lines.dart';
import '../widgets/pieces.dart';

class BlockedScreen extends StatelessWidget {
  const BlockedScreen({super.key});

  Future<void> _unblock(SessionState session, Person person) async {
    await session.api.unblock(person.id);
    await session.updateAccount(await session.api.getAccount());
    showMessage('Desbloqueaste a ${person.name}.');
  }

  @override
  Widget build(BuildContext context) {
    final session = context.watch<SessionState>();
    final blocked = session.account?.blocked ?? [];
    return Scaffold(
      appBar: AppBar(title: const Text('Personas bloqueadas')),
      body: PageBody(
        children: [
          if (blocked.isEmpty)
            const EmptyState(icon: LucideIcons.userCheck, text: 'No tienes a nadie bloqueado.')
          else
            SheetList(
              children: [
                for (final person in blocked)
                  PersonLine(
                    person,
                    trailing: ActionButton(
                      'Desbloquear',
                      look: ActionLook.plain,
                      onPressed: () => _unblock(session, person),
                    ),
                  ),
              ],
            ),
        ],
      ),
    );
  }
}
