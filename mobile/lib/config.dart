import 'package:firebase_core/firebase_core.dart';
import 'package:flutter/foundation.dart';

class AppConfig {
  static const String name = 'Tetas';

  static const String apiBaseUrl = String.fromEnvironment('TETAS_API_BASE_URL');

  static const _firebase = FirebaseOptions(
    apiKey: String.fromEnvironment('TETAS_FIREBASE_API_KEY'),
    appId: String.fromEnvironment('TETAS_FIREBASE_APP_ID'),
    messagingSenderId: String.fromEnvironment('TETAS_FIREBASE_SENDER_ID'),
    projectId: String.fromEnvironment('TETAS_FIREBASE_PROJECT_ID'),
  );

  static String get defaultServer {
    if (apiBaseUrl.isNotEmpty || kReleaseMode) {
      return apiBaseUrl;
    }
    return kIsWeb ? 'http://localhost:5000' : 'http://10.0.2.2:5000';
  }

  static FirebaseOptions? get firebase {
    final values = [
      _firebase.apiKey,
      _firebase.appId,
      _firebase.messagingSenderId,
      _firebase.projectId,
    ];
    return kIsWeb || values.contains('') ? null : _firebase;
  }
}
