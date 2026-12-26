import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../models/classroom.dart';
import '../models/quiz.dart';
import '../state/session_state.dart';
import '../theme.dart';
import '../utils/navigation.dart';
import '../widgets/cover.dart';
import '../widgets/dialogs.dart';
import '../widgets/lines.dart';
import '../widgets/linked_text.dart';
import '../widgets/pieces.dart';
import '../widgets/post_feed.dart';
import '../widgets/remote_view.dart';
import 'class_form_screen.dart';
import 'class_grades.dart';
import 'class_people.dart';
import 'class_work.dart';
import 'invite_screen.dart';

enum ClassTab {
  wall('Muro'),
  work('Tareas'),
  quizzes('Quizzes'),
  grades('Notas'),
  people('Personas');

  final String label;

  const ClassTab(this.label);
}

class ClassScreen extends StatefulWidget {
  final int id;
  final ClassTab tab;

  const ClassScreen({super.key, required this.id, this.tab = ClassTab.wall});

  @override
  State<ClassScreen> createState() => _ClassScreenState();
}

class _ClassScreenState extends State<ClassScreen> with SingleTickerProviderStateMixin {
  late final Remote<ClassDetail> _remote = Remote(
    () => context.read<SessionState>().api.getClass(widget.id),
  );
  late final TabController _tabs = TabController(
    length: ClassTab.values.length,
    initialIndex: widget.tab.index,
    vsync: this,
  );
  late int _active = widget.tab.index;

  @override
  void initState() {
    super.initState();
    _tabs.addListener(() {
      if (_tabs.index != _active) {
        setState(() => _active = _tabs.index);
      }
    });
  }

  @override
  void dispose() {
    _tabs.dispose();
    _remote.dispose();
    super.dispose();
  }

  Future<void> _edit(ClassDetail item) async {
    final next = await openScreen<ClassDetail>(context, ClassFormScreen(item: item));
    if (next != null) {
      _remote.put(next);
    }
  }

  Future<void> _archive(ClassDetail item) async {
    final api = context.read<SessionState>().api;
    final sure =
        item.archived ||
        await confirm(
          context,
          title: '¿Archivar ${item.name}?',
          detail: 'Todos podrán leerla y ver sus notas, pero nadie podrá publicar ni entregar. Puedes abrirla otra vez cuando quieras.',
          yes: 'Archivar clase',
          danger: false,
        );
    if (sure) {
      await attempt(
        () async => _remote.put(await api.archiveClass(item.id, !item.archived)),
        done: item.archived ? 'La clase está abierta otra vez.' : 'Clase archivada.',
      );
    }
  }

  Future<void> _mute(ClassDetail item) async {
    final api = context.read<SessionState>().api;
    await attempt(
      () async => _remote.put(await api.muteClass(item.id, !item.muted)),
      done: item.muted ? 'Volverás a recibir todos los avisos de la clase.' : 'Silenciaste la clase. Solo te avisaremos de lo importante: avisos del docente, tareas, notas y quizzes.',
    );
  }

  Future<void> _leave(ClassDetail item) async {
    final api = context.read<SessionState>().api;
    final sure = await confirm(
      context,
      title: '¿Salir de ${item.name}?',
      detail: 'Dejarás de ver el muro, las tareas y tus notas de esta clase.',
      yes: 'Salir de la clase',
    );
    if (sure &&
        await attempt(() => api.leaveClass(item.id), done: 'Saliste de ${item.name}.') &&
        mounted) {
      Navigator.of(context).popUntil((route) => route.isFirst);
    }
  }

  void _invite(ClassDetail item) => openScreen<void>(context, InviteScreen(item: item));

  @override
  Widget build(BuildContext context) {
    return ListenableBuilder(
      listenable: _remote,
      builder: (context, _) {
        final item = _remote.data;
        return Scaffold(
          appBar: item == null ? AppBar(title: const Text('Clase')) : _header(context, item),
          body: RemoteView<ClassDetail>(
            remote: _remote,
            refreshable: false,
            builder: (context, item) => Column(
              children: [
                if (item.archived)
                  Padding(
                    padding: const EdgeInsets.fromLTRB(16, 12, 16, 0),
                    child: NoticeBox.text(
                      'Esta clase está archivada. Todos pueden leerla, pero nadie puede publicar ni entregar.',
                      icon: LucideIcons.archive,
                      tone: TagTone.yellow,
                    ),
                  ),
                Expanded(
                  child: TabBarView(
                    controller: _tabs,
                    children: [
                      for (final tab in ClassTab.values)
                        TabScope(
                          active: tab.index == _active,
                          child: KeepAlivePage(child: _page(item, tab)),
                        ),
                    ],
                  ),
                ),
              ],
            ),
          ),
        );
      },
    );
  }

