import 'dart:convert';
import 'dart:io';

import 'package:http/http.dart' as http;
import 'package:http/testing.dart';

class FakeServer {
  final Map<String, dynamic> _answers;
  final Map<String, (int, Object?)> _changes = {};
  final List<http.Request> requests = [];
  bool offline = false;

  late final http.Client client = MockClient(_answer);

  FakeServer._(this._answers);

  factory FakeServer.of(String who) => FakeServer._(
    jsonDecode(File('test/fixtures/$who.json').readAsStringSync()) as Map<String, dynamic>,
  );

  Map<String, dynamic> get session => _answers['session'] as Map<String, dynamic>;

  String get invitation => _answers.keys.firstWhere((path) => path.startsWith('join/'));

  T copy<T>(String path) => jsonDecode(jsonEncode(_answers[path])) as T;

  void on(String method, String path, Object? answer, [int status = 200]) =>
      _changes['$method $path'] = (status, answer);

  void fail(String method, String path, int status, String message) =>
      on(method, path, {'message': message}, status);

  List<http.Request> sent(String method, String path) =>
      requests.where((r) => r.method == method && _pathOf(r) == path).toList();

  static String _pathOf(http.Request request) => request.url.path.replaceFirst('/api/v1/', '');

  Future<http.Response> _answer(http.Request request) async {
    if (offline) {
      throw http.ClientException('Sin conexión', request.url);
    }
    requests.add(request);
    final path = _pathOf(request);
    final change = _changes['${request.method} $path'];
    if (change != null) {
      return _reply(change.$1, change.$2);
    }
    if (path == 'session/refresh') {
      return _reply(200, session);
    }
    if (request.method == 'GET' && _answers.containsKey(path)) {
      return _reply(200, _answers[path]);
    }
    return request.method == 'GET'
        ? _reply(404, {'message': 'Eso ya no existe o no tienes acceso.'})
        : _reply(204, null);
  }

  http.Response _reply(int status, Object? body) => http.Response.bytes(
    body == null ? const [] : utf8.encode(jsonEncode(body)),
    status,
    headers: {'content-type': 'application/json; charset=utf-8'},
  );
}
