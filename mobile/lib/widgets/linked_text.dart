import 'package:flutter/gestures.dart';
import 'package:material_ui/material_ui.dart';
import 'package:url_launcher/url_launcher.dart';

import '../theme.dart';
import '../utils/navigation.dart';

Future<void> openLink(Uri link) async {
  final opened = await launchUrl(link, mode: LaunchMode.externalApplication);
  if (!opened) {
    showMessage('No se pudo abrir el enlace.', bad: true);
  }
}

class LinkedText extends StatefulWidget {
  final String text;
  final TextStyle? style;

  const LinkedText(this.text, {super.key, this.style});

  @override
  State<LinkedText> createState() => _LinkedTextState();
}

class _LinkedTextState extends State<LinkedText> {
  static final _links = RegExp(r'https?://[^\s<>"]+', caseSensitive: false);
  final List<TapGestureRecognizer> _taps = [];

  void _clear() {
    for (final tap in _taps) {
      tap.dispose();
    }
    _taps.clear();
  }

  @override
  void dispose() {
    _clear();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    _clear();
    final spans = <InlineSpan>[];
    var position = 0;
    for (final match in _links.allMatches(widget.text)) {
      final address = match.group(0)!.replaceFirst(RegExp(r'[.,;:)\]!?]+$'), '');
      final link = Uri.tryParse(address);
      if (link == null) {
        continue;
      }
      final tap = TapGestureRecognizer()..onTap = () => openLink(link);
      _taps.add(tap);
      spans.add(TextSpan(text: widget.text.substring(position, match.start)));
      spans.add(
        TextSpan(
          text: address,
          recognizer: tap,
          style: TextStyle(
            color: widget.style?.color ?? Palette.of(context).boardText,
            fontWeight: FontWeight.w600,
            decoration: TextDecoration.underline,
          ),
        ),
      );
      position = match.start + address.length;
    }
    spans.add(TextSpan(text: widget.text.substring(position)));
    return Text.rich(TextSpan(children: spans), style: widget.style);
  }
}
