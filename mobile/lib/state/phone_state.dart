import 'dart:async';

import 'package:flutter/foundation.dart';

import '../services/api_client.dart';
import '../services/phone_service.dart';
import 'session_state.dart';
import 'settings_state.dart';

enum PhoneNotices { missing, off, blocked, on }

class PhoneState extends ChangeNotifier {
  final SessionState _session;
  final SettingsState _settings;
  final PhoneService _phone;
  late final StreamSubscription<String> _taps;
  String? _address;
  String? _sentWith;
  String? _opened;

  PhoneNotices status = PhoneNotices.missing;

  PhoneState(this._session, this._settings, this._phone) {
    _taps = _phone.opened.listen((url) {
      _opened = url;
      notifyListeners();
    });
    _session.beforeLogout = _remove;
    _session.addListener(_follow);
    if (_phone.isAvailable) {
      unawaited(_phone.start());
    }
  }

  String? get _person => _session.account?.person.id;

  bool get isOffered => status == PhoneNotices.off && _settings.phoneRefused != _person;

  String? takeOpened() {
    final url = _opened;
    _opened = null;
    return url;
  }

  Future<void> refresh() async {
    final person = _person;
    if (person == null || !_phone.isAvailable || !_session.phoneNotices) {
      _show(PhoneNotices.missing);
      return;
    }
    if (_settings.phoneOwner != person) {
      _show(PhoneNotices.off);
      await _unregister();
      return;
    }
    if (!await _phone.isAllowed()) {
      _show(PhoneNotices.blocked);
      return;
    }

    _show(PhoneNotices.on);
    try {
      await _send();
    } on ApiException catch (error) {
      debugPrint('Avisos del teléfono: $error');
    }
  }

  Future<void> turnOn() async {
    final allowed = await _phone.askPermission();
    if (allowed) {
      await _send();
    }
    await _settings.setPhoneOwner(_person);
    _show(allowed ? PhoneNotices.on : PhoneNotices.blocked);
  }

  Future<void> turnOff() async {
    await _settings.setPhoneOwner(null);
    _show(PhoneNotices.off);
    await _remove();
    await _unregister();
  }

  Future<void> refuse() async {
    await _settings.setPhoneRefused(_person);
    notifyListeners();
  }

  Future<void> _send() async {
    final token = _session.api.client.refreshToken;
    if (_sentWith == token) {
      return;
    }

    _sentWith = token;
    try {
      await _settings.setPhoneRegistered(true);
      final address = await _phone.register();
      await _session.api.addPhone(address);
      _address = address;
    } on ApiException {
      _sentWith = null;
      rethrow;
    }
  }

  Future<void> _remove() async {
    final address = _address;
    _address = null;
    _sentWith = null;
    if (address != null) {
      try {
        await _session.api.removePhone(address);
      } on ApiException catch (error) {
        debugPrint('Avisos del teléfono: $error');
      }
    }
  }

  Future<void> _unregister() async {
    if (_settings.phoneRegistered && await _phone.unregister()) {
      await _settings.setPhoneRegistered(false);
    }
  }

  void _follow() {
    if (_session.status == SessionStatus.signedIn) {
      unawaited(refresh());
    } else if (_session.status == SessionStatus.signedOut && _phone.isAvailable) {
      _address = null;
      _sentWith = null;
      _show(PhoneNotices.missing);
      unawaited(_unregister());
    }
  }

  void _show(PhoneNotices value) {
    if (status != value) {
      status = value;
      notifyListeners();
    }
  }

  @override
  void dispose() {
    _taps.cancel();
    _session.beforeLogout = null;
    _session.removeListener(_follow);
    super.dispose();
  }
}