  Widget _page(ClassDetail item, ClassTab tab) => switch (tab) {
    ClassTab.wall => ClassWall(item: item, onInvite: () => _invite(item)),
    ClassTab.work => ClassAssignments(item: item),
    ClassTab.quizzes => ClassQuizzes(item: item),
    ClassTab.grades => ClassGrades(item: item),
    ClassTab.people => ClassPeople(
      item: item,
      onChanged: _remote.load,
      onInvite: () => _invite(item),
    ),
  };

  PreferredSizeWidget _header(BuildContext context, ClassDetail item) {
    final tone = ClassColor.of(item.color);
    final p = Palette.of(context);
    final section = item.section ?? '';
    final scale = MediaQuery.textScalerOf(context).scale(1).clamp(1.0, 1.35);
    int badge(ClassTab tab) => switch (tab) {
      ClassTab.work => item.pendingCount,
      ClassTab.people => item.isStaff ? item.requestCount : 0,
      _ => 0,
    };

    return AppBar(
      backgroundColor: tone.color,
      foregroundColor: tone.on,
      toolbarHeight: 70 * scale,
      flexibleSpace: Stack(
        children: [
          Positioned.fill(
            child: CustomPaint(
              painter: PatternPainter(item.pattern, tone.on.withValues(alpha: .2)),
            ),
          ),
          Positioned(
            left: 0,
            right: 0,
            bottom: 0,
            height: 46 * scale,
            child: ColoredBox(color: tone.deep),
          ),
        ],
      ),
      titleSpacing: 0,
      title: MediaQuery.withClampedTextScaling(
        maxScaleFactor: 1.35,
        child: Align(
          alignment: Alignment.centerLeft,
          child: Container(
            padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 6),
            decoration: BoxDecoration(
              color: Palette.label,
              borderRadius: BorderRadius.circular(5),
              border: Border.all(color: const Color(0x1F000000)),
            ),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Semantics(
                  header: true,
                  child: Text(
                    item.name,
                    maxLines: 1,
                    overflow: TextOverflow.ellipsis,
                    style: const TextStyle(
                      fontFamily: 'Gabarito',
                      fontWeight: FontWeight.w700,
                      fontSize: 19,
                      height: 1.2,
                      color: Palette.labelInk,
                    ),
                  ),
                ),
                Row(
                  mainAxisSize: MainAxisSize.min,
                  spacing: 5,
                  children: [
                    if (item.muted)
                      const Icon(
                        LucideIcons.bellOff,
                        size: 14,
                        color: Color(0xFF44554C),
                        semanticLabel: 'Clase silenciada',
                      ),
                    Flexible(
                      child: Text(
                        section.isEmpty ? item.owner.name : '$section · ${item.owner.name}',
                        maxLines: 1,
                        overflow: TextOverflow.ellipsis,
                        style: const TextStyle(
                          fontFamily: 'Atkinson',
                          fontWeight: FontWeight.w400,
                          fontSize: 14,
                          height: 1.3,
                          color: Color(0xFF44554C),
                        ),
                      ),
                    ),
                  ],
                ),
              ],
            ),
          ),
        ),
      ),
      actions: [
        if (item.canManage)
          IconButton(
            tooltip: 'Invitar',
            onPressed: () => _invite(item),
            icon: const Icon(LucideIcons.userPlus, size: 23),
          ),
        MoreButton(
          tooltip: 'Opciones de la clase',
          icon: Icons.more_vert,
          color: tone.on,
          actions: [
            if (item.canManage)
              MenuAction(LucideIcons.settings, 'Ajustes de la clase', () => _edit(item)),
            if (item.isOwner)
              MenuAction(
                item.archived ? LucideIcons.archiveRestore : LucideIcons.archive,
                item.archived ? 'Abrir otra vez' : 'Archivar la clase',
                () => _archive(item),
              ),
            if (!item.archived)
              MenuAction(
                item.muted ? LucideIcons.bell : LucideIcons.bellOff,
                item.muted ? 'Recibir todos los avisos' : 'Silenciar la clase',
                () => _mute(item),
              ),
            if (!item.isOwner)
              MenuAction(
                LucideIcons.doorOpen,
                'Salir de la clase',
                () => _leave(item),
                danger: true,
              ),
          ],
        ),
      ],
      bottom: PreferredSize(
        preferredSize: Size.fromHeight(46 * scale),
        child: MediaQuery.withClampedTextScaling(
          maxScaleFactor: 1.35,
          child: Container(
            alignment: Alignment.bottomLeft,
            height: 46 * scale,
            padding: const EdgeInsets.only(top: 5),
            child: TabBar(
              controller: _tabs,
              isScrollable: true,
              tabAlignment: TabAlignment.start,
              dividerHeight: 0,
              padding: const EdgeInsets.symmetric(horizontal: 8),
              labelPadding: const EdgeInsets.symmetric(horizontal: 13),
              indicatorSize: TabBarIndicatorSize.tab,
              indicator: BoxDecoration(
                color: p.paper,
                borderRadius: const BorderRadius.vertical(top: Radius.circular(9)),
              ),
              labelColor: p.ink,
              unselectedLabelColor: tone.onDeep,
              labelStyle: const TextStyle(
                fontFamily: 'Atkinson',
                fontWeight: FontWeight.w700,
                fontSize: 16,
              ),
              unselectedLabelStyle: const TextStyle(
                fontFamily: 'Atkinson',
                fontWeight: FontWeight.w600,
                fontSize: 16,
              ),
              tabs: [
                for (final tab in ClassTab.values)
                  Tab(
                    child: Row(
                      children: [
                        Text(tab.label),
                        if (badge(tab) > 0) ...[const SizedBox(width: 6), CountBadge(badge(tab))],
                      ],
                    ),
                  ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}

class KeepAlivePage extends StatefulWidget {
  final Widget child;

  const KeepAlivePage({super.key, required this.child});

  @override
  State<KeepAlivePage> createState() => _KeepAlivePageState();
}

class _KeepAlivePageState extends State<KeepAlivePage> with AutomaticKeepAliveClientMixin {
  @override
  bool get wantKeepAlive => true;

  @override
  Widget build(BuildContext context) {
    super.build(context);
    return widget.child;
  }
}

class ClassWall extends StatefulWidget {
  final ClassDetail item;
  final VoidCallback onInvite;

  const ClassWall({super.key, required this.item, required this.onInvite});

  @override
  State<ClassWall> createState() => _ClassWallState();
}

class _ClassWallState extends State<ClassWall> {
  late final Remote<List<Quiz>> _quizzes = Remote(
    () => context.read<SessionState>().api.getQuizzes(widget.item.id),
  );

  @override
  void initState() {
    super.initState();
    _quizzes.load();
  }

  @override
  void didUpdateWidget(ClassWall old) {
    super.didUpdateWidget(old);
    if (old.item != widget.item) {
      _quizzes.load();
    }
  }

  @override
  void dispose() {
    _quizzes.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final item = widget.item;
    final description = item.description ?? '';
    return ListenableBuilder(
      listenable: _quizzes,
      builder: (context, _) => PostFeed(
        classId: item.id,
        isStaff: item.isStaff,
        canPost: item.canPost,
        invitation: item.isStaff
            ? 'Escribe un aviso para la clase'
            : 'Pregunta o comparte algo con la clase',
        top: [
          for (final quiz in (_quizzes.data ?? <Quiz>[]).where((q) => q.isLive))
            LiveBanner(quiz, title: 'Quiz en vivo', subtitle: quiz.title),
        ],
        empty: EmptyState(
          icon: LucideIcons.megaphone,
          title: 'El muro está en blanco',
          text: item.isStaff
              ? 'Publica tu primer aviso: a qué hora es la clase, qué hay que traer o una bienvenida. Todos recibirán una notificación.'
              : 'Aquí verás los avisos y materiales de ${item.owner.name}.',
          actions: [
            if (item.isStaff && item.studentCount == 0 && !item.archived)
              OutlinedButton(
                onPressed: widget.onInvite,
                child: const Text('Primero, invita a tus estudiantes'),
              ),
          ],
        ),
        bottom: [
          if (description.isNotEmpty)
            Sheet(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text('Sobre la clase', style: Theme.of(context).textTheme.titleMedium),
                  const SizedBox(height: 6),
                  LinkedText(description),
                ],
              ),
            ),
        ],
      ),
    );
  }
}
