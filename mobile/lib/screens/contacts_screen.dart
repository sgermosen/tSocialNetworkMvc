import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../models/chat.dart';
import '../state/session_state.dart';
import '../utils/words.dart';
import '../widgets/dialogs.dart';
import '../widgets/lines.dart';
import '../widgets/pieces.dart';
import '../widgets/remote_view.dart';
import 'chat_screen.dart';

class ContactsScreen extends StatefulWidget {
  const ContactsScreen({super.key});

  @override
  State<ContactsScreen> createState() => _ContactsScreenState();
}

class _ContactsScreenState extends State<ContactsScreen> {
  late final Remote<List<Contact>> _remote = Remote(
    () => context.read<SessionState>().api.getContacts(),
  );
  String _filter = '';

  @override
  void dispose() {
    _remote.dispose();
    super.dispose();
  }

  Future<void> _open(Contact contact) async {
    final api = context.read<SessionState>().api;
    final navigator = Navigator.of(context);
    await attempt(() async {
      final id = await api.openChat(contact.person.id);
      await navigator.pushReplacement(
        MaterialPageRoute<void>(
          builder: (_) => ChatScreen(id: id, person: contact.person),
        ),
      );
    });
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('¿A quién le escribes?')),
      body: RemoteView<List<Contact>>(
        remote: _remote,
        builder: (context, items) {
          final found = items
              .where((c) => Words.contains('${c.person.name} ${c.classes}', _filter))
              .toList();
          return PageBody(
            lazy: true,
            children: [
              if (items.isEmpty)
                const EmptyState(
                  icon: LucideIcons.usersRound,
                  title: 'No hay nadie todavía',
                  text: 'Aquí aparecen las personas con las que compartes una clase.',
                )
              else ...[
                Semantics(
                  label: 'Buscar por nombre o clase',
                  child: TextField(
                    onChanged: (text) => setState(() => _filter = text),
                    textInputAction: TextInputAction.search,
                    decoration: const InputDecoration(
                      hintText: 'Buscar por nombre o clase',
                      prefixIcon: Icon(LucideIcons.search, size: 21),
                    ),
                  ),
                ),
                if (found.isEmpty)
                  const Text(
                    'No hay nadie con ese nombre en tus clases.',
                    textAlign: TextAlign.center,
                  )
                else
                  SheetList(
                    children: [
                      for (final contact in found)
                        PersonLine(
                          contact.person,
                          detail:
                              '${contact.role.isStaff ? 'Docente' : 'Estudiante'} · ${contact.classes}',
                          onTap: () => _open(contact),
                          trailing: const Padding(
                            padding: EdgeInsets.only(right: 6),
                            child: Icon(LucideIcons.chevronRight, size: 20),
                          ),
                        ),
                    ],
                  ),
              ],
            ],
          );
        },
      ),
    );
  }
}
