import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../models/assignment.dart';
import '../models/classroom.dart';
import '../models/post.dart';
import '../state/phone_state.dart';
import '../state/session_state.dart';
import '../theme.dart';
import '../utils/dates.dart';
import '../utils/navigation.dart';
import '../utils/words.dart';
import '../widgets/cover.dart';
import '../widgets/dialogs.dart';
import '../widgets/lines.dart';
import '../widgets/phone_card.dart';
import '../widgets/pieces.dart';
import '../widgets/post_card.dart';
import '../widgets/remote_view.dart';
import 'class_form_screen.dart';
import 'class_screen.dart';
import 'join_screen.dart';

class TodayTab extends StatefulWidget {
  final VoidCallback onSeeClasses;

  const TodayTab({super.key, required this.onSeeClasses});

  @override
  State<TodayTab> createState() => _TodayTabState();
}

class _TodayTabState extends State<TodayTab> {
  late final Remote<Today> _remote = Remote(() => context.read<SessionState>().api.getToday());

  @override
  void dispose() {
    _remote.dispose();
    super.dispose();
  }

  Future<void> _cancelRequest(ClassPreview item) async {
    final api = context.read<SessionState>().api;
    final sure = await confirm(
      context,
      title: '¿Cancelar tu solicitud para ${item.name}?',
      yes: 'Cancelar solicitud',
      no: 'Conservarla',
    );
    if (sure && await attempt(() => api.leaveClass(item.id), done: 'Solicitud cancelada.')) {
      await _remote.load();
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Hoy')),
      body: RemoteView<Today>(
        remote: _remote,
        builder: (context, today) => PageBody(
          spacing: 18,
          children: [
            for (final item in today.waiting) _waiting(item),
            if (!today.hasClasses)
              today.waiting.isNotEmpty ? _almost(context) : _first(context, today)
            else
              ..._content(context, today),
          ],
        ),
      ),
    );
  }

