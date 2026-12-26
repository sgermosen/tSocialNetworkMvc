import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../models/chat.dart';
import '../models/person.dart';
import '../state/session_state.dart';
import '../utils/navigation.dart';
import '../widgets/avatar.dart';
import '../widgets/cover.dart';
import '../widgets/dialogs.dart';
import '../widgets/forms.dart';
import '../widgets/linked_text.dart';
import '../widgets/pieces.dart';
import '../widgets/remote_view.dart';
import '../widgets/report_sheet.dart';
import 'chat_screen.dart';
import 'class_screen.dart';
import 'profile_form_screen.dart';

Future<bool> confirmBlock(BuildContext context, Person person) async {
  final api = context.read<SessionState>().api;
  final sure = await confirm(
    context,
    title: '¿Bloquear a ${person.name}?',
    detail: 'No podrá escribirte ni verá tus publicaciones en la comunidad.',
    yes: 'Bloquear',
  );
  return sure && await attempt(() => api.block(person.id), done: 'Bloqueaste a ${person.name}.');
}

class PersonScreen extends StatefulWidget {
  final String id;

  const PersonScreen({super.key, required this.id});

  @override
  State<PersonScreen> createState() => _PersonScreenState();
}

class _PersonScreenState extends State<PersonScreen> {
  late final Remote<Profile> _remote = Remote(
    () => context.read<SessionState>().api.getProfile(widget.id),
  );

  @override
  void dispose() {
    _remote.dispose();
    super.dispose();
  }

  Future<void> _block(Person person) async {
    if (await confirmBlock(context, person)) {
      await _remote.load();
    }
  }

  Future<void> _unblock(Person person) async {
    await context.read<SessionState>().api.unblock(person.id);
    showMessage('Desbloqueaste a ${person.name}.');
    await _remote.load();
  }

  @override
  Widget build(BuildContext context) {
    return ListenableBuilder(
      listenable: _remote,
      builder: (context, _) {
        final item = _remote.data;
        return Scaffold(
          appBar: AppBar(
            title: const Text('Perfil'),
            actions: [
              if (item != null && !item.isMe)
                MoreButton(
                  icon: Icons.more_vert,
                  color: Colors.white,
                  actions: [
                    MenuAction(
                      LucideIcons.flag,
                      'Denunciar',
                      () => openReport(context, ReportTarget.user, item.person.id),
                      danger: true,
                    ),
                    if (!item.isBlocked)
                      MenuAction(
                        LucideIcons.ban,
                        'Bloquear',
                        () => _block(item.person),
                        danger: true,
                      ),
                  ],
                ),
            ],
          ),
          body: RemoteView<Profile>(
            remote: _remote,
            builder: (context, item) => PageBody(
              spacing: 22,
              children: [
                _card(context, item),
                if (item.sharedClasses.isNotEmpty)
                  Column(
                    children: [
                      SectionTitle(item.isMe ? 'Tus clases' : 'Clases en común'),
                      Shelf(
                        children: [
                          for (final group in item.sharedClasses)
                            NotebookCover.of(
                              group,
                              onTap: () => openScreen<void>(context, ClassScreen(id: group.id)),
                            ),
                        ],
                      ),
                    ],
                  ),
              ],
            ),
          ),
        );
      },
    );
  }

  Widget _card(BuildContext context, Profile item) {
    final nickName = item.nickName ?? '';
    final bio = item.bio ?? '';
    return Sheet(
      padding: const EdgeInsets.symmetric(horizontal: 18, vertical: 24),
      child: Column(
        children: [
          Avatar(item.person, size: 92),
          const SizedBox(height: 14),
          Text(
            item.person.name,
            textAlign: TextAlign.center,
            style: Theme.of(context).textTheme.headlineMedium,
          ),
          const SizedBox(height: 4),
          Text(
            '${item.isTeacher ? 'Docente' : 'Estudiante'}${nickName.isEmpty ? '' : ' · le dicen $nickName'}',
            textAlign: TextAlign.center,
            style: Theme.of(context).textTheme.bodySmall,
          ),
          if (bio.isNotEmpty) ...[const SizedBox(height: 14), LinkedText(bio)],
          if (item.officeHours != null) ...[
            const SizedBox(height: 14),
            Tag('Atiende ${item.officeHours}', icon: LucideIcons.clock),
          ],
          const SizedBox(height: 18),
          if (item.isMe)
            ActionButton(
              'Editar mis datos',
              icon: LucideIcons.pencil,
              look: ActionLook.outlined,
              onPressed: () async => openScreen<void>(context, const ProfileFormScreen()),
            ),
          if (item.canMessage)
            ActionButton(
              'Enviar mensaje',
              icon: LucideIcons.messageCircle,
              onPressed: () => openChatWith(context, item.person.id),
            ),
          if (item.isBlocked)
            ActionButton(
              'Desbloquear',
              look: ActionLook.outlined,
              onPressed: () => _unblock(item.person),
            ),
        ],
      ),
    );
  }
}
