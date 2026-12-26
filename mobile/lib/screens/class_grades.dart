import 'dart:convert';
import 'dart:math' as math;

import 'package:cross_file/cross_file.dart';
import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';
import 'package:share_plus/share_plus.dart' show ShareParams, SharePlus;

import '../models/assignment.dart';
import '../models/classroom.dart';
import '../state/session_state.dart';
import '../theme.dart';
import '../utils/grade_file.dart';
import '../utils/navigation.dart';
import '../utils/words.dart';
import '../widgets/forms.dart';
import '../widgets/pieces.dart';
import '../widgets/remote_view.dart';
import 'assignment_screen.dart';
import 'grade_screen.dart';

class ClassGrades extends StatefulWidget {
  final ClassDetail item;

  const ClassGrades({super.key, required this.item});

  @override
  State<ClassGrades> createState() => _ClassGradesState();
}

class _ClassGradesState extends State<ClassGrades> {
  late final Remote<Gradebook> _remote = Remote(
    () => context.read<SessionState>().api.getGrades(widget.item.id),
  );

  @override
  void dispose() {
    _remote.dispose();
    super.dispose();
  }

  Future<void> _share(Gradebook book) async {
    final name = gradeFileName(widget.item.name, widget.item.section);
    final file = XFile.fromData(utf8.encode(gradesToCsv(book)), mimeType: 'text/csv', name: name);
    await SharePlus.instance.share(ShareParams(files: [file], fileNameOverrides: [name]));
  }

  @override
  Widget build(BuildContext context) {
    return RemoteView<Gradebook>(
      remote: _remote,
      builder: (context, book) =>
          PageBody(children: widget.item.isStaff ? _staff(context, book) : _mine(context, book)),
    );
  }

  List<Widget> _staff(BuildContext context, Gradebook book) {
    if (book.assignments.isEmpty || book.rows.isEmpty) {
      return [
        const EmptyState(
          icon: LucideIcons.table2,
          title: 'Tu registro de notas se llena solo',
          text: 'Aparecerá aquí cuando la clase tenga estudiantes y al menos una tarea.',
        ),
      ];
    }
    return [
      Text(
        'Toca una casilla para ver la entrega o cambiar la nota. El promedio cuenta solo las tareas con nota.',
        style: Theme.of(context).textTheme.bodySmall,
      ),
      GradeTable(book),
      ActionButton(
        'Compartir para Excel',
        icon: LucideIcons.share2,
        look: ActionLook.outlined,
        onPressed: () => _share(book),
      ),
    ];
  }

  List<Widget> _mine(BuildContext context, Gradebook book) {
    final mine = book.rows.firstOrNull;
    if (mine == null || book.assignments.isEmpty) {
      return [
        const EmptyState(
          icon: LucideIcons.award,
          title: 'Todavía no hay notas',
          text: 'Cuando tu docente califique una entrega, la verás aquí.',
        ),
      ];
    }
    final circle = GradeCircle(value: Words.score(mine.average), total: ' %', big: true);
    const explanation = Text('Tu promedio con las tareas que ya tienen nota.');
    return [
      if (mine.average != null)
        Sheet(
          padding: const EdgeInsets.all(20),
          child: isRoomy(context)
              ? Row(
                  spacing: 18,
                  children: [
                    circle,
                    const Expanded(child: explanation),
                  ],
                )
              : Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  spacing: 14,
                  children: [circle, explanation],
                ),
        ),
      SheetList(
        children: [
          for (final item in book.assignments.reversed) _MyGrade(item, mine.cells[item.id]),
        ],
      ),
    ];
  }
}

class _MyGrade extends StatelessWidget {
  final Assignment item;
  final GradeCell? cell;

  const _MyGrade(this.item, this.cell);

  @override
  Widget build(BuildContext context) {
    final status = cell?.status ?? WorkStatus.pending;
    final title = Text(item.title, style: Theme.of(context).textTheme.titleMedium);
    final result = cell?.score != null
        ? GradeCircle.score(cell!.score, item.maxScore)
        : Tag(
            status.label,
            tone: status.isBad
                ? TagTone.red
                : status == WorkStatus.pending
                ? TagTone.plain
                : TagTone.green,
          );
    return InkWell(
      onTap: () => openScreen<void>(context, AssignmentScreen(id: item.id)),
      child: Padding(
        padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 14),
        child: isRoomy(context)
            ? Row(
                spacing: 12,
                children: [
                  Expanded(child: title),
                  result,
                ],
              )
            : Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                spacing: 8,
                children: [
                  title,
                  Align(alignment: Alignment.centerLeft, child: result),
                ],
              ),
      ),
    );
  }
}

