import 'package:material_ui/material_ui.dart';

import '../theme.dart';
import '../utils/words.dart';

class Sheet extends StatelessWidget {
  final Widget child;
  final EdgeInsetsGeometry padding;
  final Color? highlight;

  const Sheet({
    super.key,
    required this.child,
    this.padding = const EdgeInsets.all(18),
    this.highlight,
  });

  @override
  Widget build(BuildContext context) {
    final p = Palette.of(context);
    return Material(
      color: p.sheet,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(12),
        side: BorderSide(color: highlight ?? p.line),
      ),
      clipBehavior: Clip.antiAlias,
      child: Container(
        width: double.infinity,
        decoration: highlight == null
            ? null
            : BoxDecoration(
                border: Border(left: BorderSide(color: highlight!, width: 4)),
              ),
        padding: padding,
        child: child,
      ),
    );
  }
}

class SheetList extends StatelessWidget {
  final List<Widget> children;

  const SheetList({super.key, required this.children});

  @override
  Widget build(BuildContext context) {
    final p = Palette.of(context);
    return Sheet(
      padding: EdgeInsets.zero,
      child: Column(
        children: [
          for (var i = 0; i < children.length; i++) ...[
            if (i > 0) Divider(height: 1, thickness: 1, color: p.line),
            Semantics(container: true, child: children[i]),
          ],
        ],
      ),
    );
  }
}

enum TagTone { plain, green, red, yellow, brand }

class Tag extends StatelessWidget {
  final String text;
  final IconData? icon;
  final TagTone tone;

  const Tag(this.text, {super.key, this.icon, this.tone = TagTone.plain});

  @override
  Widget build(BuildContext context) {
    final p = Palette.of(context);
    final (background, color) = switch (tone) {
      TagTone.green => (p.okSoft, p.ok),
      TagTone.red => (p.penSoft, p.pen),
      TagTone.yellow => (p.warnSoft, p.warn),
      TagTone.brand => (p.tint, p.boardText),
      TagTone.plain => (p.well, p.ink),
    };
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 9, vertical: 3),
      decoration: BoxDecoration(color: background, borderRadius: BorderRadius.circular(5)),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          if (icon != null) ...[Icon(icon, size: 15, color: color), const SizedBox(width: 5)],
          Flexible(
            child: Text(
              text,
              style: TextStyle(
                fontSize: 14,
                height: 1.35,
                fontWeight: FontWeight.w700,
                color: color,
              ),
            ),
          ),
        ],
      ),
    );
  }
}

class GradeCircle extends StatelessWidget {
  final String value;
  final String total;
  final bool big;

  const GradeCircle({super.key, required this.value, required this.total, this.big = false});

  GradeCircle.score(double? score, double max, {Key? key, bool big = false})
    : this(key: key, value: Words.score(score), total: '/${Words.score(max)}', big: big);

  @override
  Widget build(BuildContext context) {
    final pen = Palette.of(context).pen;
    return Semantics(
      label: 'Nota: $value${total.replaceFirst('/', ' de ')}',
      excludeSemantics: true,
      child: Transform.rotate(
        angle: -.05,
        child: Container(
          padding: big
              ? const EdgeInsets.fromLTRB(26, 13, 26, 15)
              : const EdgeInsets.fromLTRB(14, 5, 14, 6),
          decoration: ShapeDecoration(shape: _PenOval(pen, big ? 4 : 2.8)),
          child: Text.rich(
            TextSpan(
              text: value,
              children: [
                TextSpan(
                  text: total,
                  style: const TextStyle(
                    fontSize: 13.5,
                    fontWeight: FontWeight.w600,
                  ).apply(fontSizeFactor: big ? 1.75 : 1),
                ),
              ],
            ),
            style: TextStyle(
              fontFamily: 'Gabarito',
              fontWeight: FontWeight.w700,
              fontSize: big ? 36 : 19,
              height: 1.1,
              color: pen,
            ),
          ),
        ),
      ),
    );
  }
}

class _PenOval extends ShapeBorder {
  final Color color;
  final double width;

  const _PenOval(this.color, this.width);

  @override
  EdgeInsetsGeometry get dimensions => EdgeInsets.all(width);

  @override
  Path getInnerPath(Rect rect, {TextDirection? textDirection}) => getOuterPath(rect);

  @override
  Path getOuterPath(Rect rect, {TextDirection? textDirection}) {
    final w = rect.width;
    final h = rect.height;
    return Path()..addRRect(
      RRect.fromRectAndCorners(
        rect,
        topLeft: Radius.elliptical(w * .48, h * .58),
        topRight: Radius.elliptical(w * .52, h * .46),
        bottomRight: Radius.elliptical(w * .55, h * .54),
        bottomLeft: Radius.elliptical(w * .45, h * .42),
      ),
    );
  }

  @override
  void paint(Canvas canvas, Rect rect, {TextDirection? textDirection}) {
    canvas.drawPath(
      getOuterPath(rect.deflate(width / 2)),
      Paint()
        ..color = color
        ..style = PaintingStyle.stroke
        ..strokeWidth = width,
    );
  }

