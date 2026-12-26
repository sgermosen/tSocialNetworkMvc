import 'package:flutter/widgets.dart';
import 'package:lucide_icons_flutter/lucide_icons.dart';

import '../utils/dates.dart';

class Notice {
  final int id;
  final String kind;
  final String message;
  final String url;
  final bool isRead;
  final bool quiet;
  final DateTime createdAt;

  const Notice({
    required this.id,
    required this.kind,
    required this.message,
    required this.url,
    required this.isRead,
    this.quiet = false,
    required this.createdAt,
  });

  Notice.fromJson(Map<String, dynamic> json)
    : id = json['id'] as int? ?? 0,
      kind = json['kind'] as String? ?? 'general',
      message = json['message'] as String? ?? '',
      url = json['url'] as String? ?? '',
      isRead = json['isRead'] as bool? ?? false,
      quiet = json['quiet'] as bool? ?? false,
      createdAt = Dates.tryParse(json['createdAt']) ?? DateTime.now();

  IconData get icon => switch (kind) {
    'post' => LucideIcons.megaphone,
    'comment' => LucideIcons.messageSquare,
    'reaction' => LucideIcons.smilePlus,
    'assignment' => LucideIcons.clipboardList,
    'assignmentDue' => LucideIcons.clock,
    'grade' => LucideIcons.award,
    'joinRequest' => LucideIcons.userPlus,
    'joinApproved' => LucideIcons.userCheck,
    'quiz' => LucideIcons.trophy,
    'quizLive' => LucideIcons.radio,
    'report' => LucideIcons.flag,
    _ => LucideIcons.bell,
  };

  Notice asRead() =>
      Notice(id: id, kind: kind, message: message, url: url, isRead: true, createdAt: createdAt);
}
