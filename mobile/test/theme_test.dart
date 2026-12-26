import 'dart:math' as math;

import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';
import 'package:tetas_mobile/theme.dart';

double _contrast(Color a, Color b) {
  final lights = [a.computeLuminance(), b.computeLuminance()];
  return (lights.reduce(math.max) + .05) / (lights.reduce(math.min) + .05);
}

void main() {
  for (final MapEntry(key: name, value: p) in {
    'claro': Palette.light,
    'oscuro': Palette.dark,
  }.entries) {
    test('los textos se leen sobre cada fondo: $name', () {
      final texts = {
        'ink/paper': (p.ink, p.paper),
        'ink/sheet': (p.ink, p.sheet),
        'ink/well': (p.ink, p.well),
        'ink/marker': (p.ink, p.marker),
        'inkSoft/paper': (p.inkSoft, p.paper),
        'inkSoft/sheet': (p.inkSoft, p.sheet),
        'inkSoft/well': (p.inkSoft, p.well),
        'boardText/paper': (p.boardText, p.paper),
        'boardText/sheet': (p.boardText, p.sheet),
        'boardText/tint': (p.boardText, p.tint),
        'white/board': (Colors.white, p.board),
        'pen/sheet': (p.pen, p.sheet),
        'pen/penSoft': (p.pen, p.penSoft),
        'ok/sheet': (p.ok, p.sheet),
        'ok/okSoft': (p.ok, p.okSoft),
        'warn/warnSoft': (p.warn, p.warnSoft),
      };
      expect(_below(texts, 4.5), isEmpty);
    });

    test('los bordes de los controles se distinguen: $name', () {
      final edges = {
        'lineStrong/paper': (p.lineStrong, p.paper),
        'lineStrong/sheet': (p.lineStrong, p.sheet),
        'lineStrong/well': (p.lineStrong, p.well),
      };
      expect(_below(edges, 3), isEmpty);
    });
  }

  test('los textos se leen sobre la pizarra y las portadas', () {
    final texts = {
      'chalk/chalkboard': (Palette.chalk, Palette.chalkboard),
      'chalk/stage': (Palette.chalk, Palette.stage),
      'onPencil/pencil': (Palette.onPencil, Palette.pencil),
      'labelInk/label': (Palette.labelInk, Palette.label),
      for (final MapEntry(key: name, value: tone) in ClassColor.all.entries)
        name: (tone.on, tone.color),
      for (final MapEntry(key: name, value: tone) in ClassColor.all.entries)
        '$name oscuro': (tone.onDeep, tone.deep),
    };
    expect(_below(texts, 4.5), isEmpty);
  });
}

Map<String, String> _below(Map<String, (Color, Color)> pairs, double least) => {
  for (final MapEntry(key: name, value: pair) in pairs.entries)
    if (_contrast(pair.$1, pair.$2) < least) name: _contrast(pair.$1, pair.$2).toStringAsFixed(2),
};
