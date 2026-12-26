import 'package:cross_file/cross_file.dart';

import '../models/assignment.dart';
import '../models/chat.dart';
import '../models/classroom.dart';
import '../models/notice.dart';
import '../models/person.dart';
import '../models/post.dart';
import '../models/quiz.dart';
import '../models/session.dart';
import 'api_client.dart';

typedef Json = Map<String, dynamic>;

class ApiService {
  final ApiClient client;

  const ApiService(this.client);

  Future<Site> getSite() async => Site.fromJson(await client.anonymous('GET', 'site') as Json);

  Future<Session> login({required String email, required String password, String? code}) =>
      client.open('session', {'email': email, 'password': password, 'code': code});

  Future<Session> register({
    required bool isTeacher,
    required String firstName,
    required String lastName,
    required String email,
    required String password,
    required bool acceptTerms,
    String? timeZoneId,
    String? code,
  }) => client.open('session/register', {
    'kind': isTeacher ? 'teacher' : 'student',
    'firstName': firstName,
    'lastName': lastName,
    'email': email,
    'password': password,
    'acceptTerms': acceptTerms,
    'timeZoneId': timeZoneId,
    'code': code,
  });

  Future<void> forgotPassword(String email) =>
      client.anonymous('POST', 'session/forgot', {'email': email});

  Future<void> logout() =>
      client.post('session/close', body: {'refreshToken': client.refreshToken});

  Future<Session> changePassword({
    required String oldPassword,
    required String newPassword,
    required String confirm,
  }) async {
    final json = await client.put(
      'me/password',
      body: {'oldPassword': oldPassword, 'newPassword': newPassword, 'confirm': confirm},
    );
    return client.use(Session.fromJson(json as Json));
  }

  Future<Account> getAccount() async => Account.fromJson(await client.get('me') as Json);

  Future<Account> updateProfile({
    required String name,
    required String lastname,
    required String nickName,
    required String bio,
    required bool isTeacher,
  }) async => Account.fromJson(
    await client.put(
      'me',
      body: {
        'name': name,
        'lastname': lastname,
        'nickName': nickName,
        'bio': bio,
        'kind': isTeacher ? 'teacher' : 'student',
      },
    ) as Json,
  );

  Future<Account> updateHours({
    required bool enabled,
    required String from,
    required String to,
    required List<int> days,
    String? timeZoneId,
  }) async => Account.fromJson(
    await client.put(
      'me/hours',
      body: {'enabled': enabled, 'from': from, 'to': to, 'days': days, 'timeZoneId': timeZoneId},
    ) as Json,
  );

  Future<Account> setPicture(XFile picture) async => Account.fromJson(
    await client.upload('me/picture', fileField: 'picture', files: [picture]) as Json,
  );

  Future<Account> removePicture() async =>
      Account.fromJson(await client.delete('me/picture') as Json);

  Future<void> addPhone(String installationId) =>
      client.postQuietly('me/phone', body: {'installationId': installationId});

  Future<void> removePhone(String installationId) =>
      client.postQuietly('me/phone/remove', body: {'installationId': installationId});

  Future<void> sendConfirmation() => client.post('me/confirmation');

  Future<void> deleteAccount(String password) =>
      client.post('me/delete', body: {'password': password});

  Future<Today> getToday() async => Today.fromJson(await client.get('today') as Json);

  Future<Counters> getCounters() async => Counters.fromJson(await client.get('counters') as Json);

  Future<List<ClassCard>> getClasses() async => ClassCard.listFrom(await client.get('classes'));

  Future<List<ClassType>> getClassTypes() async => (await client.get('classes/types') as List)
      .map((item) => ClassType.fromJson(item as Json))
      .toList();

  Future<ClassDetail> getClass(int id) async =>
      ClassDetail.fromJson(await client.get('classes/$id') as Json);

  Future<ClassDetail> saveClass(int? id, Json form) async {
    final json = id == null
        ? await client.post('classes', body: form)
        : await client.put('classes/$id', body: form);
    return ClassDetail.fromJson(json as Json);
  }

  Future<ClassDetail> muteClass(int id, bool muted) async =>
      ClassDetail.fromJson(await client.post('classes/$id/mute', query: {'muted': muted}) as Json);

  Future<ClassDetail> archiveClass(int id, bool archived) async => ClassDetail.fromJson(
    await client.post('classes/$id/archive', query: {'archived': archived}) as Json,
  );

