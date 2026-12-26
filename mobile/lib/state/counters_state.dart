import 'dart:async';

import 'package:flutter/foundation.dart';

import '../models/session.dart';
import '../services/api_client.dart';
import 'session_state.dart';

class CountersState extends ChangeNotifier {
  final SessionState _session;
  final List<StreamSubscription<Object?>> _subscriptions = [];
  Counters value = const Counters();
  Timer? _timer;

  CountersState(this._session) {
    final live = _session.live;
    _subscriptions.addAll([
      live.notices.listen((_) => refreshSoon()),
      live.messages.listen((message) {
        if (!message.isMine) {
          refreshSoon();
        }
      }),
      live.reconnections.listen((_) => refreshSoon()),
    ]);
    _session.api.client.changes.addListener(refreshSoon);
    _session.addListener(refreshSoon);
  }

  void refreshSoon() {
    _timer ??= Timer(const Duration(milliseconds: 400), () {
      _timer = null;
      refresh();
    });
  }

  Future<void> refresh() async {
    if (_session.status != SessionStatus.signedIn) {
      value = const Counters();
      return;
    }
    try {
      value = await _session.api.getCounters();
      notifyListeners();
    } on ApiException catch (error) {
      debugPrint('Contadores: $error');
    }
  }

  @override
  void dispose() {
    _timer?.cancel();
    for (final subscription in _subscriptions) {
      subscription.cancel();
    }
    _session.api.client.changes.removeListener(refreshSoon);
    _session.removeListener(refreshSoon);
    super.dispose();
  }
}
