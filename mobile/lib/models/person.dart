class Person {
  final String id;
  final String name;
  final String initials;
  final String? pictureUrl;
  final int tone;

  const Person({
    required this.id,
    required this.name,
    required this.initials,
    this.pictureUrl,
    this.tone = 0,
  });

  factory Person.fromJson(Map<String, dynamic> json) => Person(
    id: json['id'] as String? ?? '',
    name: json['name'] as String? ?? '',
    initials: json['initials'] as String? ?? '',
    pictureUrl: json['pictureUrl'] as String?,
    tone: json['tone'] as int? ?? 0,
  );

  static List<Person> listFrom(dynamic json) =>
      (json as List? ?? []).map((item) => Person.fromJson(item as Map<String, dynamic>)).toList();
}

class Attachment {
  final String key;
  final String fileName;
  final String contentType;
  final int size;
  final int? width;
  final int? height;
  final bool isImage;
  final String url;

  const Attachment({
    required this.key,
    required this.fileName,
    required this.contentType,
    required this.size,
    this.width,
    this.height,
    required this.isImage,
    required this.url,
  });

  factory Attachment.fromJson(Map<String, dynamic> json) => Attachment(
    key: json['key'] as String,
    fileName: json['fileName'] as String? ?? 'Archivo',
    contentType: json['contentType'] as String? ?? '',
    size: json['size'] as int? ?? 0,
    width: json['width'] as int?,
    height: json['height'] as int?,
    isImage: json['isImage'] as bool? ?? false,
    url: json['url'] as String? ?? '',
  );

  static List<Attachment> listFrom(dynamic json) => (json as List? ?? [])
      .map((item) => Attachment.fromJson(item as Map<String, dynamic>))
      .toList();
}