  Widget _waiting(ClassPreview item) => NoticeBox(
    icon: LucideIcons.clock,
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text.rich(
          TextSpan(
            children: [
              const TextSpan(text: 'Le avisamos a '),
              TextSpan(
                text: item.owner.name,
                style: const TextStyle(fontWeight: FontWeight.w700),
              ),
              const TextSpan(text: ' que quieres entrar a '),
              TextSpan(
                text: item.name,
                style: const TextStyle(fontWeight: FontWeight.w700),
              ),
              const TextSpan(text: '. Te avisamos cuando te acepte.'),
            ],
          ),
        ),
        TextButton(
          style: TextButton.styleFrom(padding: EdgeInsets.zero),
          onPressed: () => _cancelRequest(item),
          child: const Text('Cancelar solicitud'),
        ),
      ],
    ),
  );

  Widget _heading(BuildContext context, String text) =>
      Text(text, style: Theme.of(context).textTheme.headlineMedium!.copyWith(color: Colors.white));

  Widget _almost(BuildContext context) => Chalkboard(
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      spacing: 8,
      children: [
        _heading(context, 'Ya casi entras'),
        const Text('Cuando tu docente te acepte, aquí verás tus tareas y los avisos de la clase.'),
      ],
    ),
  );

  Widget _first(BuildContext context, Today today) {
    final create = today.isTeacher;
    void openForm() => openScreen<void>(context, const ClassFormScreen());
    void openJoin() => openScreen<void>(context, const JoinScreen());
    return Chalkboard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        spacing: 12,
        children: [
          _heading(context, create ? 'Aquí empieza tu clase' : 'Entra a tu primera clase'),
          Text(
            create
                ? 'Ponle nombre y un color. Te damos un código para que entren tus estudiantes, sin pedirles el número.'
                : 'Escribe el código que te dio tu docente. Son 6 letras y números.',
          ),
          YellowButton(
            create ? 'Crear mi primera clase' : 'Escribir el código',
            icon: create ? LucideIcons.plus : LucideIcons.keyRound,
            onPressed: create ? openForm : openJoin,
          ),
          OutlinedButton(
            style: OutlinedButton.styleFrom(
              foregroundColor: Colors.white,
              side: const BorderSide(color: Color(0x99FFFFFF)),
            ),
            onPressed: create ? openJoin : openForm,
            child: Text(create ? 'Tengo un código' : 'Crear una clase'),
          ),
        ],
      ),
    );
  }

  List<Widget> _content(BuildContext context, Today today) {
    final live = today.quizzes.where((q) => q.isLive).toList();
    final practice = today.quizzes.where((q) => !q.isLive).toList();
    return [
      Chalkboard(child: _summary(context, today)),
      if (context.watch<PhoneState>().isOffered) const PhoneCard(offer: true),
      for (final quiz in live)
        LiveBanner(quiz, title: 'Quiz en vivo: ${quiz.title}', subtitle: quiz.className),
      if (today.toGrade.isNotEmpty)
        Column(
          children: [
            const SectionTitle('Por calificar'),
            SheetList(
              children: [for (final item in today.toGrade) AssignmentLine(item, showClass: true)],
            ),
          ],
        ),
      if (today.pending.isNotEmpty || practice.isNotEmpty)
        Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const SectionTitle('Por entregar'),
            for (final entry in _buckets(today.pending).entries) ...[
              _bucketTitle(context, entry.key),
              SheetList(
                children: [for (final item in entry.value) AssignmentLine(item, showClass: true)],
              ),
              const SizedBox(height: 14),
            ],
            if (practice.isNotEmpty) ...[
              _bucketTitle(context, 'Quizzes para practicar'),
              SheetList(children: [for (final quiz in practice) QuizLine(quiz, showClass: true)]),
            ],
          ],
        ),
      Column(
        children: [
          SectionTitle(
            'Tus clases',
            action: TextButton(onPressed: widget.onSeeClasses, child: const Text('Ver todas')),
          ),
          SizedBox(
            height: 218 * MediaQuery.textScalerOf(context).scale(1).clamp(1, 1.25),
            child: ListView.separated(
              scrollDirection: Axis.horizontal,
              itemCount: today.classes.length,
              separatorBuilder: (_, _) => const SizedBox(width: 14),
              itemBuilder: (_, index) => NotebookCover.of(
                today.classes[index],
                onTap: () => openScreen<void>(context, ClassScreen(id: today.classes[index].id)),
              ),
            ),
          ),
        ],
      ),
      Column(
        children: [
          const SectionTitle('Novedades'),
          if (today.news.isEmpty)
            const EmptyState(
              icon: LucideIcons.megaphone,
              text: 'Cuando alguien publique en tus clases, lo verás aquí.',
            )
          else
            _newsCard(today.news.first),
        ],
      ),
      for (final post in today.news.skip(1)) _newsCard(post),
    ];
  }

  Widget _newsCard(Post post) => PostCard(
    post,
    key: ValueKey(post.id),
    showClass: true,
    onDeleted: _remote.load,
    onPinned: _remote.load,
  );

  Widget _summary(BuildContext context, Today today) {
    const strong = TextStyle(color: Palette.pencil, fontWeight: FontWeight.w700);
    final toGrade = today.toGrade.fold(0, (sum, item) => sum + item.toGradeCount);
    final requests = today.classes.fold(0, (sum, item) => sum + item.requestCount);
    final urgent = today.pending
        .where((item) => item.dueAt != null && Dates.daysFromToday(item.dueAt!) <= 1)
        .length;
    final pending = today.pending.length;
    final teaches = today.classes.any((c) => c.isStaff);

    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      spacing: 6,
      children: [
        Semantics(header: true, child: _heading(context, Dates.longDay(DateTime.now()))),
        Text.rich(
          TextSpan(
            children: [
              if (toGrade > 0) ...[
                const TextSpan(text: 'Tienes '),
                TextSpan(text: Words.count(toGrade, 'entrega', 'entregas'), style: strong),
                const TextSpan(text: ' por calificar. '),
              ],
              if (urgent > 0) ...[
                TextSpan(text: urgent == 1 ? 'Te queda ' : 'Te quedan '),
                TextSpan(text: Words.count(urgent, 'tarea', 'tareas'), style: strong),
                const TextSpan(text: ' para hoy o mañana. '),
              ] else if (pending > 0) ...[
                const TextSpan(text: 'Tienes '),
                TextSpan(text: Words.count(pending, 'tarea', 'tareas'), style: strong),
                const TextSpan(text: ' por entregar, ninguna para hoy. '),
              ],
              if (requests > 0)
                TextSpan(
                  text: requests == 1
                      ? 'Hay 1 persona esperando que la dejes entrar.'
                      : 'Hay $requests personas esperando que las dejes entrar.',
                ),
              if (toGrade == 0 && pending == 0 && requests == 0)
                TextSpan(
                  text: teaches
                      ? 'Estás al día. No hay entregas por calificar.'
                      : 'Estás al día. No tienes nada por entregar.',
                ),
            ],
          ),
        ),
      ],
    );
  }

  Widget _bucketTitle(BuildContext context, String text) => Padding(
    padding: const EdgeInsets.only(bottom: 7),
    child: Text(
      text,
      style: Theme.of(context).textTheme.titleSmall!
          .copyWith(color: text == 'Atrasadas' ? Palette.of(context).pen : null),
    ),
  );

  Map<String, List<Assignment>> _buckets(List<Assignment> items) {
    const order = [
      'Atrasadas',
      'Para corregir',
      'Hoy',
      'Mañana',
      'Esta semana',
      'Más adelante',
      'Sin fecha',
    ];
    final groups = <String, List<Assignment>>{};
    for (final name in order) {
      final list = items.where((item) => _bucketOf(item) == name).toList();
      if (list.isNotEmpty) {
        groups[name] = list;
      }
    }
    return groups;
  }

  String _bucketOf(Assignment item) {
    final dueAt = item.dueAt;
    if (item.status == WorkStatus.returned) {
      return 'Para corregir';
    }
    if (dueAt == null) {
      return 'Sin fecha';
    }
    if (item.isPast) {
      return 'Atrasadas';
    }
    return switch (Dates.daysFromToday(dueAt)) {
      0 => 'Hoy',
      1 => 'Mañana',
      < 7 => 'Esta semana',
      _ => 'Más adelante',
    };
  }
}