  @override
  ShapeBorder scale(double t) => _PenOval(color, width * t);
}

class NoticeBox extends StatelessWidget {
  final IconData icon;
  final Widget child;
  final TagTone tone;

  const NoticeBox({super.key, required this.icon, required this.child, this.tone = TagTone.brand});

  NoticeBox.text(String text, {Key? key, required IconData icon, TagTone tone = TagTone.brand})
    : this(key: key, icon: icon, tone: tone, child: Text(text));

  @override
  Widget build(BuildContext context) {
    final p = Palette.of(context);
    final (background, color) = switch (tone) {
      TagTone.yellow => (p.warnSoft, p.warn),
      TagTone.red => (p.penSoft, p.pen),
      TagTone.green => (p.okSoft, p.ok),
      _ => (p.tint, p.boardText),
    };
    return Container(
      width: double.infinity,
      padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 12),
      decoration: BoxDecoration(color: background, borderRadius: BorderRadius.circular(8)),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Padding(
            padding: const EdgeInsets.only(top: 2),
            child: Icon(icon, size: 21, color: color),
          ),
          const SizedBox(width: 12),
          Expanded(child: child),
        ],
      ),
    );
  }
}

class EmptyState extends StatelessWidget {
  final IconData icon;
  final String? title;
  final String text;
  final List<Widget> actions;

  const EmptyState({
    super.key,
    required this.icon,
    this.title,
    required this.text,
    this.actions = const [],
  });

  @override
  Widget build(BuildContext context) {
    final p = Palette.of(context);
    return Container(
      width: double.infinity,
      padding: const EdgeInsets.symmetric(horizontal: 22, vertical: 34),
      decoration: BoxDecoration(
        borderRadius: BorderRadius.circular(12),
        border: Border.all(color: p.line, width: 1.5),
      ),
      child: Column(
        children: [
          Icon(icon, size: 42, color: p.boardText),
          if (title != null) ...[
            const SizedBox(height: 10),
            Text(
              title!,
              textAlign: TextAlign.center,
              style: Theme.of(context).textTheme.titleLarge,
            ),
          ],
          const SizedBox(height: 8),
          Text(
            text,
            textAlign: TextAlign.center,
            style: TextStyle(color: p.inkSoft),
          ),
          if (actions.isNotEmpty) ...[
            const SizedBox(height: 16),
            Wrap(alignment: WrapAlignment.center, spacing: 10, runSpacing: 10, children: actions),
          ],
        ],
      ),
    );
  }
}

class SectionTitle extends StatelessWidget {
  final String text;
  final String? count;
  final Widget? action;

  const SectionTitle(this.text, {super.key, this.count, this.action});

  @override
  Widget build(BuildContext context) {
    final style = Theme.of(context).textTheme.titleLarge!;
    return Padding(
      padding: const EdgeInsets.only(bottom: 10),
      child: Row(
        children: [
          Expanded(
            child: Semantics(
              header: true,
              container: true,
              child: Text.rich(
                TextSpan(
                  text: text,
                  style: style,
                  children: [
                    if (count != null)
                      TextSpan(
                        text: '  $count',
                        style: TextStyle(
                          color: Palette.of(context).inkSoft,
                          fontWeight: FontWeight.w600,
                        ),
                      ),
                  ],
                ),
              ),
            ),
          ),
          ?action,
        ],
      ),
    );
  }
}

bool isRoomy(BuildContext context) => MediaQuery.textScalerOf(context).scale(1) < 1.4;

class ClassDot extends StatelessWidget {
  final String name;
  final String? color;

  const ClassDot(this.name, this.color, {super.key});

  @override
  Widget build(BuildContext context) {
    final tone = ClassColor.of(color);
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        Container(
          width: 9,
          height: 13,
          decoration: BoxDecoration(
            color: tone.color,
            borderRadius: const BorderRadius.horizontal(
              left: Radius.circular(1),
              right: Radius.circular(3),
            ),
            border: Border(left: BorderSide(color: tone.deep, width: 2)),
          ),
        ),
        const SizedBox(width: 6),
        Flexible(child: Text(name, overflow: TextOverflow.ellipsis)),
      ],
    );
  }
}

class ClassLink extends StatelessWidget {
  final String name;
  final String? color;
  final VoidCallback onTap;

  const ClassLink(this.name, this.color, {super.key, required this.onTap});

  @override
  Widget build(BuildContext context) => InkWell(
    onTap: onTap,
    borderRadius: BorderRadius.circular(8),
    child: ConstrainedBox(
      constraints: const BoxConstraints(minHeight: 48),
      child: DefaultTextStyle.merge(
        style: TextStyle(color: Palette.of(context).inkSoft, fontWeight: FontWeight.w600),
        child: ClassDot(name, color),
      ),
    ),
  );
}

class Marker extends StatelessWidget {
  final String text;
  final TextStyle? style;

  const Marker(this.text, {super.key, this.style});

  @override
  Widget build(BuildContext context) {
    final marker = Palette.of(context).marker;
    return Text(
      text,
      style: (style ?? Theme.of(context).textTheme.titleLarge!).copyWith(
        background: Paint()
          ..color = marker
          ..style = PaintingStyle.fill,
      ),
    );
  }
}

