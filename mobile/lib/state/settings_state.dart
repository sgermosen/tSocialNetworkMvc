import 'package:material_ui/material_ui.dart';
import 'package:shared_preferences/shared_preferences.dart';

import '../config.dart';

class SettingsState extends ChangeNotifier {
  static const _theme = 'theme';
  static const _server = 'server';
  static const _draft = 'draft.';
  static const _opened = 'opened';
  static const _phoneOwner = 'phone.owner';
  static const _phoneRefused = 'phone.refused';
  static const _phoneRegistered = 'phone.registered';

  final SharedPreferences _preferences;

  SettingsState(this._preferences);

  ThemeMode get themeMode => ThemeMode.values.firstWhere(
    (mode) => mode.name == _preferences.getString(_theme),
    orElse: () => ThemeMode.system,
  );

  bool get isFirstRun => _preferences.getBool(_opened) != true;

  String get server => _preferences.getString(_server) ?? AppConfig.defaultServer;

  Future<void> setThemeMode(ThemeMode mode) async {
    await _preferences.setString(_theme, mode.name);
    notifyListeners();
  }

  Future<void> setServer(String address) async {
    await _preferences.setString(_server, address);
    notifyListeners();
  }

  Future<void> rememberRun() => _preferences.setBool(_opened, true);

  String? get phoneOwner => _preferences.getString(_phoneOwner);

  Future<void> setPhoneOwner(String? personId) => _write(_phoneOwner, personId);

  String? get phoneRefused => _preferences.getString(_phoneRefused);

  Future<void> setPhoneRefused(String? personId) => _write(_phoneRefused, personId);

  bool get phoneRegistered => _preferences.getBool(_phoneRegistered) == true;

  Future<void> setPhoneRegistered(bool value) => _preferences.setBool(_phoneRegistered, value);

  String? readDraft(String name) => _preferences.getString('$_draft$name');

  Future<void> saveDraft(String name, String? text) =>
      _write('$_draft$name', text == null || text.trim().isEmpty ? null : text);

  Future<void> clearDrafts() async {
    for (final key in _preferences.getKeys().where((key) => key.startsWith(_draft)).toList()) {
      await _preferences.remove(key);
    }
  }

  Future<void> _write(String key, String? value) async {
    if (value == null) {
      await _preferences.remove(key);
    } else {
      await _preferences.setString(key, value);
    }
  }
}
