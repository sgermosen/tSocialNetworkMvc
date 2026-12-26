import 'person.dart';

class Account {
  final Person person;
  final String email;
  final bool emailConfirmed;
  final bool canSendMail;
  final String name;
  final String lastname;
  final String? nickName;
  final String? bio;
  final bool isTeacher;
  final OfficeHours hours;
  final String zoneId;
  final List<Person> blocked;
  final Map<String, dynamic> raw;

  const Account({
    required this.person,
    required this.email,
    required this.emailConfirmed,
    required this.canSendMail,
    required this.name,
    required this.lastname,
    this.nickName,
    this.bio,
    required this.isTeacher,
    required this.hours,
    required this.zoneId,
    required this.blocked,
    required this.raw,
  });

  factory Account.fromJson(Map<String, dynamic> json) {
    final profile = json['profile'] as Map<String, dynamic>;
    return Account(
      person: Person.fromJson(json['person'] as Map<String, dynamic>),
      email: json['email'] as String? ?? '',
      emailConfirmed: json['emailConfirmed'] as bool? ?? true,
      canSendMail: json['canSendMail'] as bool? ?? false,
      name: profile['name'] as String? ?? '',
      lastname: profile['lastname'] as String? ?? '',
      nickName: profile['nickName'] as String?,
      bio: profile['bio'] as String?,
      isTeacher: profile['kind'] == 'teacher',
      hours: OfficeHours.fromJson(json['hours'] as Map<String, dynamic>),
      zoneId: json['zoneId'] as String? ?? '',
      blocked: Person.listFrom(json['blocked']),
      raw: json,
    );
  }
}

class OfficeHours {
  final bool enabled;
  final String from;
  final String to;
  final List<int> days;

  const OfficeHours({
    required this.enabled,
    required this.from,
    required this.to,
    required this.days,
  });

  factory OfficeHours.fromJson(Map<String, dynamic> json) => OfficeHours(
    enabled: json['enabled'] as bool? ?? false,
    from: json['from'] as String? ?? '08:00',
    to: json['to'] as String? ?? '18:00',
    days: (json['days'] as List? ?? []).cast<int>(),
  );
}

class Session {
  final String accessToken;
  final int expiresIn;
  final String refreshToken;
  final Account account;
  final JoinAnswer? joined;

  const Session({
    required this.accessToken,
    required this.expiresIn,
    required this.refreshToken,
    required this.account,
    this.joined,
  });

  factory Session.fromJson(Map<String, dynamic> json) => Session(
    accessToken: json['accessToken'] as String,
    expiresIn: json['expiresIn'] as int? ?? 3600,
    refreshToken: json['refreshToken'] as String,
    account: Account.fromJson(json['account'] as Map<String, dynamic>),
    joined: json['joined'] == null
        ? null
        : JoinAnswer.fromJson(json['joined'] as Map<String, dynamic>),
  );
}

class JoinAnswer {
  final String status;
  final int groupId;
  final String? groupName;
  final String? message;

  const JoinAnswer({required this.status, required this.groupId, this.groupName, this.message});

  bool get isInside => status == 'joined' || status == 'alreadyMember';

  bool get isPending => status == 'pending';

  factory JoinAnswer.fromJson(Map<String, dynamic> json) => JoinAnswer(
    status: json['status'] as String,
    groupId: json['groupId'] as int? ?? 0,
    groupName: json['groupName'] as String?,
    message: json['message'] as String?,
  );
}

class Site {
  final String name;
  final String url;
  final String? contactEmail;
  final bool canSendMail;
  final bool community;
  final bool phoneNotices;

  const Site({
    required this.name,
    required this.url,
    this.contactEmail,
    required this.canSendMail,
    required this.community,
    required this.phoneNotices,
  });

  factory Site.fromJson(Map<String, dynamic> json) => Site(
    name: json['name'] as String? ?? '',
    url: json['url'] as String? ?? '',
    contactEmail: json['contactEmail'] as String?,
    canSendMail: json['canSendMail'] as bool? ?? false,
    community: json['community'] as bool? ?? false,
    phoneNotices: json['phoneNotices'] as bool? ?? false,
  );
}

class Counters {
  final int messages;
  final int notifications;

  const Counters({this.messages = 0, this.notifications = 0});

  factory Counters.fromJson(Map<String, dynamic> json) => Counters(
    messages: json['messages'] as int? ?? 0,
    notifications: json['notifications'] as int? ?? 0,
  );
}
