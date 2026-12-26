import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../models/person.dart';
import '../models/post.dart';
import '../state/session_state.dart';
import 'avatar.dart';
import 'remote_view.dart';

class ReadersSheet extends StatefulWidget {
  final int postId;

  const ReadersSheet({super.key, required this.postId});

  @override
  State<ReadersSheet> createState() => _ReadersSheetState();
}

class _ReadersSheetState extends State<ReadersSheet> {
  late final Remote<Readers> _remote = Remote(
    () => context.read<SessionState>().api.getReaders(widget.postId),
  );

  @override
  void dispose() {
    _remote.dispose();
    super.dispose();
  }

  List<Widget> _people(String title, List<Person> people) => [
    Padding(
      padding: const EdgeInsets.only(top: 14, bottom: 4),
      child: Text(title, style: Theme.of(context).textTheme.titleMedium),
    ),
    for (final person in people)
      Padding(
        padding: const EdgeInsets.symmetric(vertical: 5),
        child: Row(
          children: [
            Avatar(person, size: 32),
            const SizedBox(width: 12),
            Expanded(child: Text(person.name)),
          ],
        ),
      ),
  ];

  @override
  Widget build(BuildContext context) {
    return FractionallySizedBox(
      heightFactor: .8,
      child: RemoteView<Readers>(
        remote: _remote,
        builder: (context, data) => ListView(
          padding: const EdgeInsets.fromLTRB(18, 0, 18, 24),
          children: [
            Text('Quién la vio', style: Theme.of(context).textTheme.titleLarge),
            if (data.unread.isNotEmpty)
              ..._people('Faltan ${data.unread.length} por verla', data.unread),
            ..._people(
              data.read.isEmpty ? 'Todavía nadie la ha visto' : 'Ya la vieron ${data.read.length}',
              data.read,
            ),
          ],
        ),
      ),
    );
  }
}
