import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';

import '../models/classroom.dart';
import '../theme.dart';
import '../utils/words.dart';

class PatternPainter extends CustomPainter {
  final int pattern;
  final Color color;

  const PatternPainter(this.pattern, this.color);

  @override
  void paint(Canvas canvas, Size size) {
    final line = Paint()
      ..color = color
      ..style = PaintingStyle.stroke
      ..strokeWidth = 1;
    final fill = Paint()..color = color;
    canvas.clipRect(Offset.zero & size);

    switch (pattern % 5) {
      case 0:
        for (var y = 8.0; y < size.height + 8; y += 16) {
          for (var x = 8.0; x < size.width + 8; x += 16) {
            canvas.drawCircle(Offset(x, y), 1.8, fill);
          }
        }
      case 1:
        line.strokeWidth = 2;
        for (var x = -size.height; x < size.width; x += 20) {
          canvas.drawLine(Offset(x, size.height), Offset(x + size.height, 0), line);
        }
      case 2:
        for (var x = 0.0; x < size.width; x += 18) {
          canvas.drawLine(Offset(x, 0), Offset(x, size.height), line);
        }
        for (var y = 0.0; y < size.height; y += 18) {
          canvas.drawLine(Offset(0, y), Offset(size.width, y), line);
        }
      case 3:
        for (var row = 0; row * 11 < size.height + 22; row++) {
          for (var x = row.isEven ? 0.0 : 11.0; x < size.width + 22; x += 22) {
            canvas.drawCircle(Offset(x, row * 11.0), 10, line);
          }
        }
      default:
        for (var y = 0.0; y < size.height; y += 11) {
          canvas.drawLine(Offset(0, y), Offset(size.width, y), line);
        }
    }
  }

  @override
  bool shouldRepaint(PatternPainter old) => old.pattern != pattern || old.color != color;
}

class NotebookCover extends StatelessWidget {
  final String name;
  final String subtitle;
  final String color;
  final int pattern;
  final List<String> notes;
  final bool archived;
  final VoidCallback? onTap;

  const NotebookCover({
    super.key,
    required this.name,
    required this.subtitle,
    required this.color,
    required this.pattern,
    this.notes = const [],
    this.archived = false,
    this.onTap,
  });

  factory NotebookCover.of(ClassCard item, {Key? key, VoidCallback? onTap}) {
    final section = item.section;
    return NotebookCover(
      key: key,
      name: item.name,
      subtitle: section != null && section.isNotEmpty
          ? section
          : item.isStaff
          ? Words.count(item.studentCount, 'estudiante', 'estudiantes')
          : item.owner.name,
      color: item.color,
      pattern: item.pattern,
      archived: item.archived,
      onTap: onTap,
      notes: item.archived
          ? const []
          : [
              if (item.pendingCount > 0)
                '${item.pendingCount} por ${item.isStaff ? 'calificar' : 'entregar'}',
              if (item.requestCount > 0) Words.count(item.requestCount, 'solicitud', 'solicitudes'),
              if (item.unreadCount > 0)
                Words.count(item.unreadCount, 'aviso nuevo', 'avisos nuevos'),
            ],
    );
  }

  @override
  Widget build(BuildContext context) {
    final p = Palette.of(context);
    final tone = ClassColor.of(color);
    const shape = BorderRadius.horizontal(left: Radius.circular(4), right: Radius.circular(12));

    final cover = AspectRatio(
      aspectRatio: 3 / 4,
      child: Container(
        margin: const EdgeInsets.only(right: 4, bottom: 5),
        decoration: BoxDecoration(
          borderRadius: shape,
          color: p.sheet,
          border: Border.all(color: p.lineStrong),
          boxShadow: const [
            BoxShadow(
              color: Color(0x3314281E),
              blurRadius: 16,
              offset: Offset(0, 9),
              spreadRadius: -5,
            ),
          ],
        ),
        transform: Matrix4.translationValues(3, 4, 0),
        child: Transform.translate(
          offset: const Offset(-4, -5),
          child: Material(
            color: tone.color,
            borderRadius: shape,
            clipBehavior: Clip.antiAlias,
            child: InkWell(
              onTap: onTap,
              child: CustomPaint(
                painter: PatternPainter(pattern, tone.on.withValues(alpha: .28)),
                child: Row(
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    Container(width: 15, color: tone.deep),
                    Expanded(
                      child: Padding(
                        padding: const EdgeInsets.fromLTRB(11, 18, 11, 12),
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Expanded(
                              child: Align(
                                alignment: Alignment.topLeft,
                                child: CoverLabel(name: name, subtitle: subtitle),
                              ),
                            ),
                            Wrap(
                              spacing: 5,
                              runSpacing: 5,
                              children: [for (final note in notes) _Note(note)],
                            ),
                          ],
                        ),
                      ),
                    ),
                  ],
                ),
              ),
            ),
          ),
        ),
      ),
    );

    return MediaQuery.withClampedTextScaling(
      maxScaleFactor: 1.25,
      child: MergeSemantics(
        child: Semantics(
          button: onTap != null,
          child: archived
              ? ColorFiltered(
                  colorFilter: const ColorFilter.matrix(<double>[
                    0.50, 0.42, 0.08, 0, 0, //
                    0.14, 0.78, 0.08, 0, 0, //
                    0.14, 0.42, 0.44, 0, 0, //
                    0, 0, 0, 1, 0,
                  ]),
                  child: cover,
                )
              : cover,
        ),
      ),
    );
  }
}

