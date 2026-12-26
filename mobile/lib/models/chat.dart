import '../utils/dates.dart';
import 'classroom.dart';
import 'person.dart';

class Conversation {
  final int id;
  final Person person;
  final String lastMessage;
  final bool lastIsMine;
  final DateTime lastMessageAt;
  final int unread;

  Conversation.fromJson(Map<String, dynamic> json)
    : id = json['id'] as int,
      person = Person.fromJson(json['person'] as Map<String, dynamic>),
      lastMessage = json['lastMessage'] as String? ?? '',
      lastIsMine = json['lastIsMine'] as bool? ?? false,
      lastMessageAt = Dates.parse(json['lastMessageAt'] as String),
      unread = json['unread'] as int? ?? 0;
}

class Message {
  final int id;
  final int conversationId;
  final String senderId;
  final String? senderName;
  final bool isMine;
  final String? body;
  final DateTime sentAt;
  final DateTime? readAt;
  final bool deleted;
  final bool quiet;
  final List<Attachment> attachments;

  const Message({
    required this.id,
    required this.conversationId,
    required this.senderId,
    this.senderName,
    required this.isMine,
    this.body,
    required this.sentAt,
    this.readAt,
    this.deleted = false,
    this.quiet = false,
    this.attachments = const [],
  });

  Message.fromJson(Map<String, dynamic> json)
    : id = json['id'] as int,
      conversationId = json['conversationId'] as int,
      senderId = json['senderId'] as String? ?? '',
      senderName = json['senderName'] as String?,
      isMine = json['isMine'] as bool? ?? false,
      body = json['body'] as String?,
      sentAt = Dates.parse(json['sentAt'] as String),
      readAt = Dates.tryParse(json['readAt']),
      deleted = json['deleted'] as bool? ?? false,
      quiet = json['quiet'] as bool? ?? false,
      attachments = Attachment.listFrom(json['attachments']);

  Message asRead() => Message(
    id: id,
    conversationId: conversationId,
    senderId: senderId,
    isMine: isMine,
    body: body,
    sentAt: sentAt,
    readAt: readAt ?? DateTime.now(),
    deleted: deleted,
    attachments: attachments,
  );

  Message asDeleted() => Message(
    id: id,
    conversationId: conversationId,
    senderId: senderId,
    isMine: isMine,
    sentAt: sentAt,
    readAt: readAt,
    deleted: true,
  );
}

class Chat {
  final int id;
  final Person person;
  final bool canWrite;
  final bool isBlocked;
  final DateTime? opensAt;
  final String? officeHours;
  final bool hasMore;
  final List<Message> messages;

  Chat.fromJson(Map<String, dynamic> json)
    : id = json['id'] as int,
      person = Person.fromJson(json['person'] as Map<String, dynamic>),
      canWrite = json['canWrite'] as bool? ?? false,
      isBlocked = json['isBlocked'] as bool? ?? false,
      opensAt = Dates.tryParse(json['opensAt']),
      officeHours = json['officeHours'] as String?,
      hasMore = json['hasMore'] as bool? ?? false,
      messages = (json['messages'] as List? ?? [])
          .map((item) => Message.fromJson(item as Map<String, dynamic>))
          .toList();
}

class Contact {
  final Person person;
  final Role role;
  final String classes;

  Contact.fromJson(Map<String, dynamic> json)
    : person = Person.fromJson(json['person'] as Map<String, dynamic>),
      role = Role.parse(json['role']),
      classes = json['classes'] as String? ?? '';
}

class Profile {
  final Person person;
  final bool isTeacher;
  final String? nickName;
  final String? bio;
  final String? officeHours;
  final List<ClassCard> sharedClasses;
  final bool isMe;
  final bool isBlocked;
  final bool canMessage;

  Profile.fromJson(Map<String, dynamic> json)
    : person = Person.fromJson(json['person'] as Map<String, dynamic>),
      isTeacher = json['kind'] == 'teacher',
      nickName = json['nickName'] as String?,
      bio = json['bio'] as String?,
      officeHours = json['officeHours'] as String?,
      sharedClasses = ClassCard.listFrom(json['sharedClasses']),
      isMe = json['isMe'] as bool? ?? false,
      isBlocked = json['isBlocked'] as bool? ?? false,
      canMessage = json['canMessage'] as bool? ?? false;
}
