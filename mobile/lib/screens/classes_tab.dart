import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../models/classroom.dart';
import '../state/session_state.dart';
import '../utils/navigation.dart';
import '../widgets/cover.dart';
import '../widgets/pieces.dart';
import '../widgets/remote_view.dart';
import 'class_form_screen.dart';
import 'class_screen.dart';
import 'community_screen.dart';
import 'join_screen.dart';

class ClassesTab extends StatefulWidget {
  const ClassesTab({super.key});

  @override
  State<ClassesTab> createState() => _ClassesTabState();
}

class _ClassesTabState extends State<ClassesTab> {
  late final Remote<List<ClassCard>> _remote = Remote(
    () => context.read<SessionState>().api.getClasses(),
  );

  @override
  void dispose() {
    _remote.dispose();
    super.dispose();
  }

  void _create() => openScreen<void>(context, const ClassFormScreen());

  void _join() => openScreen<void>(context, const JoinScreen());

  Widget _shelf(List<ClassCard> items, {bool add = false}) => Shelf(
    children: [
      for (final item in items)
        NotebookCover.of(
          item,
          key: ValueKey(item.id),
          onTap: () => openScreen<void>(context, ClassScreen(id: item.id)),
        ),
      if (add) NewCover(text: 'Crear otra clase', onTap: _create),
    ],
  );

  @override
  Widget build(BuildContext context) {
    final community = context.watch<SessionState>().hasCommunity;
    return Scaffold(
      appBar: AppBar(
        title: const Text('Tus clases'),
        actions: [
          IconButton(
            tooltip: 'Tengo un código',
            onPressed: _join,
            icon: const Icon(LucideIcons.keyRound, size: 22),
          ),
          IconButton(
            tooltip: 'Crear clase',
            onPressed: _create,
            icon: const Icon(LucideIcons.plus),
          ),
        ],
      ),
      body: RemoteView<List<ClassCard>>(
        remote: _remote,
        builder: (context, items) {
          final active = items.where((c) => !c.archived).toList();
          final archived = items.where((c) => c.archived).toList();
          return PageBody(
            spacing: 22,
            children: [
              if (active.isEmpty)
                EmptyState(
                  icon: LucideIcons.notebookText,
                  title: archived.isEmpty ? 'Todavía no tienes clases' : 'No tienes clases activas',
                  text: 'Si das clases, crea la primera y comparte el código. Si eres estudiante, escribe el código que te dio tu docente.',
                  actions: [
                    FilledButton(onPressed: _create, child: const Text('Crear clase')),
                    OutlinedButton(onPressed: _join, child: const Text('Tengo un código')),
                  ],
                )
              else
                _shelf(active, add: true),
              if (community)
                SheetList(
                  children: [
                    ListTile(
                      leading: const Icon(LucideIcons.school),
                      title: const Text('Comunidad'),
                      subtitle: const Text(
                        'Un muro para todas las personas, sin importar la clase',
                      ),
                      trailing: const Icon(LucideIcons.chevronRight, size: 20),
                      onTap: () => openScreen<void>(context, const CommunityScreen()),
                    ),
                  ],
                ),
              if (archived.isNotEmpty)
                Column(children: [const SectionTitle('Archivadas'), _shelf(archived)]),
            ],
          );
        },
      ),
    );
  }
}
