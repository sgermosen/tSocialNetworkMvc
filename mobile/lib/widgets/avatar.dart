import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../models/person.dart';
import '../state/session_state.dart';

class Avatar extends StatelessWidget {
  static const _tones = [
    Color(0xFF2F6FC4),
    Color(0xFFA8322B),
    Color(0xFFA34D13),
    Color(0xFF7D5B00),
    Color(0xFF2B7747),
    Color(0xFF11747A),
    Color(0xFF6A48A8),
    Color(0xFFAB3769),
  ];

  final Person person;
  final double size;

  const Avatar(this.person, {super.key, this.size = 42});

  @override
  Widget build(BuildContext context) {
    final picture = person.pictureUrl;
    final initials = Center(
      child: Text(
        person.initials,
        textScaler: TextScaler.noScaling,
        style: TextStyle(
          color: Colors.white,
          fontWeight: FontWeight.w700,
          fontSize: size * .37,
          height: 1,
        ),
      ),
    );

    return ExcludeSemantics(
      child: ClipOval(
        child: Container(
          width: size,
          height: size,
          color: _tones[person.tone % _tones.length],
          child: picture == null
              ? initials
              : Image.network(
                  '${context.read<SessionState>().api.client.url(picture)}',
                  headers: context.read<SessionState>().api.client.imageHeaders,
                  fit: BoxFit.cover,
                  errorBuilder: (_, _, _) => initials,
                ),
        ),
      ),
    );
  }
}
