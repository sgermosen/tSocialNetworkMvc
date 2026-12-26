import '../utils/dates.dart';
import 'person.dart';

class Quiz {
  final int id;
  final int classId;
  final String className;
  final String classColor;
  final String title;
  final String? description;
  final bool published;
  final DateTime? closesAt;
  final int maxAttempts;
  final int questionCount;
  final bool isStaff;
  final bool canManage;
  final int attemptsUsed;
  final int? bestCorrect;
  final int? bestTotal;
  final int? openAttemptId;
  final int? lastAttemptId;
  final int participantCount;
  final int studentCount;
  final bool isLive;
  final bool isClosed;
  final bool canStart;

  Quiz.fromJson(Map<String, dynamic> json)
    : id = json['id'] as int,
      classId = json['groupId'] as int,
      className = json['groupName'] as String? ?? '',
      classColor = json['groupColor'] as String? ?? 'azul',
      title = json['title'] as String? ?? '',
      description = json['description'] as String?,
      published = json['published'] as bool? ?? false,
      closesAt = Dates.tryParse(json['closesAt']),
      maxAttempts = json['maxAttempts'] as int? ?? 0,
      questionCount = json['questionCount'] as int? ?? 0,
      isStaff = json['isStaff'] as bool? ?? false,
      canManage = json['canManage'] as bool? ?? false,
      attemptsUsed = json['attemptsUsed'] as int? ?? 0,
      bestCorrect = json['bestCorrect'] as int?,
      bestTotal = json['bestTotal'] as int?,
      openAttemptId = json['openAttemptId'] as int?,
      lastAttemptId = json['lastAttemptId'] as int?,
      participantCount = json['participantCount'] as int? ?? 0,
      studentCount = json['studentCount'] as int? ?? 0,
      isLive = json['isLive'] as bool? ?? false,
      isClosed = json['isClosed'] as bool? ?? false,
      canStart = json['canStart'] as bool? ?? false;

  static List<Quiz> listFrom(dynamic json) =>
      (json as List? ?? []).map((item) => Quiz.fromJson(item as Map<String, dynamic>)).toList();
}

class QuizOption {
  final int id;
  final String text;
  final int count;

  QuizOption.fromJson(Map<String, dynamic> json)
    : id = json['id'] as int,
      text = json['text'] as String? ?? '',
      count = json['count'] as int? ?? 0;
}

class Question {
  final int id;
  final String text;
  final String? explanation;
  final List<QuizOption> options;
  int? chosenId;
  final int? correctId;
  final int answerCount;
  final int correctCount;

  Question.fromJson(Map<String, dynamic> json)
    : id = json['id'] as int,
      text = json['text'] as String? ?? '',
      explanation = json['explanation'] as String?,
      options = (json['options'] as List? ?? [])
          .map((item) => QuizOption.fromJson(item as Map<String, dynamic>))
          .toList(),
      chosenId = json['chosenId'] as int?,
      correctId = json['correctId'] as int?,
      answerCount = json['answerCount'] as int? ?? 0,
      correctCount = json['correctCount'] as int? ?? 0;

  static List<Question> listFrom(dynamic json) =>
      (json as List? ?? []).map((item) => Question.fromJson(item as Map<String, dynamic>)).toList();
}

class Attempt {
  final int id;
  final Quiz? quiz;
  final Person person;
  final DateTime? finishedAt;
  final int correct;
  final int total;
  final bool live;
  final List<Question> questions;

  Attempt.fromJson(Map<String, dynamic> json)
    : id = json['id'] as int,
      quiz = json['quiz'] == null ? null : Quiz.fromJson(json['quiz'] as Map<String, dynamic>),
      person = Person.fromJson(json['person'] as Map<String, dynamic>),
      finishedAt = Dates.tryParse(json['finishedAt']),
      correct = json['correct'] as int? ?? 0,
      total = json['total'] as int? ?? 0,
      live = json['live'] as bool? ?? false,
      questions = Question.listFrom(json['questions']);
}

class QuizReport {
  final Quiz quiz;
  final List<Question> questions;
  final List<Attempt> attempts;
  final List<Person> missing;

  QuizReport.fromJson(Map<String, dynamic> json)
    : quiz = Quiz.fromJson(json['quiz'] as Map<String, dynamic>),
      questions = Question.listFrom(json['questions']),
      attempts = (json['attempts'] as List? ?? [])
          .map((item) => Attempt.fromJson(item as Map<String, dynamic>))
          .toList(),
      missing = Person.listFrom(json['missing']);
}

enum LivePhase {
  lobby,
  question,
  reveal,
  finished;

  static LivePhase parse(dynamic value) =>
      LivePhase.values.firstWhere((p) => p.name == value, orElse: () => lobby);
}

class LivePlayer {
  final Person person;
  final int points;
  final int correct;
  final int position;

  LivePlayer.fromJson(Map<String, dynamic> json)
    : person = Person.fromJson(json['person'] as Map<String, dynamic>),
      points = json['points'] as int? ?? 0,
      correct = json['correct'] as int? ?? 0,
      position = json['position'] as int? ?? 0;
}

