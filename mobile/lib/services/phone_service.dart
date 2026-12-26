import 'dart:async';

import 'package:firebase_core/firebase_core.dart';
import 'package:firebase_messaging/firebase_messaging.dart';
import 'package:flutter/foundation.dart';

import 'api_client.dart';

class PhoneService {
  static const _failed = ApiException(
    'Este teléfono no pudo activar los avisos. Revisa tu conexión e inténtalo otra vez.',
  );

  final FirebaseOptions? _options;
  final _opened = StreamController<String>.broadcast();
  Future<FirebaseMessaging>? _messaging;

  PhoneService(this._options);

  bool get isAvailable => _options != null;

  Stream<String> get opened => _opened.stream;

  Future<void> start() async {
    try {
      final first = await (await _ready()).getInitialMessage();
      if (first != null) {
        _open(first);
      }
    } on Exception catch (error) {
      debugPrint('Avisos del teléfono: $error');
    }
  }

  Future<bool> isAllowed() async {
    try {
      return _isGranted(await (await _ready()).getNotificationSettings());
    } on Exception catch (error) {
      debugPrint('Permiso de avisos: $error');
      return false;
    }
  }

  Future<bool> askPermission() async {
    try {
      return _isGranted(await (await _ready()).requestPermission());
    } on Exception catch (error) {
      debugPrint('Permiso de avisos: $error');
      throw _failed;
    }
  }

  Future<String> register() async {
    try {
      final messaging = await _ready();
      await _waitForApple(messaging);
      final address = messaging.onRegistered.first;
      await messaging.register();
      return await address.timeout(const Duration(seconds: 20));
    } on Exception catch (error) {
      debugPrint('Registro del teléfono: $error');
      throw _failed;
    }
  }

  Future<bool> unregister() async {
    try {
      await (await _ready()).unregister();
      return true;
    } on Exception catch (error) {
      debugPrint('Baja del teléfono: $error');
      return false;
    }
  }

  Future<FirebaseMessaging> _ready() async {
    try {
      return await (_messaging ??= _connect());
    } on Exception {
      _messaging = null;
      rethrow;
    }
  }

  Future<FirebaseMessaging> _connect() async {
    await Firebase.initializeApp(options: _options);
    FirebaseMessaging.onMessageOpenedApp.listen(_open);
    return FirebaseMessaging.instance;
  }

  Future<void> _waitForApple(FirebaseMessaging messaging) async {
    if (defaultTargetPlatform != TargetPlatform.iOS) {
      return;
    }
    for (var i = 0; i < 10 && await messaging.getAPNSToken() == null; i++) {
      await Future<void>.delayed(const Duration(seconds: 1));
    }
  }

  void _open(RemoteMessage message) {
    final url = message.data['url'];
    if (url is String) {
      _opened.add(url);
    }
  }

  static bool _isGranted(NotificationSettings settings) =>
      settings.authorizationStatus == AuthorizationStatus.authorized ||
      settings.authorizationStatus == AuthorizationStatus.provisional;
}
