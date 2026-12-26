import 'dart:async';

import 'package:flutter/foundation.dart';
import 'package:signalr_netcore/signalr_client.dart';

import '../models/chat.dart';
import '../models/notice.dart';
import '../models/quiz.dart';
import 'api_client.dart';

class LiveProgress {
  final int quizId;
  final int answered;
  final int players;

  LiveProgress.fromJson(Map<String, dynamic> json)
    : quizId = json['quizId'] as int,
      answered = json['answered'] as int? ?? 0,
      players = json['players'] as int? ?? 0;
}

class LiveService {
  final ApiClient _client;
  final _notices = StreamController<Notice>.broadcast();
  final _messages = StreamController<Message>.broadcast();
  final _reads = StreamController<int>.broadcast();
  final _deleted = StreamController<int>.broadcast();
  final _quiz = StreamController<LiveState>.broadcast();
  final _progress = StreamController<LiveProgress>.broadcast();
  final _classes = StreamController<int>.broadcast();
  final _connected = StreamController<void>.broadcast();

  final ValueNotifier<bool> isConnected = ValueNotifier(false);
  HubConnection? _hub;
  Timer? _retry;
  bool _wanted = false;
  bool _starting = false;

  LiveService(this._client);

  Stream<Notice> get notices => _notices.stream;

  Stream<Message> get messages => _messages.stream;

  Stream<int> get reads => _reads.stream;

  Stream<int> get deletedMessages => _deleted.stream;

  Stream<LiveState> get quiz => _quiz.stream;

  Stream<LiveProgress> get progress => _progress.stream;

  Stream<int> get classes => _classes.stream;

  Stream<void> get reconnections => _connected.stream;

  Future<void> start() async {
    _wanted = true;
    await _connect();
  }

  Future<void> stop() async {
    _wanted = false;
    _retry?.cancel();
    isConnected.value = false;
    final hub = _hub;
    _hub = null;
    await hub?.stop();
  }

  Future<LiveState?> joinQuiz(int quizId) async {
    final json = await _invoke('JoinQuiz', [quizId]);
    return json is Map ? LiveState.fromJson(json.cast<String, dynamic>()) : null;
  }

  Future<bool> answerQuiz(int quizId, int questionId, int optionId) async =>
      await _invoke('AnswerQuiz', [quizId, questionId, optionId]) == true;

  Future<void> nextQuestion(int quizId) => _invoke('NextQuiz', [quizId]);

  Future<void> revealAnswer(int quizId) => _invoke('RevealQuiz', [quizId]);

  Future<void> closeQuiz(int quizId) => _invoke('CloseQuiz', [quizId]);

  Future<Object?> _invoke(String method, List<Object> args) async {
    await _connect();
    final hub = _hub;
    if (hub == null || hub.state != HubConnectionState.Connected) {
      throw const ApiException('No hay conexión. Inténtalo otra vez.');
    }
    try {
      return await hub.invoke(method, args: args).timeout(const Duration(seconds: 12));
    } on Exception {
      throw const ApiException('No hay conexión. Inténtalo otra vez.');
    }
  }

  Future<void> _connect() async {
    if (_starting || !_wanted || _hub?.state == HubConnectionState.Connected) {
      return;
    }

    _starting = true;
    _retry?.cancel();
    try {
      final hub = _hub ??= _build();
      if (hub.state == HubConnectionState.Disconnected) {
        await hub.start();
        _announce();
      }
    } on Exception catch (error) {
      debugPrint('Tiempo real sin conexión: $error');
      _retryLater();
    } finally {
      _starting = false;
    }
  }

  void _announce() {
    isConnected.value = true;
    _connected.add(null);
  }

  void _retryLater() {
    isConnected.value = false;
    if (_wanted) {
      _retry?.cancel();
      _retry = Timer(const Duration(seconds: 8), _connect);
    }
  }

  HubConnection _build() {
    final hub = HubConnectionBuilder()
        .withUrl(
          '${_client.server}/hub',
          options: HttpConnectionOptions(
            accessTokenFactory: _client.freshToken,
            requestTimeout: 15000,
          ),
        )
        .withAutomaticReconnect(retryDelays: [0, 2000, 5000, 10000, 20000])
        .build();

    hub.onreconnecting(({error}) => isConnected.value = false);
    hub.onreconnected(({connectionId}) => _announce());
    hub.onclose(({error}) => _retryLater());

    _listen(hub, 'notify', (json) => _notices.add(Notice.fromJson(json)));
    _listen(hub, 'message', (json) => _messages.add(Message.fromJson(json)));
    _listen(hub, 'read', (json) => _reads.add(json['conversationId'] as int));
    _listen(hub, 'messageDeleted', (json) => _deleted.add(json['id'] as int));
    _listen(hub, 'class', (json) => _classes.add(json['id'] as int));
    _listen(hub, 'quiz', (json) => _quiz.add(LiveState.fromJson(json)));
    _listen(hub, 'quizProgress', (json) => _progress.add(LiveProgress.fromJson(json)));
    return hub;
  }

  static void _listen(
    HubConnection hub,
    String name,
    void Function(Map<String, dynamic> json) receive,
  ) {
    hub.on(name, (args) {
      final data = args == null || args.isEmpty ? null : args.first;
      if (data is Map) {
        receive(data.cast<String, dynamic>());
      }
    });
  }
}
