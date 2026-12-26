import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';

import '../widgets/pieces.dart';
import '../widgets/post_feed.dart';

class CommunityScreen extends StatelessWidget {
  const CommunityScreen({super.key});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Comunidad')),
      body: const PostFeed(
        canPost: true,
        invitation: 'Comparte algo con todos',
        top: [Text('Un muro para todas las personas, sin importar la clase.')],
        empty: EmptyState(
          icon: LucideIcons.school,
          title: 'Nadie ha escrito todavía',
          text: 'Rompe el hielo: comparte un evento, un logro de tu clase o un recurso que te sirvió.',
        ),
      ),
    );
  }
}
