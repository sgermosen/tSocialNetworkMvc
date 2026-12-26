import 'dart:convert';
import 'dart:io';

const paths = [
  'site',
  'today',
  'counters',
  'classes',
  'classes/types',
  'classes/1',
  'classes/1/posts',
  'classes/1/assignments',
  'classes/1/quizzes',
  'classes/1/members',
  'classes/1/grades',
  'classes/2',
  'posts/1',
  'posts/1/readers',
  'community',
  'quizzes/1',
  'quizzes/1/form',
  'quizzes/1/report',
  'chats',
  'chats/1',
  'contacts',
  'notifications',
  'me',
];

Future<void> main(List<String> args) async {
  final server = args.isEmpty ? 'http://localhost:5080' : args.first;
  final password = Platform.environment['TETAS_DEMO_PASSWORD'];
  if (password == null) {
    stderr.writeln('Falta la variable TETAS_DEMO_PASSWORD.');
    exitCode = 1;
    return;
  }

  final http = HttpClient();
  Future<(int, dynamic)> call(String method, String path, {Object? body, String? token}) async {
    final request = await http.openUrl(method, Uri.parse('$server/api/v1/$path'));
    if (token != null) {
      request.headers.set('Authorization', 'Bearer $token');
    }
    if (body != null) {
      request.headers.contentType = ContentType.json;
      request.add(utf8.encode(jsonEncode(body)));
    }
    final response = await request.close();
    final text = await utf8.decodeStream(response);
    return (response.statusCode, text.isEmpty ? null : jsonDecode(text));
  }

  for (final who in ['marta', 'leo']) {
    final (_, session) = await call(
      'POST',
      'session',
      body: {'email': '$who@ejemplo.test', 'password': password},
    );
    final token = session['accessToken'] as String;
    final answers = <String, dynamic>{
      'session': {...session as Map, 'accessToken': 'llave', 'refreshToken': 'renovar'},
    };
    final works = (await call('GET', 'classes/1/assignments', token: token)).$2 as List;
    final all = [
      ...paths,
      'join/${(await call('GET', 'classes/2', token: token)).$2['code'] ?? 'K7M2QX'}',
      for (final work in works) 'assignments/${work['id']}',
      'people/${session['account']['person']['id']}',
    ];
    for (final path in all) {
      final (status, json) = await call('GET', path, token: token);
      if (status == 200) {
        answers[path] = json;
      }
    }
    final file = File('test/fixtures/$who.json');
    await file.parent.create(recursive: true);
    await file.writeAsString('${const JsonEncoder.withIndent(' ').convert(answers)}\n');
    stdout.writeln('$who: ${answers.length} respuestas');
  }
  http.close();
}
