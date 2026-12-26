import 'package:cross_file/cross_file.dart';
import 'package:file_picker/file_picker.dart';
import 'package:flutter/foundation.dart';
import 'package:flutter/services.dart';
import 'package:image_picker/image_picker.dart' show ImagePicker, ImageSource;
import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../models/person.dart';
import '../state/session_state.dart';
import '../theme.dart';
import '../utils/navigation.dart';
import '../utils/words.dart';
import 'dialogs.dart';
import 'linked_text.dart';

IconData iconOfFile(String type) {
  if (type.startsWith('image/')) {
    return LucideIcons.image;
  }
  if (type.startsWith('audio/')) {
    return LucideIcons.music;
  }
  if (type.startsWith('video/')) {
    return LucideIcons.film;
  }
  if (type == 'application/zip') {
    return LucideIcons.fileArchive;
  }
  if (type.contains('sheet') || type.contains('excel') || type == 'text/csv') {
    return LucideIcons.fileSpreadsheet;
  }
  if (type.contains('presentation') || type.contains('powerpoint')) {
    return LucideIcons.presentation;
  }
  return LucideIcons.fileText;
}

class RemoteImage extends StatelessWidget {
  final Attachment file;
  final BoxFit fit;
  final double? width;
  final double? height;

  const RemoteImage(this.file, {super.key, this.fit = BoxFit.cover, this.width, this.height});

  @override
  Widget build(BuildContext context) {
    final client = context.read<SessionState>().api.client;
    final p = Palette.of(context);
    return Image.network(
      '${client.url(file.url)}',
      headers: client.imageHeaders,
      fit: fit,
      width: width,
      height: height,
      excludeFromSemantics: true,
      loadingBuilder: (_, child, progress) =>
          progress == null ? child : Container(width: width, height: height, color: p.well),
      errorBuilder: (_, _, _) => Container(
        width: width,
        height: height,
        color: p.well,
        alignment: Alignment.center,
        child: Icon(LucideIcons.imageOff, color: p.inkSoft),
      ),
    );
  }
}

class AttachmentList extends StatelessWidget {
  final List<Attachment> files;

  const AttachmentList(this.files, {super.key});

  Future<void> _open(BuildContext context, Attachment file) async {
    final api = context.read<SessionState>().api;
    await attempt(() async => openLink(await api.getFileLink(file)));
  }

  @override
  Widget build(BuildContext context) {
    final photos = files.where((f) => f.isImage).toList();
    final others = files.where((f) => !f.isImage).toList();
    final p = Palette.of(context);
    if (files.isEmpty) {
      return const SizedBox.shrink();
    }

    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        if (photos.length == 1)
          _Photo(photos, 0, height: null)
        else if (photos.isNotEmpty)
          LayoutBuilder(
            builder: (context, box) {
              final side = (box.maxWidth - 8) / 2;
              return Wrap(
                spacing: 8,
                runSpacing: 8,
                children: [
                  for (var i = 0; i < photos.length; i++)
                    _Photo(photos, i, width: side, height: side * .75),
                ],
              );
            },
          ),
        for (final file in others)
          Padding(
            padding: const EdgeInsets.only(top: 8),
            child: Material(
              color: p.well,
              borderRadius: BorderRadius.circular(8),
              clipBehavior: Clip.antiAlias,
              child: InkWell(
                onTap: () => _open(context, file),
                child: Padding(
                  padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 11),
                  child: Row(
                    children: [
                      Icon(iconOfFile(file.contentType), color: p.boardText),
                      const SizedBox(width: 12),
                      Expanded(
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Text(
                              file.fileName,
                              maxLines: 2,
                              overflow: TextOverflow.ellipsis,
                              style: const TextStyle(fontWeight: FontWeight.w700),
                            ),
                            Text(
                              Words.fileSize(file.size),
                              style: Theme.of(context).textTheme.bodySmall,
                            ),
                          ],
                        ),
                      ),
                      Icon(
                        LucideIcons.externalLink,
                        size: 19,
                        color: p.inkSoft,
                        semanticLabel: 'Abrir',
                      ),
                    ],
                  ),
                ),
              ),
            ),
          ),
      ],
    );
  }
}

class _Photo extends StatelessWidget {
  final List<Attachment> photos;
  final int index;
  final double? width;
  final double? height;

  const _Photo(this.photos, this.index, {this.width, required this.height});

