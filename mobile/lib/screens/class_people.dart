import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../models/classroom.dart';
import '../state/session_state.dart';
import '../utils/navigation.dart';
import '../widgets/dialogs.dart';
import '../widgets/forms.dart';
import '../widgets/lines.dart';
import '../widgets/pieces.dart';
import '../widgets/remote_view.dart';
import 'chat_screen.dart';
import 'person_screen.dart';

class ClassPeople extends StatefulWidget {
  final ClassDetail item;
  final Future<void> Function() onChanged;
  final VoidCallback onInvite;

  const ClassPeople({
    super.key,
    required this.item,
    required this.onChanged,
    required this.onInvite,
  });

  @override
  State<ClassPeople> createState() => _ClassPeopleState();
}

class _ClassPeopleState extends State<ClassPeople> {
  late final Remote<List<Member>> _remote = Remote(
    () => context.read<SessionState>().api.getMembers(widget.item.id),
  );

  @override
  void dispose() {
    _remote.dispose();
    super.dispose();
  }

  Future<void> _change(Member member, String change, {Role? role, String? done}) async {
    final api = context.read<SessionState>().api;
    await attempt(
      () async =>
          _remote.put(await api.changeMember(widget.item.id, member.id, change, role: role)),
      done: done,
    );
    await widget.onChanged();
  }

  Future<void> _promote(Member member, Role role) async {
    final sure =
        !role.isStaff ||
        await confirm(
          context,
          title: '¿Hacer ${role.label.toLowerCase()} a ${member.person.name}?',
          detail: 'Podrá publicar, poner tareas, ver todas las entregas y calificar.',
          yes: 'Hacer ${role.label.toLowerCase()}',
          danger: false,
        );
    if (sure) {
      await _change(member, 'role', role: role);
    }
  }

  Future<void> _remove(Member member) async {
    final sure = await confirm(
      context,
      title: '¿Sacar a ${member.person.name} de la clase?',
      detail: 'Dejará de ver la clase. Podrá volver a entrar con el código.',
      yes: 'Sacar de la clase',
    );
    if (sure) {
      await _change(member, 'remove');
    }
  }

  Future<void> _ban(Member member) async {
    final sure = await confirm(
      context,
      title: '¿Bloquear a ${member.person.name} en esta clase?',
      detail: 'Sale de la clase y no podrá volver a entrar, ni siquiera con el código.',
      yes: 'Bloquear en la clase',
    );
    if (sure) {
      await _change(member, 'ban');
    }
  }

  bool _canChange(Member member) {
    final item = widget.item;
    return item.canManage &&
        !member.isMe &&
        !member.isOwner &&
        (item.isOwner || !member.role.isStaff);
  }

