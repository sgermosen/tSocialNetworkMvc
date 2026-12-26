import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../models/post.dart';
import '../state/session_state.dart';
import '../widgets/pieces.dart';
import '../widgets/post_card.dart';
import '../widgets/remote_view.dart';

class PostScreen extends StatefulWidget {
  final int id;

  const PostScreen({super.key, required this.id});

  @override
  State<PostScreen> createState() => _PostScreenState();
}

class _PostScreenState extends State<PostScreen> {
  late final Remote<Post> _remote = Remote(
    () => context.read<SessionState>().api.getPost(widget.id),
  );

  @override
  void dispose() {
    _remote.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Publicación')),
      body: RemoteView<Post>(
        remote: _remote,
        builder: (context, post) => PageBody(
          children: [PostCard(post, showClass: true, onDeleted: () => Navigator.of(context).pop())],
        ),
      ),
    );
  }
}