  @override
  Widget build(BuildContext context) {
    final photo = photos[index];
    final ratio = (photo.width ?? 4) / (photo.height ?? 3);
    final image = Semantics(
      button: true,
      label: 'Foto: ${photo.fileName}',
      child: GestureDetector(
        onTap: () => openScreen<void>(context, PhotoScreen(photos: photos, index: index)),
        child: ClipRRect(
          borderRadius: BorderRadius.circular(8),
          child: RemoteImage(photo, width: width, height: height),
        ),
      ),
    );
    return height == null ? AspectRatio(aspectRatio: ratio.clamp(.8, 2.4), child: image) : image;
  }
}

class PhotoScreen extends StatefulWidget {
  final List<Attachment> photos;
  final int index;

  const PhotoScreen({super.key, required this.photos, required this.index});

  @override
  State<PhotoScreen> createState() => _PhotoScreenState();
}

class _PhotoScreenState extends State<PhotoScreen> {
  late final PageController _pages = PageController(initialPage: widget.index);
  late int _index = widget.index;

  @override
  void dispose() {
    _pages.dispose();
    super.dispose();
  }

  Future<void> _download() async {
    final api = context.read<SessionState>().api;
    await attempt(() async => openLink(await api.getFileLink(widget.photos[_index])));
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      backgroundColor: Colors.black,
      appBar: AppBar(
        backgroundColor: Colors.black,
        title: Text(
          widget.photos.length == 1
              ? widget.photos.first.fileName
              : '${_index + 1} de ${widget.photos.length}',
          style: const TextStyle(fontSize: 17),
        ),
        actions: [
          IconButton(
            tooltip: 'Abrir en el navegador',
            onPressed: _download,
            icon: const Icon(LucideIcons.externalLink, size: 21),
          ),
        ],
      ),
      body: PageView(
        controller: _pages,
        onPageChanged: (index) => setState(() => _index = index),
        children: [
          for (final photo in widget.photos)
            Semantics(
              image: true,
              label: 'Foto: ${photo.fileName}',
              child: InteractiveViewer(
                maxScale: 6,
                child: Center(child: RemoteImage(photo, fit: BoxFit.contain)),
              ),
            ),
        ],
      ),
    );
  }
}

class PickedFiles extends ChangeNotifier {
  static const int max = 10;

  final List<Attachment> kept;
  final List<XFile> added = [];

  PickedFiles([List<Attachment> kept = const []]) : kept = [...kept];

  bool get isEmpty => kept.isEmpty && added.isEmpty;

  List<String> get keptKeys => kept.map((f) => f.key).toList();

  void add(Iterable<XFile> files) {
    final free = max - kept.length - added.length;
    if (files.length > free) {
      showMessage('Puedes adjuntar hasta $max archivos.', bad: true);
    }
    added.addAll(files.take(free));
    notifyListeners();
  }

  void removeKept(Attachment file) {
    kept.remove(file);
    notifyListeners();
  }

  void removeAdded(XFile file) {
    added.remove(file);
    notifyListeners();
  }

  void clear() {
    kept.clear();
    added.clear();
    notifyListeners();
  }
}

const _maxSize = 20 * 1024 * 1024;

enum _Source { camera, gallery, files }

Future<List<XFile>> recoverPhotos() async {
  if (kIsWeb || defaultTargetPlatform != TargetPlatform.android) {
    return [];
  }
  try {
    return (await ImagePicker().retrieveLostData()).files ?? [];
  } on PlatformException {
    return [];
  }
}

Future<List<XFile>> _lightEnough(List<XFile> files) async {
  final accepted = <XFile>[];
  for (final file in files) {
    if (await file.length() <= _maxSize) {
      accepted.add(file);
    } else {
      showMessage('«${file.name}» pesa más de 20 MB.', bad: true);
    }
  }
  return accepted;
}