  Future<ClassDetail> changeCode(int id) async =>
      ClassDetail.fromJson(await client.post('classes/$id/code') as Json);

  Future<void> leaveClass(int id) => client.post('classes/$id/leave');

  Future<List<Member>> getMembers(int classId) async =>
      Member.listFrom(await client.get('classes/$classId/members'));

  Future<List<Member>> changeMember(int classId, int memberId, String change, {Role? role}) async =>
      Member.listFrom(
        await client.post(
          'classes/$classId/members/$memberId/$change',
          query: {'role': role?.name},
        ),
      );

  Future<Gradebook> getGrades(int classId) async =>
      Gradebook.fromJson(await client.get('classes/$classId/grades') as Json);

  Future<ClassPreview> previewClass(String code) async {
    final path = 'join/${Uri.encodeComponent(code)}';
    final json = client.refreshToken == null
        ? await client.anonymous('GET', path)
        : await client.get(path);
    return ClassPreview.fromJson(json as Json);
  }

  Future<JoinAnswer> joinClass(String code) async =>
      JoinAnswer.fromJson(await client.post('join/${Uri.encodeComponent(code)}') as Json);

  Future<List<Post>> getPosts(int? classId, {int? before}) async =>
      Post.listFrom(await client.get(_wall(classId), query: {'before': before}));

  Future<Post> getPost(int id) async => Post.fromJson(await client.get('posts/$id') as Json);

  Future<Post> createPost({
    int? classId,
    required String title,
    required String body,
    required PostKind kind,
    List<XFile> files = const [],
  }) async => Post.fromJson(
    await client.upload(
      _wall(classId),
      fields: {'Name': title, 'Body': body, 'Kind': kind.name},
      files: files,
    ) as Json,
  );

  Future<Post> updatePost(
    int id, {
    required String title,
    required String body,
    required PostKind kind,
  }) async => Post.fromJson(
    await client.put('posts/$id', body: {'name': title, 'body': body, 'kind': kind.name}) as Json,
  );

  Future<void> deletePost(int id) => client.delete('posts/$id');

  Future<Post> pinPost(int id) async => Post.fromJson(await client.post('posts/$id/pin') as Json);

  Future<Post> react(int postId, ReactionType type) async => Post.fromJson(
    await client.post('posts/$postId/reaction', query: {'type': type.name}) as Json,
  );

  Future<Readers> getReaders(int postId) async =>
      Readers.fromJson(await client.get('posts/$postId/readers') as Json);

  Future<Comment> addComment(int postId, String body) async =>
      Comment.fromJson(await client.post('posts/$postId/comments', body: {'body': body}) as Json);

  Future<Comment> updateComment(int id, String body) async =>
      Comment.fromJson(await client.put('comments/$id', body: {'body': body}) as Json);

  Future<void> deleteComment(int id) => client.delete('comments/$id');

  Future<List<Assignment>> getAssignments(int classId) async =>
      Assignment.listFrom(await client.get('classes/$classId/assignments'));

  Future<AssignmentDetail> getAssignment(int id) async =>
      AssignmentDetail.fromJson(await client.get('assignments/$id') as Json);

  Future<AssignmentDetail> saveAssignment({
    int? id,
    required int classId,
    required String name,
    required String instructions,
    required DateTime? dueAt,
    required double maxScore,
    required bool allowLate,
    List<String> keep = const [],
    List<XFile> files = const [],
  }) async => AssignmentDetail.fromJson(
    await client.upload(
      id == null ? 'classes/$classId/assignments' : 'assignments/$id',
      method: id == null ? 'POST' : 'PUT',
      fields: {
        'Name': name,
        'Instructions': instructions,
        'DueAt': dueAt?.toUtc().toIso8601String(),
        'MaxScore': '$maxScore',
        'AllowLate': '$allowLate',
        ..._indexed('keep', keep),
      },
      files: files,
    ) as Json,
  );

  Future<void> deleteAssignment(int id) => client.delete('assignments/$id');

  Future<AssignmentDetail> submit(
    int assignmentId, {
    required String body,
    List<String> keep = const [],
    List<XFile> files = const [],
  }) async => AssignmentDetail.fromJson(
    await client.upload(
      'assignments/$assignmentId/submission',
      fields: {'Body': body, ..._indexed('KeepFiles', keep)},
      files: files,
    ) as Json,
  );

