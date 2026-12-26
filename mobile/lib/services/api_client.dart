import 'dart:async';
import 'dart:convert';

import 'package:cross_file/cross_file.dart';
import 'package:flutter/foundation.dart';
import 'package:http/http.dart' as http;

import '../models/session.dart';

class ApiException implements Exception {
  final String message;
  final int? statusCode;

  const ApiException(this.message, [this.statusCode]);

  bool get isOffline => statusCode == null;

  bool get isGone => statusCode == 404 || statusCode == 403;

  @override
  String toString() => message;
}

class ApiClient {
  static const _offline = ApiException('No hay conexión. Revisa tu internet e inténtalo otra vez.');

  final http.Client _http;
  final ValueNotifier<int> changes = ValueNotifier(0);

  String server;
  String? refreshToken;
  String? _accessToken;
  DateTime _expiresAt = DateTime(2000);
  Future<void>? _refreshing;

  Future<void> Function(Session session)? onSession;
  void Function()? onSessionLost;

  ApiClient(this.server, {http.Client? client}) : _http = client ?? http.Client();

  Map<String, String> get imageHeaders =>
      _accessToken == null ? const {} : {'Authorization': 'Bearer $_accessToken'};

  Uri url(String path, [Map<String, Object?>? query]) {
    final values = {
      for (final entry in (query ?? const {}).entries)
        if (entry.value != null) entry.key: '${entry.value}',
    };
    final uri = Uri.parse(path.startsWith('/') ? '$server$path' : '$server/api/v1/$path');
    return values.isEmpty ? uri : uri.replace(queryParameters: values);
  }

  Future<dynamic> get(String path, {Map<String, Object?>? query}) =>
      _authorized(() => _json('GET', path, null, query));

  Future<dynamic> post(String path, {Object? body, Map<String, Object?>? query}) =>
      _change(() => _json('POST', path, body, query));

  Future<dynamic> postQuietly(String path, {Object? body}) =>
      _authorized(() => _json('POST', path, body, null));

  Future<dynamic> put(String path, {Object? body}) => _change(() => _json('PUT', path, body, null));

  Future<dynamic> delete(String path) => _change(() => _json('DELETE', path, null, null));

  Future<dynamic> upload(
    String path, {
    String method = 'POST',
    String fileField = 'files',
    Map<String, String?> fields = const {},
    List<XFile> files = const [],
  }) async {
    final contents = <Uint8List>[];
    for (final file in files) {
      contents.add(await file.readAsBytes());
    }

    return _change(() {
      final request = http.MultipartRequest(method, url(path));
      fields.forEach((name, value) {
        if (value != null) {
          request.fields[name] = value;
        }
      });
      for (var i = 0; i < files.length; i++) {
        request.files.add(
          http.MultipartFile.fromBytes(fileField, contents[i], filename: files[i].name),
        );
      }
      return request;
    }, timeout: const Duration(minutes: 5));
  }

  Future<Session> open(String path, Map<String, Object?> body) async {
    final json = await _send(_json('POST', path, body, null));
    return use(Session.fromJson(json as Map<String, dynamic>));
  }

  Future<dynamic> anonymous(String method, String path, [Object? body]) =>
      _send(_json(method, path, body, null));

  Future<Session> use(Session session) async {
    _accessToken = session.accessToken;
    _expiresAt = DateTime.now().add(Duration(seconds: session.expiresIn - 60));
    refreshToken = session.refreshToken;
    await onSession?.call(session);
    return session;
  }

  void forget() {
    _accessToken = null;
    refreshToken = null;
    _expiresAt = DateTime(2000);
  }

  Future<String> freshToken() async {
    if (_accessToken == null || DateTime.now().isAfter(_expiresAt)) {
      await refresh();
    }
    return _accessToken ?? '';
  }

  Future<void> refresh() {
    return _refreshing ??= _refresh().whenComplete(() => _refreshing = null);
  }

  Future<void> _refresh() async {
    final token = refreshToken;
    if (token == null) {
      onSessionLost?.call();
      throw const ApiException('Tu sesión terminó. Entra otra vez.', 401);
    }

    try {
      await open('session/refresh', {'refreshToken': token});
    } on ApiException catch (error) {
      if (error.statusCode == 401) {
        forget();
        onSessionLost?.call();
      }
      rethrow;
    }
  }

  http.Request _json(String method, String path, Object? body, Map<String, Object?>? query) {
    final request = http.Request(method, url(path, query));
    if (body != null) {
      request.headers['Content-Type'] = 'application/json; charset=utf-8';
      request.body = jsonEncode(body);
    }
    return request;
  }

  Future<dynamic> _change(
    http.BaseRequest Function() build, {
    Duration timeout = const Duration(seconds: 25),
  }) async {
    final result = await _authorized(build, timeout: timeout);
    changes.value++;
    return result;
  }

  Future<dynamic> _authorized(
    http.BaseRequest Function() build, {
    Duration timeout = const Duration(seconds: 25),
  }) async {
    final token = await freshToken();
    try {
      return await _send(build()..headers['Authorization'] = 'Bearer $token', timeout);
    } on ApiException catch (error) {
      if (error.statusCode != 401) {
        rethrow;
      }
    }

    if (_accessToken == token) {
      await refresh();
    }
    return _send(build()..headers.addAll(imageHeaders), timeout);
  }

  Future<dynamic> _send(
    http.BaseRequest request, [
    Duration timeout = const Duration(seconds: 25),
  ]) async {
    final http.Response response;
    request.headers['Accept'] = 'application/json';
    try {
      final streamed = await _http.send(request).timeout(timeout);
      response = await http.Response.fromStream(streamed).timeout(timeout);
    } on TimeoutException {
      throw _offline;
    } on Exception {
      throw _offline;
    }

    final text = utf8.decode(response.bodyBytes, allowMalformed: true);
    if (response.statusCode >= 200 && response.statusCode < 300) {
      return text.isEmpty ? null : jsonDecode(text);
    }
    throw ApiException(_explain(response.statusCode, text), response.statusCode);
  }

  static String _explain(int status, String text) {
    try {
      final body = jsonDecode(text);
      if (body is Map && body['message'] is String) {
        return body['message'] as String;
      }
    } on FormatException {
      return _generic(status);
    }
    return _generic(status);
  }

  static String _generic(int status) => switch (status) {
    413 => 'Ese archivo es demasiado grande.',
    429 => 'Vas muy rápido. Espera un momento e inténtalo otra vez.',
    _ => 'El servidor no pudo responder. Inténtalo en un momento.',
  };
}