class GradeTable extends StatelessWidget {
  final Gradebook book;

  const GradeTable(this.book, {super.key});

  @override
  Widget build(BuildContext context) => LayoutBuilder(builder: _table);

  Widget _table(BuildContext context, BoxConstraints box) {
    final p = Palette.of(context);
    final scale = MediaQuery.textScalerOf(context).scale(1).clamp(1.0, 1.4);
    final head = 66 * scale;
    final row = 52 * scale;
    final nameWidth = 124 * scale;
    final averageWidth = 94 * scale;
    final free = (box.maxWidth - nameWidth - averageWidth) / book.assignments.length;
    final cellWidth = math.max(122 * scale, free);
    final line = BorderSide(color: p.line);

    Widget cell(Widget child, double height, {required double width, VoidCallback? onTap}) =>
        InkWell(
          onTap: onTap,
          child: Container(
            height: height,
            width: width,
            alignment: width == nameWidth ? Alignment.centerLeft : Alignment.center,
            padding: const EdgeInsets.symmetric(horizontal: 10),
            decoration: BoxDecoration(border: Border(bottom: line)),
            child: child,
          ),
        );

    const strong = TextStyle(fontWeight: FontWeight.w700, fontSize: 15, height: 1.2);

    return MediaQuery.withClampedTextScaling(
      maxScaleFactor: 1.4,
      child: Material(
        color: p.sheet,
        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12), side: line),
        clipBehavior: Clip.antiAlias,
        child: Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Container(
              decoration: BoxDecoration(border: Border(right: line)),
              child: Column(
                children: [
                  ColoredBox(
                    color: p.well,
                    child: cell(const Text('Estudiante', style: strong), head, width: nameWidth),
                  ),
                  for (final item in book.rows)
                    cell(
                      Text(
                        item.student.name,
                        maxLines: 2,
                        overflow: TextOverflow.ellipsis,
                        style: strong,
                      ),
                      row,
                      width: nameWidth,
                    ),
                ],
              ),
            ),
            Expanded(
              child: SingleChildScrollView(
                scrollDirection: Axis.horizontal,
                child: Column(
                  children: [
                    ColoredBox(
                      color: p.well,
                      child: Row(
                        children: [
                          cell(const Text('Promedio', style: strong), head, width: averageWidth),
                          for (final item in book.assignments)
                            cell(
                              Column(
                                mainAxisAlignment: MainAxisAlignment.center,
                                children: [
                                  Text(
                                    item.title,
                                    maxLines: 2,
                                    overflow: TextOverflow.ellipsis,
                                    textAlign: TextAlign.center,
                                    style: strong.copyWith(fontSize: 14),
                                  ),
                                  Text(
                                    'sobre ${Words.score(item.maxScore)}',
                                    style: TextStyle(fontSize: 13, height: 1.25, color: p.inkSoft),
                                  ),
                                ],
                              ),
                              head,
                              width: cellWidth,
                              onTap: () => openScreen<void>(context, AssignmentScreen(id: item.id)),
                            ),
                        ],
                      ),
                    ),
                    for (final item in book.rows)
                      Row(
                        children: [
                          cell(
                            Text(
                              item.average == null ? '–' : '${Words.score(item.average)} %',
                              style: strong.copyWith(fontSize: 16),
                            ),
                            row,
                            width: averageWidth,
                          ),
                          for (final assignment in book.assignments)
                            cell(
                              _value(context, item.cells[assignment.id]),
                              row,
                              width: cellWidth,
                              onTap: () => openScreen<void>(
                                context,
                                GradeScreen(
                                  assignmentId: assignment.id,
                                  studentId: item.student.id,
                                ),
                              ),
                            ),
                        ],
                      ),
                  ],
                ),
              ),
            ),
          ],
        ),
      ),
    );
  }

  Widget _value(BuildContext context, GradeCell? cell) {
    final status = cell?.status ?? WorkStatus.pending;
    if (cell?.score != null) {
      return Text(Words.score(cell!.score));
    }
    if (status.isSubmitted) {
      return const Tag('Calificar', tone: TagTone.yellow);
    }
    if (status == WorkStatus.missing) {
      return const Tag('Falta', tone: TagTone.red);
    }
    if (status == WorkStatus.returned) {
      return const Tag('Corrige', tone: TagTone.red);
    }
    return Text('–', semanticsLabel: status.label);
  }
}
