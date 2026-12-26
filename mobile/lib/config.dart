import 'package:flutter/foundation.dart';

class AppConfig {
  static const String apiBaseUrl = String.fromEnvironment('TETAS_API_BASE_URL');

  static String get defaultServer {
    if (apiBaseUrl.isNotEmpty || kReleaseMode) {
      return apiBaseUrl;
    }
    return kIsWeb ? 'http://localhost:5000' : 'http://10.0.2.2:5000';
  }
}
