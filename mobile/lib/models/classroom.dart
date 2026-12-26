import '../utils/dates.dart';
import 'assignment.dart';
import 'person.dart';
import 'post.dart';
import 'quiz.dart';

enum Role {
  admin('Docente'),
  moderator('Asistente'),
  publisher('Estudiante'),
  consultant('Oyente');

  final String label;

  const Role(this.label);

  bool get isStaff => this == admin || this == moderator;

  static Role parse(dynamic value) =>
      Role.values.firstWhere((r) => r.name == value, orElse: () => publisher);
}

class ClassCard {
  final int id;
  final String name;
  final String? section;
  final String color;
  final int pattern;
  final bool archived;
  final Role role;
  final Person owner;
  final int studentCount;
  final int pendingCount;
  final int unreadCount;
  final int requestCount;

  const ClassCard({
    required this.id,
    required this.name,
    this.section,
    required this.color,
    required this.pattern,
    required this.archived,
    required this.role,
    required this.owner,
    required this.studentCount,
    required this.pendingCount,
    required this.unreadCount,
    required this.requestCount,
  });

  bool get isStaff => role.isStaff;

  ClassCard.fromJson(Map<String, dynamic> json)
    : id = json['id'] as int,
      name = json['name'] as String? ?? '',
      section = json['section'] as String?,
      color = json['color'] as String? ?? 'azul',
      pattern = json['pattern'] as int? ?? 0,
      archived = json['archived'] as bool? ?? false,
      role = Role.parse(json['role']),
      owner = Person.fromJson(json['owner'] as Map<String, dynamic>),
      studentCount = json['studentCount'] as int? ?? 0,
      pendingCount = json['pendingCount'] as int? ?? 0,
      unreadCount = json['unreadCount'] as int? ?? 0,
      requestCount = json['requestCount'] as int? ?? 0;

  static List<ClassCard> listFrom(dynamic json) => (json as List? ?? [])
      .map((item) => ClassCard.fromJson(item as Map<String, dynamic>))
      .toList();
}

class ClassDetail extends ClassCard {
  final String? description;
  final String? type;
  final String? code;
  final bool codeEnabled;
  final bool requireApproval;
  final bool studentsCanPost;
  final bool studentsCanMessage;
  final bool muted;
  final bool isOwner;
  final bool canPost;
  final bool canWrite;
  final bool canManage;
  final String? inviteUrl;

  ClassDetail.fromJson(super.json)
    : description = json['description'] as String?,
      type = json['type'] as String?,
      code = json['code'] as String?,
      codeEnabled = json['codeEnabled'] as bool? ?? false,
      requireApproval = json['requireApproval'] as bool? ?? false,
      studentsCanPost = json['studentsCanPost'] as bool? ?? false,
      studentsCanMessage = json['studentsCanMessage'] as bool? ?? false,
      muted = json['muted'] as bool? ?? false,
      isOwner = json['isOwner'] as bool? ?? false,
      canPost = json['canPost'] as bool? ?? false,
      canWrite = json['canWrite'] as bool? ?? false,
      canManage = json['canManage'] as bool? ?? false,
      inviteUrl = json['inviteUrl'] as String?,
      super.fromJson();
}

class ClassPreview {
  final int id;
  final String name;
  final String? section;
  final String color;
  final int pattern;
  final String code;
  final Person owner;
  final int studentCount;
  final bool requireApproval;
  final bool isMember;
  final bool isPending;

  ClassPreview.fromJson(Map<String, dynamic> json)
    : id = json['id'] as int,
      name = json['name'] as String? ?? '',
      section = json['section'] as String?,
      color = json['color'] as String? ?? 'azul',
      pattern = json['pattern'] as int? ?? 0,
      code = json['code'] as String? ?? '',
      owner = Person.fromJson(json['owner'] as Map<String, dynamic>),
      studentCount = json['studentCount'] as int? ?? 0,
      requireApproval = json['requireApproval'] as bool? ?? false,
      isMember = json['isMember'] as bool? ?? false,
      isPending = json['isPending'] as bool? ?? false;
}

class ClassType {
  final int id;
  final String name;

  ClassType.fromJson(Map<String, dynamic> json)
    : id = json['id'] as int,
      name = json['name'] as String? ?? '';
}

class Member {
  final int id;
  final Person person;
  final Role role;
  final bool isOwner;
  final bool pending;
  final bool banned;
  final DateTime since;
  final bool canMessage;
  final bool isMe;

  Member.fromJson(Map<String, dynamic> json)
    : id = json['id'] as int,
      person = Person.fromJson(json['person'] as Map<String, dynamic>),
      role = Role.parse(json['role']),
      isOwner = json['isOwner'] as bool? ?? false,
      pending = json['pending'] as bool? ?? false,
      banned = json['banned'] as bool? ?? false,
      since = Dates.parse(json['since'] as String),
      canMessage = json['canMessage'] as bool? ?? false,
      isMe = json['isMe'] as bool? ?? false;

  static List<Member> listFrom(dynamic json) =>
      (json as List? ?? []).map((item) => Member.fromJson(item as Map<String, dynamic>)).toList();
}

class Today {
  final bool isTeacher;
  final bool hasClasses;
  final List<ClassCard> classes;
  final List<ClassPreview> waiting;
  final List<Assignment> pending;
  final List<Assignment> toGrade;
  final List<Quiz> quizzes;
  final List<Post> news;

  Today.fromJson(Map<String, dynamic> json)
    : isTeacher = json['isTeacher'] as bool? ?? false,
      hasClasses = json['hasClasses'] as bool? ?? false,
      classes = ClassCard.listFrom(json['groups']),
      waiting = (json['waiting'] as List? ?? [])
          .map((item) => ClassPreview.fromJson(item as Map<String, dynamic>))
          .toList(),
      pending = Assignment.listFrom(json['pending']),
      toGrade = Assignment.listFrom(json['toGrade']),
      quizzes = Quiz.listFrom(json['quizzes']),
      news = Post.listFrom(json['news']);
}