class LiveState {
  final int quizId;
  final String title;
  final LivePhase phase;
  final bool isHost;
  final int number;
  final int total;
  final int seconds;
  final int remainingMs;
  final Question? question;
  int playerCount;
  int answeredCount;
  final List<LivePlayer> players;
  final LivePlayer? me;
  int? myOptionId;
  final int? myLastPoints;

  LiveState.fromJson(Map<String, dynamic> json)
    : quizId = json['quizId'] as int,
      title = json['title'] as String? ?? '',
      phase = LivePhase.parse(json['phase']),
      isHost = json['isHost'] as bool? ?? false,
      number = json['number'] as int? ?? 0,
      total = json['total'] as int? ?? 0,
      seconds = json['seconds'] as int? ?? 20,
      remainingMs = json['remainingMs'] as int? ?? 0,
      question = json['question'] == null
          ? null
          : Question.fromJson(json['question'] as Map<String, dynamic>),
      playerCount = json['playerCount'] as int? ?? 0,
      answeredCount = json['answeredCount'] as int? ?? 0,
      players = (json['players'] as List? ?? [])
          .map((item) => LivePlayer.fromJson(item as Map<String, dynamic>))
          .toList(),
      me = json['me'] == null ? null : LivePlayer.fromJson(json['me'] as Map<String, dynamic>),
      myOptionId = json['myOptionId'] as int?,
      myLastPoints = json['myLastPoints'] as int?;
}

class QuizDraft {
  String name;
  String description;
  int secondsPerQuestion;
  int maxAttempts;
  bool shuffleQuestions;
  DateTime? closesAt;
  bool published;
  bool locked;
  List<QuestionDraft> questions;

  QuizDraft({
    this.name = '',
    this.description = '',
    this.secondsPerQuestion = 20,
    this.maxAttempts = 1,
    this.shuffleQuestions = true,
    this.closesAt,
    this.published = false,
    this.locked = false,
    List<QuestionDraft>? questions,
  }) : questions = questions ?? [QuestionDraft()];

  factory QuizDraft.fromJson(Map<String, dynamic> json) {
    final form = json['form'] as Map<String, dynamic>;
    return QuizDraft(
      name: form['name'] as String? ?? '',
      description: form['description'] as String? ?? '',
      secondsPerQuestion: form['secondsPerQuestion'] as int? ?? 20,
      maxAttempts: form['maxAttempts'] as int? ?? 1,
      shuffleQuestions: form['shuffleQuestions'] as bool? ?? true,
      closesAt: Dates.tryParse(form['closesAt']),
      published: form['published'] as bool? ?? false,
      locked: json['locked'] as bool? ?? false,
      questions: (form['questions'] as List? ?? [])
          .map((item) => QuestionDraft.fromJson(item as Map<String, dynamic>))
          .toList(),
    );
  }

  Map<String, dynamic> toJson() => {
    'name': name.trim(),
    'description': description.trim(),
    'secondsPerQuestion': secondsPerQuestion,
    'maxAttempts': maxAttempts,
    'shuffleQuestions': shuffleQuestions,
    'closesAt': closesAt?.toUtc().toIso8601String(),
    'published': published,
    'questions': questions.map((q) => q.toJson()).toList(),
  };
}

class QuestionDraft {
  final int id;
  String text;
  String explanation;
  List<OptionDraft> options;

  QuestionDraft({this.id = 0, this.text = '', this.explanation = '', List<OptionDraft>? options})
    : options = options ?? List.generate(4, (_) => OptionDraft());

  factory QuestionDraft.fromJson(Map<String, dynamic> json) {
    final options = (json['options'] as List? ?? [])
        .map((item) => OptionDraft.fromJson(item as Map<String, dynamic>))
        .toList();
    while (options.length < 4) {
      options.add(OptionDraft());
    }
    return QuestionDraft(
      id: json['id'] as int? ?? 0,
      text: json['text'] as String? ?? '',
      explanation: json['explanation'] as String? ?? '',
      options: options,
    );
  }

  bool get isEmpty => text.trim().isEmpty && options.every((o) => o.text.trim().isEmpty);

  Map<String, dynamic> toJson() => {
    'id': id,
    'text': text.trim(),
    'explanation': explanation.trim(),
    'options': options.where((o) => o.text.trim().isNotEmpty).map((o) => o.toJson()).toList(),
  };
}

class OptionDraft {
  final int id;
  String text;
  bool isCorrect;

  OptionDraft({this.id = 0, this.text = '', this.isCorrect = false});

  factory OptionDraft.fromJson(Map<String, dynamic> json) => OptionDraft(
    id: json['id'] as int? ?? 0,
    text: json['text'] as String? ?? '',
    isCorrect: json['isCorrect'] as bool? ?? false,
  );

  Map<String, dynamic> toJson() => {'id': id, 'text': text.trim(), 'isCorrect': isCorrect};
}
