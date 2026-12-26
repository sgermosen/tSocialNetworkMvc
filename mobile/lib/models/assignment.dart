import '../utils/dates.dart';
import 'person.dart';

enum WorkStatus {
  pending('Pendiente'),
  missing('Atrasada'),
  submitted('Entregada'),
  submittedLate('Entregada tarde'),
  returned('Por corregir'),
  graded('Calificada');

  final String label;

  const WorkStatus(this.label);

  bool get isBad => this == missing || this == returned;

  bool get isSubmitted => this == submitted || this == submittedLate;

  static WorkStatus parse(dynamic value) =>
      WorkStatus.values.firstWhere((s) => s.name == value, orElse: () => pending);
}

class Assignment {
  final int id;
  final int classId;
  final String className;
  final String classColor;
  final String title;
  final DateTime createdAt;
  final DateTime? dueAt;
  final double maxScore;
  final bool allowLate;
  final bool isStaff;
  final WorkStatus status;
  final double? score;
  final int studentCount;
  final int submittedCount;
  final int toGradeCount;

  Assignment.fromJson(Map<String, dynamic> json)
    : id = json['id'] as int,
      classId = json['groupId'] as int,
      className = json['groupName'] as String? ?? '',
      classColor = json['groupColor'] as String? ?? 'azul',
      title = json['title'] as String? ?? '',
      createdAt = Dates.parse(json['createdAt'] as String),
      dueAt = Dates.tryParse(json['dueAt']),
      maxScore = (json['maxScore'] as num? ?? 0).toDouble(),
      allowLate = json['allowLate'] as bool? ?? false,
      isStaff = json['isStaff'] as bool? ?? false,
      status = WorkStatus.parse(json['status']),
      score = (json['score'] as num?)?.toDouble(),
      studentCount = json['studentCount'] as int? ?? 0,
      submittedCount = json['submittedCount'] as int? ?? 0,
      toGradeCount = json['toGradeCount'] as int? ?? 0;

  bool get isPast => dueAt != null && dueAt!.isBefore(DateTime.now());

  bool get isOpen => isStaff
      ? toGradeCount > 0 || dueAt == null || !isPast
      : status == WorkStatus.pending || status.isBad;

  String get dueText => dueAt == null
      ? 'Sin fecha de entrega'
      : '${isPast ? 'Venció' : 'Entrega'} ${Dates.when(dueAt!)}';

  static List<Assignment> listFrom(dynamic json) => (json as List? ?? [])
      .map((item) => Assignment.fromJson(item as Map<String, dynamic>))
      .toList();
}

class Submission {
  final int id;
  final Person student;
  final String? body;
  final DateTime? submittedAt;
  final WorkStatus status;
  final double? score;
  final String? feedback;
  final DateTime? gradedAt;
  final Person? gradedBy;
  final List<Attachment> attachments;

  Submission.fromJson(Map<String, dynamic> json)
    : id = json['id'] as int? ?? 0,
      student = Person.fromJson(json['student'] as Map<String, dynamic>),
      body = json['body'] as String?,
      submittedAt = Dates.tryParse(json['submittedAt']),
      status = WorkStatus.parse(json['status']),
      score = (json['score'] as num?)?.toDouble(),
      feedback = json['feedback'] as String?,
      gradedAt = Dates.tryParse(json['gradedAt']),
      gradedBy = json['gradedBy'] == null
          ? null
          : Person.fromJson(json['gradedBy'] as Map<String, dynamic>),
      attachments = Attachment.listFrom(json['attachments']);

  bool get waitsForGrade => submittedAt != null && score == null;

  bool get isNewVersion => waitsForGrade && gradedBy == null && feedback?.isNotEmpty == true;
}

class AssignmentDetail extends Assignment {
  final String? instructions;
  final Person owner;
  final List<Attachment> attachments;
  final Submission? mySubmission;
  final bool canSubmit;
  final bool canManage;
  final List<Submission> submissions;

  AssignmentDetail.fromJson(super.json)
    : instructions = json['instructions'] as String?,
      owner = Person.fromJson(json['owner'] as Map<String, dynamic>),
      attachments = Attachment.listFrom(json['attachments']),
      mySubmission = json['mySubmission'] == null
          ? null
          : Submission.fromJson(json['mySubmission'] as Map<String, dynamic>),
      canSubmit = json['canSubmit'] as bool? ?? false,
      canManage = json['canManage'] as bool? ?? false,
      submissions = (json['submissions'] as List? ?? [])
          .map((item) => Submission.fromJson(item as Map<String, dynamic>))
          .toList(),
      super.fromJson();
}

class GradeCell {
  final WorkStatus status;
  final double? score;

  GradeCell.fromJson(Map<String, dynamic> json)
    : status = WorkStatus.parse(json['status']),
      score = (json['score'] as num?)?.toDouble();
}

class GradeRow {
  final Person student;
  final Map<int, GradeCell> cells;
  final double? average;

  GradeRow.fromJson(Map<String, dynamic> json)
    : student = Person.fromJson(json['student'] as Map<String, dynamic>),
      cells = (json['cells'] as Map<String, dynamic>? ?? {}).map(
        (key, value) => MapEntry(int.parse(key), GradeCell.fromJson(value as Map<String, dynamic>)),
      ),
      average = (json['average'] as num?)?.toDouble();
}

class Gradebook {
  final List<Assignment> assignments;
  final List<GradeRow> rows;

  Gradebook.fromJson(Map<String, dynamic> json)
    : assignments = Assignment.listFrom(json['assignments']),
      rows = (json['rows'] as List? ?? [])
          .map((item) => GradeRow.fromJson(item as Map<String, dynamic>))
          .toList();
}
