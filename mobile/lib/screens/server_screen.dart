import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../config.dart';
import '../state/session_state.dart';
import '../state/settings_state.dart';
import '../utils/navigation.dart';
import '../widgets/forms.dart';
import '../widgets/pieces.dart';

class ServerScreen extends StatefulWidget {
  const ServerScreen({super.key});

  @override
  State<ServerScreen> createState() => _ServerScreenState();
}

class _ServerScreenState extends State<ServerScreen> {
  late final _address = TextEditingController(text: context.read<SettingsState>().server);

  @override
  void dispose() {
    _address.dispose();
    super.dispose();
  }

  Future<void> _save() async {
    final address = _address.text.trim().replaceFirst(RegExp(r'/+$'), '');
    final session = context.read<SessionState>();
    final settings = context.read<SettingsState>();
    final navigator = Navigator.of(context);
    final previous = session.api.client.server;
    session.api.client.server = address;
    try {
      final site = await session.api.getSite();
      await settings.setServer(address);
      showMessage('Conectado a ${site.name}.');
      navigator.pop();
    } on Exception {
      session.api.client.server = previous;
      showMessage('No hay un servidor de ${AppConfig.name} en esa dirección.', bad: true);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Servidor de pruebas')),
      body: PageBody(
        children: [
          const Text(
            'Esta pantalla solo aparece mientras se desarrolla. Escribe la dirección donde corre la web.',
          ),
          TextBox(
            label: 'Dirección',
            controller: _address,
            hint: 'http://192.168.1.10:5000',
            keyboard: TextInputType.url,
            capitals: TextCapitalization.none,
            action: TextInputAction.done,
          ),
          ActionButton('Probar y guardar', wide: true, onPressed: _save),
        ],
      ),
    );
  }
}