  Widget _line(Member member) {
    final item = widget.item;
    return PersonLine(
      member.person,
      detail: member.isMe ? '${member.role.label} (tú)' : member.role.label,
      onTap: () => openScreen<void>(context, PersonScreen(id: member.person.id)),
      trailing: Row(
        children: [
          if (member.canMessage)
            IconButton(
              tooltip: 'Escribirle a ${member.person.name}',
              onPressed: () => openChatWith(context, member.person.id),
              icon: const Icon(LucideIcons.messageCircle, size: 22),
            ),
          if (_canChange(member))
            MoreButton(
              tooltip: 'Opciones de ${member.person.name}',
              actions: [
                if (item.isOwner && member.role != Role.admin)
                  MenuAction(
                    LucideIcons.graduationCap,
                    'Hacer docente',
                    () => _promote(member, Role.admin),
                  ),
                if (item.isOwner && member.role != Role.moderator)
                  MenuAction(
                    LucideIcons.hand,
                    'Hacer asistente',
                    () => _promote(member, Role.moderator),
                  ),
                if (member.role != Role.publisher)
                  MenuAction(
                    LucideIcons.userRound,
                    'Hacer estudiante',
                    () => _promote(member, Role.publisher),
                  ),
                if (member.role != Role.consultant)
                  MenuAction(
                    LucideIcons.eye,
                    'Hacer oyente',
                    () => _promote(member, Role.consultant),
                  ),
                MenuAction(
                  LucideIcons.userX,
                  'Sacar de la clase',
                  () => _remove(member),
                  danger: true,
                ),
                MenuAction(
                  LucideIcons.ban,
                  'Bloquear en la clase',
                  () => _ban(member),
                  danger: true,
                ),
              ],
            ),
        ],
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final item = widget.item;
    return RemoteView<List<Member>>(
      remote: _remote,
      builder: (context, members) {
        final pending = members.where((m) => m.pending).toList();
        final inside = members.where((m) => !m.pending && !m.banned).toList();
        final staff = inside.where((m) => m.role.isStaff).toList();
        final students = inside.where((m) => !m.role.isStaff).toList();
        final banned = members.where((m) => m.banned).toList();
        return PageBody(
          lazy: true,
          spacing: 22,
          children: [
            if (item.isStaff && pending.isNotEmpty)
              Column(
                children: [
                  const SectionTitle('Quieren entrar'),
                  SheetList(
                    children: [
                      for (final member in pending)
                        Padding(
                          padding: const EdgeInsets.only(bottom: 10),
                          child: Column(
                            children: [
                              PersonLine(
                                member.person,
                                onTap: () =>
                                    openScreen<void>(context, PersonScreen(id: member.person.id)),
                              ),
                              Padding(
                                padding: const EdgeInsets.symmetric(horizontal: 14),
                                child: Row(
                                  children: [
                                    Expanded(
                                      child: ActionButton(
                                        'Aceptar',
                                        icon: LucideIcons.check,
                                        onPressed: () => _change(
                                          member,
                                          'approve',
                                          done: '${member.person.name} ya está en la clase.',
                                        ),
                                      ),
                                    ),
                                    const SizedBox(width: 10),
                                    Expanded(
                                      child: ActionButton(
                                        'Rechazar',
                                        look: ActionLook.outlined,
                                        onPressed: () => _change(member, 'remove'),
                                      ),
                                    ),
                                  ],
                                ),
                              ),
                            ],
                          ),
                        ),
                    ],
                  ),
                ],
              ),
            Column(
              children: [
                SectionTitle(staff.length == 1 ? 'Docente' : 'Docentes'),
                SheetList(children: [for (final member in staff) _line(member)]),
              ],
            ),
            Column(
              children: [
                SectionTitle(
                  'Estudiantes',
                  count: '${students.length}',
                  action: item.canManage
                      ? TextButton(onPressed: widget.onInvite, child: const Text('Invitar'))
                      : null,
                ),
                if (students.isEmpty)
                  EmptyState(
                    icon: LucideIcons.usersRound,
                    title: 'Aún no entra nadie',
                    text: item.canManage
                        ? 'Escribe el código ${item.code} en la pizarra o comparte el enlace.'
                        : 'Pronto verás aquí a tus compañeros.',
                    actions: [
                      if (item.canManage)
                        FilledButton(
                          onPressed: widget.onInvite,
                          child: const Text('Ver cómo invitar'),
                        ),
                    ],
                  )
                else
                  SheetList(children: [for (final member in students) _line(member)]),
              ],
            ),
            if (item.isStaff && banned.isNotEmpty)
              Column(
                children: [
                  const SectionTitle('Bloqueadas en la clase'),
                  SheetList(
                    children: [
                      for (final member in banned)
                        PersonLine(
                          member.person,
                          trailing: item.canManage
                              ? ActionButton(
                                  'Desbloquear',
                                  look: ActionLook.plain,
                                  onPressed: () => _change(member, 'unban'),
                                )
                              : null,
                        ),
                    ],
                  ),
                ],
              ),
          ],
        );
      },
    );
  }
}