class CoverLabel extends StatelessWidget {
  final String name;
  final String subtitle;
  final bool large;

  const CoverLabel({super.key, required this.name, required this.subtitle, this.large = false});

  @override
  Widget build(BuildContext context) => large
      ? _label(24)
      : LayoutBuilder(builder: (context, box) => _label(_fit(context, box.maxWidth - 22)));

  double _fit(BuildContext context, double width) {
    const size = 17.0;
    final word = name.split(' ').reduce((a, b) => a.length >= b.length ? a : b);
    final painter = TextPainter(
      text: TextSpan(text: word, style: _style(size)),
      textDirection: TextDirection.ltr,
      textScaler: MediaQuery.textScalerOf(context),
    )..layout();
    final wide = painter.width;
    painter.dispose();
    return wide <= width ? size : (size * width / wide).clamp(12.0, size);
  }

  static TextStyle _style(double size) => TextStyle(
    fontFamily: 'Gabarito',
    fontWeight: FontWeight.w700,
    fontSize: size,
    height: 1.15,
    letterSpacing: 0,
    color: Palette.labelInk,
  );

  Widget _label(double size) {
    return Container(
      width: large ? null : double.infinity,
      padding: EdgeInsets.fromLTRB(
        large ? 16 : 10,
        large ? 12 : 9,
        large ? 16 : 10,
        large ? 12 : 9,
      ),
      decoration: BoxDecoration(
        color: Palette.label,
        borderRadius: BorderRadius.circular(large ? 6 : 4),
        border: Border.all(color: const Color(0x1F000000)),
      ),
      child: IntrinsicWidth(
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Flexible(
              child: Text(
                name,
                maxLines: large ? 4 : 3,
                overflow: TextOverflow.ellipsis,
                style: _style(size),
              ),
            ),
            if (subtitle.isNotEmpty)
              Container(
                margin: const EdgeInsets.only(top: 5),
                padding: const EdgeInsets.only(top: 5),
                decoration: const BoxDecoration(
                  border: Border(top: BorderSide(color: Color(0xFFB9C6BF))),
                ),
                child: Text(
                  subtitle,
                  maxLines: large ? 2 : 1,
                  overflow: TextOverflow.ellipsis,
                  style: TextStyle(
                    fontSize: large ? 15.5 : 13.5,
                    height: 1.3,
                    color: const Color(0xFF44554C),
                  ),
                ),
              ),
          ],
        ),
      ),
    );
  }
}

class _Note extends StatelessWidget {
  final String text;

  const _Note(this.text);

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
      decoration: BoxDecoration(
        color: Palette.pencil,
        borderRadius: BorderRadius.circular(3),
        boxShadow: const [BoxShadow(color: Color(0x4D000000), blurRadius: 2, offset: Offset(0, 1))],
      ),
      child: Text(
        text,
        style: const TextStyle(
          fontSize: 13.5,
          height: 1.3,
          fontWeight: FontWeight.w600,
          color: Palette.onPencil,
        ),
      ),
    );
  }
}

class NewCover extends StatelessWidget {
  final String text;
  final VoidCallback onTap;

  const NewCover({super.key, required this.text, required this.onTap});

  @override
  Widget build(BuildContext context) {
    final p = Palette.of(context);
    return AspectRatio(
      aspectRatio: 3 / 4,
      child: Padding(
        padding: const EdgeInsets.only(right: 4, bottom: 5),
        child: OutlinedButton(
          onPressed: onTap,
          style: OutlinedButton.styleFrom(
            foregroundColor: p.inkSoft,
            padding: const EdgeInsets.all(12),
            side: BorderSide(color: p.lineStrong, width: 1.5),
            shape: const RoundedRectangleBorder(
              borderRadius: BorderRadius.horizontal(
                left: Radius.circular(4),
                right: Radius.circular(12),
              ),
            ),
          ),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              const Icon(LucideIcons.plus, size: 32),
              const SizedBox(height: 8),
              Text(text, textAlign: TextAlign.center),
            ],
          ),
        ),
      ),
    );
  }
}

class Shelf extends StatelessWidget {
  final List<Widget> children;

  const Shelf({super.key, required this.children});

  @override
  Widget build(BuildContext context) {
    return LayoutBuilder(
      builder: (context, box) {
        final columns = (box.maxWidth / 176).floor().clamp(2, 6);
        final width = (box.maxWidth - 14 * (columns - 1)) / columns;
        return SizedBox(
          width: double.infinity,
          child: Wrap(
            spacing: 14,
            runSpacing: 18,
            children: [for (final child in children) SizedBox(width: width, child: child)],
          ),
        );
      },
    );
  }
}
