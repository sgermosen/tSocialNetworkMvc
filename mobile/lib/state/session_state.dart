import 'dart:async';

import 'package:flutter/foundation.dart';

import '../models/session.dart';
import '../services/api_client.dart';
import '../services/api_service.dart';
import '../services/live_service.dart';
import '../services/session_store.dart';

enum SessionStatus { loading, signedOut, signedIn }

class SessionState extends ChangeNotifier {
  final ApiService api;
  final LiveService live;
  final SessionStore _store;

  SessionStatus status = SessionStatus.loading;
  Account? account;
  JoinAnswer? joined;
  bool hasCommunity = false;
  bool phoneNotices = false;
  Future<void> Function()? beforeLogout;

  SessionState(this.api, this.live, this._store) {
    api.client.onSession = _keep;
    api.client.onSessionLost = _lost;
  }

  Account get me => account!;

  Future<void> start() async {
    final saved = await _store.read();
    if (saved == null) {
      _change(SessionStatus.signedOut);
      return;
    }

    api.client.refreshToken = saved.refreshToken;
    account = Account.fromJson(saved.account);
    try {
      await api.client.refresh();
    } on ApiException catch (error) {
      if (!error.isOffline && error.statusCode == 401) {
        return;
      }
    }
    _enter();
  }

  Future<void> login(String email, String password, {String? code}) async {
    final session = await api.login(email: email, password: password, code: code);
    joined = session.joined;
    _enter();
  }

  Future<void> register({
    required bool isTeacher,
    required String firstName,
    required String lastName,
    required String email,
    required String password,
    required bool acceptTerms,
    String? timeZoneId,
    String? code,
  }) async {
    final session = await api.register(
      isTeacher: isTeacher,
      firstName: firstName,
      lastName: lastName,
      email: email,
      password: password,
      acceptTerms: acceptTerms,
      timeZoneId: timeZoneId,
      code: code,
    );
    joined = session.joined;
    _enter();
  }

  Future<void> logout() async {
    await beforeLogout?.call();
    try {
      await api.logout();
    } on ApiException catch (error) {
      debugPrint('No se pudo avisar al servidor: $error');
    }
    await _leave();
  }

  Future<void> deleteAccount(String password) async {
    await api.deleteAccount(password);
    await _leave();
  }

  Future<void> updateAccount(Account value) async {
    account = value;
    final token = api.client.refreshToken;
    if (token != null) {
      await _store.save(token, value.raw);
    }
    notifyListeners();
  }

  JoinAnswer? takeJoined() {
    final value = joined;
    joined = null;
    return value;
  }

  Future<void> _keep(Session session) async {
    account = session.account;
    await _store.save(session.refreshToken, session.account.raw);
    if (status == SessionStatus.signedIn) {
      notifyListeners();
    }
  }

  void _enter() {
    _change(SessionStatus.signedIn);
    unawaited(live.start());
    unawaited(_loadSite());
  }

  Future<void> _loadSite() async {
    try {
      final site = await api.getSite();
      hasCommunity = site.community;
      phoneNotices = site.phoneNotices;
      notifyListeners();
    } on ApiException catch (error) {
      debugPrint('Datos del sitio: $error');
    }
  }

  void _lost() {
    if (status != SessionStatus.signedOut) {
      unawaited(_leave());
    }
  }

  Future<void> _leave() async {
    api.client.forget();
    account = null;
    _change(SessionStatus.signedOut);
    await _store.clear();
    await live.stop();
  }

  void _change(SessionStatus value) {
    status = value;
    notifyListeners();
  }
}