  Future<AssignmentDetail> grade(
    int assignmentId,
    String studentId, {
    double? score,
    required String feedback,
    bool giveBack = false,
  }) async => AssignmentDetail.fromJson(
    await client.post(
      'assignments/$assignmentId/submissions/$studentId',
      body: {'score': score, 'feedback': feedback, 'return': giveBack},
    ) as Json,
  );

  Future<List<Quiz>> getQuizzes(int classId) async =>
      Quiz.listFrom(await client.get('classes/$classId/quizzes'));

  Future<Quiz> getQuiz(int id) async => Quiz.fromJson(await client.get('quizzes/$id') as Json);

  Future<QuizDraft> getQuizForm(int id) async =>
      QuizDraft.fromJson(await client.get('quizzes/$id/form') as Json);

  Future<QuizReport> getQuizReport(int id) async =>
      QuizReport.fromJson(await client.get('quizzes/$id/report') as Json);

  Future<Quiz> saveQuiz(int? id, int classId, QuizDraft draft) async {
    final json = id == null
        ? await client.post('classes/$classId/quizzes', body: draft.toJson())
        : await client.put('quizzes/$id', body: draft.toJson());
    return Quiz.fromJson(json as Json);
  }

  Future<Quiz> publishQuiz(int id, bool published) async => Quiz.fromJson(
    await client.post('quizzes/$id/publish', query: {'published': published}) as Json,
  );

  Future<void> deleteQuiz(int id) => client.delete('quizzes/$id');

  Future<void> startLive(int id) => client.post('quizzes/$id/live');

  Future<Attempt> startAttempt(int quizId) async =>
      Attempt.fromJson(await client.post('quizzes/$quizId/attempts') as Json);

  Future<Attempt> getAttempt(int id) async =>
      Attempt.fromJson(await client.get('attempts/$id') as Json);

  Future<void> answer(int attemptId, int questionId, int optionId) => client.post(
    'attempts/$attemptId/answers',
    query: {'questionId': questionId, 'optionId': optionId},
  );

  Future<Attempt> finishAttempt(int id) async =>
      Attempt.fromJson(await client.post('attempts/$id/finish') as Json);

  Future<List<Conversation>> getConversations() async => (await client.get('chats') as List)
      .map((item) => Conversation.fromJson(item as Json))
      .toList();

  Future<List<Contact>> getContacts() async =>
      (await client.get('contacts') as List).map((item) => Contact.fromJson(item as Json)).toList();

  Future<Chat> getChat(int id, {int? before}) async =>
      Chat.fromJson(await client.get('chats/$id', query: {'before': before}) as Json);

  Future<int> openChat(String userId) async =>
      (await client.post('chats/with/$userId') as Json)['id'] as int;

  Future<Message> sendMessage(int chatId, String body, List<XFile> files) async => Message.fromJson(
    await client.upload('chats/$chatId/messages', fields: {'Body': body}, files: files) as Json,
  );

  Future<void> readChat(int id) => client.post('chats/$id/read');

  Future<void> deleteMessage(int id) => client.delete('messages/$id');

  Future<Profile> getProfile(String id) async =>
      Profile.fromJson(await client.get('people/$id') as Json);

  Future<void> block(String id) => client.post('people/$id/block');

  Future<void> unblock(String id) => client.delete('people/$id/block');

  Future<void> report(String target, String targetId, String reason) =>
      client.post('reports', body: {'target': target, 'targetId': targetId, 'reason': reason});

  Future<List<Notice>> getNotices({int? before}) async =>
      (await client.get('notifications', query: {'before': before}) as List)
          .map((item) => Notice.fromJson(item as Json))
          .toList();

  Future<void> readNotices() => client.post('notifications/read');

  Future<void> readNotice(int id) => client.post('notifications/$id/read');

  Future<Uri> getFileLink(Attachment file) async {
    final json = await client.post('files/${file.key}/ticket') as Json;
    return Uri.parse(json['url'] as String);
  }

  static String _wall(int? classId) => classId == null ? 'community' : 'classes/$classId/posts';

  static Map<String, String> _indexed(String name, List<String> values) => {
    for (var i = 0; i < values.length; i++) '$name[$i]': values[i],
  };
}
