import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../config.dart';
import '../state/phone_state.dart';
import '../utils/navigation.dart';
import 'forms.dart';
import 'pieces.dart';

class PhoneCard extends StatelessWidget {
  static const _howToAllow =
      'abre los ajustes del teléfono, busca ${AppConfig.name} y permite las notificaciones.';

  final bool offer;

  const PhoneCard({super.key, this.offer = false});

  static Future<void> turnOn(PhoneState phone) async {
    await phone.turnOn();
    showMessage(
      phone.status == PhoneNotices.on
          ? 'Avisos activados en este teléfono.'
          : 'Sin permiso no podemos avisarte. Para darlo, $_howToAllow',
    );
  }

  @override
  Widget build(BuildContext context) {
    final phone = context.watch<PhoneState>();
    final texts = Theme.of(context).textTheme;

    return switch (phone.status) {
      PhoneNotices.missing => const SizedBox.shrink(),
      PhoneNotices.off => _box([
        Text('Entérate aunque no tengas la app abierta', style: texts.titleMedium),
        const Text('Te avisamos en este teléfono cuando haya tareas, notas o mensajes nuevos.'),
        Padding(
          padding: const EdgeInsets.only(top: 10),
          child: Wrap(
            spacing: 6,
            runSpacing: 6,
            children: [
              ActionButton('Activar avisos', onPressed: () => turnOn(phone)),
              if (offer) TextButton(onPressed: phone.refuse, child: const Text('Ahora no')),
            ],
          ),
        ),
      ]),
      PhoneNotices.blocked => _box([
        Text('Tu teléfono tiene bloqueados los avisos', style: texts.titleMedium),
        const Text('Para recibirlos, $_howToAllow'),
      ], icon: LucideIcons.bellOff),
      PhoneNotices.on => _box([
        const Text('Los avisos están activados en este teléfono.'),
        TextButton(
          style: TextButton.styleFrom(padding: EdgeInsets.zero),
          onPressed: phone.turnOff,
          child: const Text('Desactivarlos'),
        ),
      ]),
    };
  }

  static Widget _box(List<Widget> children, {IconData icon = LucideIcons.bellRing}) => NoticeBox(
    icon: icon,
    child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: children),
  );
}