Future<List<XFile>> pickFiles(BuildContext context, {bool onlyPhoto = false}) async {
  final source = await showModalBottomSheet<_Source>(
    context: context,
    builder: (context) => SafeArea(
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          ListTile(
            leading: const Icon(LucideIcons.camera),
            title: const Text('Tomar una foto'),
            onTap: () => Navigator.pop(context, _Source.camera),
          ),
          ListTile(
            leading: const Icon(LucideIcons.images),
            title: Text(onlyPhoto ? 'Elegir una foto' : 'Elegir fotos'),
            onTap: () => Navigator.pop(context, _Source.gallery),
          ),
          if (!onlyPhoto)
            ListTile(
              leading: const Icon(LucideIcons.fileText),
              title: const Text('Elegir un documento'),
              subtitle: const Text('PDF, Word, Excel, audio, video…'),
              onTap: () => Navigator.pop(context, _Source.files),
            ),
          const SizedBox(height: 12),
        ],
      ),
    ),
  );

  final picker = ImagePicker();
  const side = 2200.0;
  const quality = 86;
  try {
    switch (source) {
      case _Source.camera:
        final photo = await picker.pickImage(
          source: ImageSource.camera,
          maxWidth: side,
          maxHeight: side,
          imageQuality: quality,
        );
        return [?photo];
      case _Source.gallery when onlyPhoto:
        final photo = await picker.pickImage(
          source: ImageSource.gallery,
          maxWidth: side,
          maxHeight: side,
          imageQuality: quality,
        );
        return [?photo];
      case _Source.gallery:
        return await picker.pickMultiImage(maxWidth: side, maxHeight: side, imageQuality: quality);
      case _Source.files:
        final files = await FilePicker.pickFiles();
        return await _lightEnough(files.map((file) => file.xFile).toList());
      case null:
        return [];
    }
  } on PlatformException {
    showMessage(
      'No tenemos permiso para eso. Puedes darlo en los ajustes del teléfono.',
      bad: true,
    );
    return [];
  }
}

class FileField extends StatelessWidget {
  final PickedFiles files;
  final String? hint;

  const FileField({super.key, required this.files, this.hint});

  @override
  Widget build(BuildContext context) {
    return ListenableBuilder(
      listenable: files,
      builder: (context, _) => Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          PickedList(files: files),
          Row(
            children: [
              OutlinedButton.icon(
                onPressed: () async => files.add(await pickFiles(context)),
                icon: const Icon(LucideIcons.paperclip, size: 19),
                label: const Text('Adjuntar'),
              ),
              if (hint != null) ...[
                const SizedBox(width: 12),
                Expanded(child: Text(hint!, style: Theme.of(context).textTheme.bodySmall)),
              ],
            ],
          ),
        ],
      ),
    );
  }
}

class PickedList extends StatelessWidget {
  final PickedFiles files;

  const PickedList({super.key, required this.files});

  @override
  Widget build(BuildContext context) {
    return Column(
      children: [
        for (final file in files.kept)
          _PickedFile(
            icon: iconOfFile(file.contentType),
            name: file.fileName,
            onRemove: () => files.removeKept(file),
          ),
        for (final file in files.added)
          _PickedFile(
            key: ObjectKey(file),
            icon: iconOfFile(file.mimeType ?? ''),
            name: file.name,
            photo: _isPhoto(file.name) ? file : null,
            onRemove: () => files.removeAdded(file),
          ),
      ],
    );
  }
}

bool _isPhoto(String name) =>
    RegExp(r'\.(jpe?g|png|webp|gif)$', caseSensitive: false).hasMatch(name);

class _PickedFile extends StatefulWidget {
  final IconData icon;
  final String name;
  final XFile? photo;
  final VoidCallback onRemove;

  const _PickedFile({
    super.key,
    required this.icon,
    required this.name,
    this.photo,
    required this.onRemove,
  });

  @override
  State<_PickedFile> createState() => _PickedFileState();
}

class _PickedFileState extends State<_PickedFile> {
  late final Future<Uint8List>? _bytes = widget.photo?.readAsBytes();

  @override
  Widget build(BuildContext context) {
    final p = Palette.of(context);
    final name = widget.name;
    final icon = Icon(widget.icon, size: 21, color: p.boardText);
    return Container(
      margin: const EdgeInsets.only(bottom: 8),
      decoration: BoxDecoration(color: p.well, borderRadius: BorderRadius.circular(8)),
      clipBehavior: Clip.antiAlias,
      child: Row(
        children: [
          SizedBox(
            width: _bytes == null ? 46 : 56,
            height: 56,
            child: _bytes == null
                ? icon
                : FutureBuilder(
                    future: _bytes,
                    builder: (_, snapshot) => snapshot.data == null
                        ? icon
                        : Image.memory(
                            snapshot.data!,
                            fit: BoxFit.cover,
                            cacheWidth: 160,
                            excludeFromSemantics: true,
                            errorBuilder: (_, _, _) => icon,
                          ),
                  ),
          ),
          const SizedBox(width: 10),
          Expanded(
            child: Text(
              name,
              maxLines: 1,
              overflow: TextOverflow.ellipsis,
              style: const TextStyle(fontWeight: FontWeight.w600),
            ),
          ),
          IconButton(
            tooltip: 'Quitar $name',
            onPressed: widget.onRemove,
            icon: const Icon(LucideIcons.x, size: 19),
          ),
        ],
      ),
    );
  }
}
