import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';

import '../models/assignment.dart';
import '../models/person.dart';
import '../models/quiz.dart';
import '../screens/assignment_screen.dart';
import '../screens/live_screen.dart';
import '../screens/quiz_screen.dart';
import '../theme.dart';
import '../utils/dates.dart';
import '../utils/navigation.dart';
import '../utils/words.dart';
import 'avatar.dart';
import 'pieces.dart';

class Leaf extends StatelessWidget {
  final String? color;
  final String top;
  final String middle;
  final String bottom;
  final IconData? icon;

  const Leaf({
    super.key,
    required this.color,
    this.top = '',
    this.middle = '',
    this.bottom = '',
    this.icon,
  });

  factory Leaf.date(DateTime? date, String? color) => date == null
      ? Leaf(color: color, icon: LucideIcons.calendar)
      : Leaf(
          color: color,
          top: Dates.weekday(date),
          middle: '${date.day}',
          bottom: Dates.month(date),
        );

  @override
  Widget build(BuildContext context) {
    final p = Palette.of(context);
    final small = TextStyle(fontSize: 13, height: 1.05, color: p.inkSoft);
    return ExcludeSemantics(
      child: MediaQuery.withNoTextScaling(
        child: Container(
          width: 52,
          height: 60,
          clipBehavior: Clip.antiAlias,
          decoration: BoxDecoration(
            color: p.sheet,
            borderRadius: BorderRadius.circular(6),
            border: Border.all(color: p.line),
          ),
          child: Column(
            children: [
              Container(height: 7, color: ClassColor.of(color).color),
              Expanded(
                child: icon != null
                    ? Icon(icon, size: 23, color: p.inkSoft)
                    : Column(
                        mainAxisAlignment: MainAxisAlignment.center,
                        children: [
                          if (top.isNotEmpty) Text(top, style: small),
                          Text(
                            middle,
                            style: TextStyle(
                              fontFamily: 'Gabarito',
                              fontWeight: FontWeight.w700,
                              fontSize: 20,
                              height: 1.05,
                              color: p.ink,
                            ),
                          ),
                          Text(bottom, style: small),
                        ],
                      ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class LineTile extends StatelessWidget {
  final Widget leading;
  final String title;
  final List<Widget> meta;
  final Widget? tag;
  final Widget? trailing;
  final VoidCallback? onTap;

  const LineTile({
    super.key,
    required this.leading,
    required this.title,
    this.meta = const [],
    this.tag,
    this.trailing,
    required this.onTap,
  });

  @override
  Widget build(BuildContext context) {
    return InkWell(
      onTap: onTap,
      child: Padding(
        padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 12),
        child: Row(
          children: [
            leading,
            const SizedBox(width: 14),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(title, style: Theme.of(context).textTheme.titleMedium),
                  if (meta.isNotEmpty) ...[
                    const SizedBox(height: 3),
                    DefaultTextStyle.merge(
                      style: Theme.of(context).textTheme.bodySmall!,
                      child: Wrap(spacing: 10, runSpacing: 2, children: meta),
                    ),
                  ],
                  if (tag != null) ...[const SizedBox(height: 7), tag!],
                ],
              ),
            ),
            if (trailing != null) ...[const SizedBox(width: 10), trailing!],
          ],
        ),
      ),
    );
  }
}

class AssignmentLine extends StatelessWidget {
  final Assignment item;
  final bool showClass;

  const AssignmentLine(this.item, {super.key, this.showClass = false});

  @override
  Widget build(BuildContext context) {
    final graded = !item.isStaff && item.status == WorkStatus.graded;
    return LineTile(
      leading: Leaf.date(item.dueAt, item.classColor),
      title: item.title,
      meta: [
        if (showClass) ClassDot(item.className, item.classColor),
        Text(item.dueText),
        if (item.isStaff) Text('${item.submittedCount} de ${item.studentCount} entregaron'),
      ],
      tag: item.isStaff
          ? (item.toGradeCount > 0
                ? Tag('${item.toGradeCount} por calificar', tone: TagTone.yellow)
                : null)
          : graded || item.status == WorkStatus.pending
          ? null
          : Tag(item.status.label, tone: item.status.isBad ? TagTone.red : TagTone.green),
      trailing: graded ? GradeCircle.score(item.score, item.maxScore) : null,
      onTap: () => openScreen<void>(context, AssignmentScreen(id: item.id)),
    );
  }
}

class QuizLine extends StatelessWidget {
  final Quiz item;
  final bool showClass;

  const QuizLine(this.item, {super.key, this.showClass = false});

  @override
  Widget build(BuildContext context) {
    final closesAt = item.closesAt;
    final student = !item.isStaff;
    final done = item.bestTotal != null;
    return LineTile(
      leading: Leaf(
        color: item.classColor,
        middle: '${item.questionCount}',
        bottom: item.questionCount == 1 ? 'preg.' : 'pregs.',
      ),
      title: item.title,
      meta: [
        if (showClass) ClassDot(item.className, item.classColor),
        if (closesAt != null) Text('${item.isClosed ? 'Cerró' : 'Cierra'} ${Dates.when(closesAt)}'),
        if (item.isStaff)
          Text(
            item.published
                ? '${item.participantCount} de ${item.studentCount} lo hicieron'
                : 'Todavía no lo ven los estudiantes',
          )
        else if (item.canStart && !done && item.openAttemptId == null)
          const Text('Sin hacer'),
      ],
      tag: item.isLive
          ? const Tag('En vivo', icon: LucideIcons.radio, tone: TagTone.red)
          : item.isStaff && !item.published
          ? const Tag('Borrador')
          : student && !done && item.openAttemptId != null
          ? const Tag('Sin terminar', tone: TagTone.yellow)
          : student && !done && item.isClosed
          ? const Tag('No lo hiciste', tone: TagTone.red)
          : null,
      trailing: student && done
          ? GradeCircle(value: '${item.bestCorrect}', total: '/${item.bestTotal}')
          : null,
      onTap: () => openScreen<void>(
        context,
        item.isLive ? LiveScreen(quizId: item.id, title: item.title) : QuizScreen(id: item.id),
      ),
    );
  }
}

class PersonLine extends StatelessWidget {
  final Person person;
  final String? detail;
  final Widget? trailing;
  final VoidCallback? onTap;

  const PersonLine(this.person, {super.key, this.detail, this.trailing, this.onTap});

  @override
  Widget build(BuildContext context) {
    return InkWell(
      onTap: onTap,
      child: Padding(
        padding: const EdgeInsets.fromLTRB(14, 9, 8, 9),
        child: Row(
          children: [
            Avatar(person),
            const SizedBox(width: 12),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(person.name, style: const TextStyle(fontWeight: FontWeight.w700)),
                  if (detail != null) Text(detail!, style: Theme.of(context).textTheme.bodySmall),
                ],
              ),
            ),
            ?trailing,
          ],
        ),
      ),
    );
  }
}

class LiveBanner extends StatelessWidget {
  final Quiz quiz;
  final String title;
  final String subtitle;

  const LiveBanner(this.quiz, {super.key, required this.title, required this.subtitle});

  @override
  Widget build(BuildContext context) {
    return Material(
      color: Palette.stage,
      borderRadius: BorderRadius.circular(12),
      clipBehavior: Clip.antiAlias,
      child: InkWell(
        onTap: () => openScreen<void>(context, LiveScreen(quizId: quiz.id, title: quiz.title)),
        child: Padding(
          padding: const EdgeInsets.all(14),
          child: Row(
            children: [
              const Icon(LucideIcons.radio, color: Palette.pencil, size: 28),
              const SizedBox(width: 12),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      title,
                      style: const TextStyle(color: Colors.white, fontWeight: FontWeight.w700),
                    ),
                    Text(subtitle, style: const TextStyle(color: Palette.chalk)),
                  ],
                ),
              ),
              const SizedBox(width: 10),
              Container(
                padding: const EdgeInsets.symmetric(horizontal: 18, vertical: 10),
                decoration: BoxDecoration(
                  color: Palette.pencil,
                  borderRadius: BorderRadius.circular(8),
                ),
                child: const Text(
                  'Entrar',
                  style: TextStyle(color: Palette.onPencil, fontWeight: FontWeight.w700),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

String attemptsText(Quiz quiz) => quiz.maxAttempts == 0
    ? 'Sin límite de intentos'
    : Words.count(
        (quiz.maxAttempts - quiz.attemptsUsed).clamp(0, 99),
        'intento disponible',
        'intentos disponibles',
      );
