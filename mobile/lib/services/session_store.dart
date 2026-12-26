import 'dart:convert';

import 'package:flutter/services.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';

class SavedSession {
  final String refreshToken;
  final Map<String, dynamic> account;

  const SavedSession(this.refreshToken, this.account);
}

class SessionStore {
  static const _token = 'refreshToken';
  static const _account = 'account';

  final FlutterSecureStorage _storage;

  const SessionStore([this._storage = const FlutterSecureStorage()]);

  Future<SavedSession?> read() async {
    try {
      final token = await _storage.read(key: _token);
      final account = await _storage.read(key: _account);
      if (token == null || account == null) {
        return null;
      }
      return SavedSession(token, jsonDecode(account) as Map<String, dynamic>);
    } on PlatformException {
      await clear();
      return null;
    } on FormatException {
      await clear();
      return null;
    }
  }

  Future<void> save(String refreshToken, Map<String, dynamic> account) async {
    await _storage.write(key: _token, value: refreshToken);
    await _storage.write(key: _account, value: jsonEncode(account));
  }

  Future<void> clear() async {
    try {
      await _storage.deleteAll();
    } on PlatformException {
      return;
    }
  }
}