class CountBadge extends StatelessWidget {
  final int value;

  const CountBadge(this.value, {super.key});

  @override
  Widget build(BuildContext context) {
    return Container(
      constraints: const BoxConstraints(minWidth: 21),
      height: 21,
      padding: const EdgeInsets.symmetric(horizontal: 6),
      alignment: Alignment.center,
      decoration: BoxDecoration(color: Palette.pencil, borderRadius: BorderRadius.circular(11)),
      child: Text(
        value > 99 ? '99+' : '$value',
        textScaler: TextScaler.noScaling,
        style: const TextStyle(
          fontSize: 13,
          height: 1,
          fontWeight: FontWeight.w800,
          color: Palette.onPencil,
        ),
      ),
    );
  }
}

class Fact extends StatelessWidget {
  final IconData icon;
  final String text;

  const Fact(this.icon, this.text, {super.key});

  @override
  Widget build(BuildContext context) {
    final p = Palette.of(context);
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        Icon(icon, size: 19, color: p.inkSoft),
        const SizedBox(width: 8),
        Flexible(
          child: Text(text, style: TextStyle(color: p.inkSoft)),
        ),
      ],
    );
  }
}

class Chalkboard extends StatelessWidget {
  final Widget child;

  const Chalkboard({super.key, required this.child});

  @override
  Widget build(BuildContext context) {
    return Container(
      width: double.infinity,
      decoration: BoxDecoration(
        color: Palette.wood,
        borderRadius: BorderRadius.circular(12),
        boxShadow: const [
          BoxShadow(color: Color(0x1F143D2F), blurRadius: 18, offset: Offset(0, 6)),
        ],
      ),
      padding: const EdgeInsets.all(7),
      child: Container(
        decoration: BoxDecoration(
          color: Palette.chalkboard,
          borderRadius: BorderRadius.circular(5),
          gradient: const RadialGradient(
            center: Alignment(.6, -.8),
            radius: 1.3,
            colors: [Color(0xFF2D5B4B), Palette.chalkboard],
          ),
        ),
        child: Stack(
          children: [
            Padding(
              padding: const EdgeInsets.fromLTRB(18, 20, 18, 30),
              child: SizedBox(
                width: double.infinity,
                child: DefaultTextStyle.merge(
                  style: const TextStyle(color: Palette.chalk, fontSize: 16.5),
                  child: child,
                ),
              ),
            ),
            const Positioned(
              left: 26,
              bottom: 0,
              child: Row(
                children: [
                  _Chalk(38, Colors.white),
                  SizedBox(width: 10),
                  _Chalk(24, Palette.pencil),
                  SizedBox(width: 8),
                  _Chalk(8, Color(0xFFF3A5A0)),
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _Chalk extends StatelessWidget {
  final double width;
  final Color color;

  const _Chalk(this.width, this.color);

  @override
  Widget build(BuildContext context) => Container(width: width, height: 6, color: color);
}

class YellowButton extends StatelessWidget {
  final String text;
  final IconData? icon;
  final VoidCallback? onPressed;

  const YellowButton(this.text, {super.key, this.icon, required this.onPressed});

  @override
  Widget build(BuildContext context) {
    final style = FilledButton.styleFrom(
      backgroundColor: Palette.pencil,
      foregroundColor: Palette.onPencil,
      disabledBackgroundColor: const Color(0x33FFFFFF),
      disabledForegroundColor: const Color(0x99FFFFFF),
    );
    return icon == null
        ? FilledButton(onPressed: onPressed, style: style, child: Text(text))
        : FilledButton.icon(
            onPressed: onPressed,
            style: style,
            icon: Icon(icon, size: 20),
            label: Text(text),
          );
  }
}

class PageBody extends StatelessWidget {
  final List<Widget> children;
  final bool lazy;
  final double spacing;
  final EdgeInsets padding;
  final ScrollController? controller;

  const PageBody({
    super.key,
    required this.children,
    this.lazy = false,
    this.spacing = 16,
    this.padding = const EdgeInsets.fromLTRB(16, 18, 16, 28),
    this.controller,
  });

  @override
  Widget build(BuildContext context) {
    return LayoutBuilder(
      builder: (context, box) {
        final side = box.maxWidth > 752 ? (box.maxWidth - 720) / 2 : 0.0;
        final margins = padding.copyWith(
          left: padding.left + side,
          right: padding.right + side,
          bottom: padding.bottom + MediaQuery.paddingOf(context).bottom,
        );
        if (!lazy) {
          return SingleChildScrollView(
            controller: controller,
            physics: const AlwaysScrollableScrollPhysics(),
            padding: margins,
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              spacing: spacing,
              children: children,
            ),
          );
        }
        return ListView.separated(
          controller: controller,
          physics: const AlwaysScrollableScrollPhysics(),
          padding: margins,
          itemCount: children.length,
          separatorBuilder: (_, _) => SizedBox(height: spacing),
          itemBuilder: (_, index) => children[index],
        );
      },
    );
  }
}
