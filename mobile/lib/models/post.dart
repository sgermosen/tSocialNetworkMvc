import '../utils/dates.dart';
import 'person.dart';

enum PostKind {
  general(null),
  announcement('Aviso'),
  material('Material'),
  question('Pregunta');

  final String? label;

  const PostKind(this.label);

  static PostKind parse(dynamic value) =>
      PostKind.values.firstWhere((k) => k.name == value, orElse: () => general);
}

enum ReactionType {
  like('👍', 'Entendido'),
  love('❤️', 'Me encanta'),
  insightful('💡', 'Me sirvió'),
  celebrate('🎉', '¡Bravo!'),
  curious('🤔', 'Tengo dudas');

  final String emoji;
  final String label;

  const ReactionType(this.emoji, this.label);

  static ReactionType parse(dynamic value) =>
      ReactionType.values.firstWhere((r) => r.name == value, orElse: () => like);
}

class ReactionCount {
  final ReactionType type;
  final int count;
  final bool mine;

  ReactionCount.fromJson(Map<String, dynamic> json)
    : type = ReactionType.parse(json['type']),
      count = json['count'] as int? ?? 0,
      mine = json['mine'] as bool? ?? false;

  static List<ReactionCount> listFrom(dynamic json) => (json as List? ?? [])
      .map((item) => ReactionCount.fromJson(item as Map<String, dynamic>))
      .toList();
}

class Comment {
  final int id;
  final int postId;
  final Person owner;
  final bool ownerIsStaff;
  final String body;
  final DateTime date;
  final bool edited;
  final bool isMine;
  final bool canDelete;

  Comment.fromJson(Map<String, dynamic> json)
    : id = json['id'] as int,
      postId = json['postId'] as int,
      owner = Person.fromJson(json['owner'] as Map<String, dynamic>),
      ownerIsStaff = json['ownerIsStaff'] as bool? ?? false,
      body = json['body'] as String? ?? '',
      date = Dates.parse(json['date'] as String),
      edited = json['updatedDate'] != null,
      isMine = json['isMine'] as bool? ?? false,
      canDelete = json['canDelete'] as bool? ?? false;
}

class Post {
  final int id;
  final int? classId;
  final String? className;
  final String? classColor;
  final Person owner;
  final bool ownerIsStaff;
  final String? title;
  final String? body;
  final PostKind kind;
  final bool pinned;
  final DateTime date;
  final bool edited;
  final List<Attachment> attachments;
  List<ReactionCount> reactions;
  int commentCount;
  List<Comment> comments;
  final int readCount;
  final int audienceCount;
  final bool isNew;
  final bool isMine;
  final bool canEdit;
  final bool canDelete;
  final bool canPin;
  final bool canComment;
  final bool showReads;

  Post.fromJson(Map<String, dynamic> json)
    : id = json['id'] as int,
      classId = json['groupId'] as int?,
      className = json['groupName'] as String?,
      classColor = json['groupColor'] as String?,
      owner = Person.fromJson(json['owner'] as Map<String, dynamic>),
      ownerIsStaff = json['ownerIsStaff'] as bool? ?? false,
      title = json['title'] as String?,
      body = json['body'] as String?,
      kind = PostKind.parse(json['kind']),
      pinned = json['pinned'] as bool? ?? false,
      date = Dates.parse(json['date'] as String),
      edited = json['updatedDate'] != null,
      attachments = Attachment.listFrom(json['attachments']),
      reactions = ReactionCount.listFrom(json['reactions']),
      commentCount = json['commentCount'] as int? ?? 0,
      comments = (json['comments'] as List? ?? [])
          .map((item) => Comment.fromJson(item as Map<String, dynamic>))
          .toList(),
      readCount = json['readCount'] as int? ?? 0,
      audienceCount = json['audienceCount'] as int? ?? 0,
      isNew = json['isNew'] as bool? ?? false,
      isMine = json['isMine'] as bool? ?? false,
      canEdit = json['canEdit'] as bool? ?? false,
      canDelete = json['canDelete'] as bool? ?? false,
      canPin = json['canPin'] as bool? ?? false,
      canComment = json['canComment'] as bool? ?? false,
      showReads = json['showReads'] as bool? ?? false;

  static List<Post> listFrom(dynamic json) =>
      (json as List? ?? []).map((item) => Post.fromJson(item as Map<String, dynamic>)).toList();
}

class Readers {
  final List<Person> read;
  final List<Person> unread;

  Readers.fromJson(Map<String, dynamic> json)
    : read = Person.listFrom(json['read']),
      unread = Person.listFrom(json['unread']);
}
