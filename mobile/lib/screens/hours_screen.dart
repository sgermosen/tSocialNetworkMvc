import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../services/api_client.dart';
import '../state/session_state.dart';
import '../theme.dart';
import '../utils/dates.dart';
import '../utils/navigation.dart';
import '../widgets/forms.dart';
import '../widgets/pieces.dart';
import 'register_screen.dart';

class HoursScreen extends StatefulWidget {
  const HoursScreen({super.key});

  @override
  State<HoursScreen> createState() => _HoursScreenState();
}

class _HoursScreenState extends State<HoursScreen> {
  static const _names = ['Lun', 'Mar', 'Mié', 'Jue', 'Vie', 'Sáb', 'Dom'];

  late final SessionState _session = context.read<SessionState>();
  late bool _enabled = _session.me.hours.enabled;
  late final bool _isNew = _session.me.hours.days.isEmpty;
  late TimeOfDay _from = _isNew
      ? const TimeOfDay(hour: 8, minute: 0)
      : _parse(_session.me.hours.from);
  late TimeOfDay _to = _isNew ? const TimeOfDay(hour: 17, minute: 0) : _parse(_session.me.hours.to);
  late final Set<int> _days = _isNew ? {0, 1, 2, 3, 4} : _session.me.hours.days.toSet();
  String? _zone;
  String? _error;

  @override
  void initState() {
    super.initState();
    deviceZone().then((zone) {
      if (mounted) {
        setState(() => _zone = zone);
      }
    });
  }

  static TimeOfDay _parse(String text) {
    final parts = text.split(':');
    return TimeOfDay(hour: int.parse(parts[0]), minute: int.parse(parts[1]));
  }

  static String _text(TimeOfDay time) =>
      '${'${time.hour}'.padLeft(2, '0')}:${'${time.minute}'.padLeft(2, '0')}';

  Future<void> _save() async {
    final navigator = Navigator.of(context);
    if (_enabled && _days.isEmpty) {
      setState(() => _error = 'Marca al menos un día.');
      return;
    }
    setState(() => _error = null);
    try {
      await _session.updateAccount(
        await _session.api.updateHours(
          enabled: _enabled,
          from: _text(_from),
          to: _text(_to),
          days: _days.toList()..sort(),
          timeZoneId: _zone,
        ),
      );
      showMessage(_enabled ? 'Horario guardado.' : 'Horario desactivado.');
      navigator.pop();
    } on ApiException catch (error) {
      if (mounted) {
        setState(() => _error = error.message);
      }
    }
  }

  Widget _time(String label, TimeOfDay value, ValueChanged<TimeOfDay> save) => Labeled(
    label,
    child: SizedBox(
      width: double.infinity,
      child: OutlinedButton.icon(
        onPressed: _enabled
            ? () async {
                final next = await pickTime(context, value, label);
                if (next != null) {
                  setState(() => save(next));
                }
              }
            : null,
        icon: const Icon(LucideIcons.clock, size: 19),
        label: Text(Dates.clock(_text(value))),
      ),
    ),
  );

  @override
  Widget build(BuildContext context) {
    final p = Palette.of(context);
    final zone = _zone ?? _session.me.zoneId;
    return Scaffold(
      appBar: AppBar(title: const Text('Horario de atención')),
      body: PageBody(
        children: [
          const Text(
            'Fuera de este horario nada te suena ni te llega al teléfono. Cuando empieza, te avisamos de lo que llegó. Quien te escribe sabe cuándo responderás.',
          ),
          if (_error != null) FormError(_error),
          CheckRow(
            value: _enabled,
            onChanged: (value) => setState(() => _enabled = value),
            child: const Text('Usar horario de atención'),
          ),
          Row(
            children: [
              Expanded(child: _time('Desde', _from, (value) => _from = value)),
              const SizedBox(width: 12),
              Expanded(child: _time('Hasta', _to, (value) => _to = value)),
            ],
          ),
          Labeled(
            'Días',
            child: Wrap(
              spacing: 8,
              runSpacing: 8,
              children: [
                for (var i = 0; i < _names.length; i++)
                  Semantics(
                    checked: _days.contains(i),
                    label: _names[i],
                    excludeSemantics: true,
                    child: Material(
                      color: _days.contains(i) ? p.tint : p.sheet,
                      shape: RoundedRectangleBorder(
                        borderRadius: BorderRadius.circular(8),
                        side: BorderSide(
                          color: _days.contains(i) ? p.boardText : p.lineStrong,
                          width: _days.contains(i) ? 2 : 1,
                        ),
                      ),
                      clipBehavior: Clip.antiAlias,
                      child: InkWell(
                        onTap: _enabled
                            ? () =>
                                  setState(() => _days.contains(i) ? _days.remove(i) : _days.add(i))
                            : null,
                        child: Container(
                          width: 58,
                          height: 48,
                          alignment: Alignment.center,
                          child: Text(
                            _names[i],
                            style: TextStyle(
                              fontWeight: FontWeight.w700,
                              color: _enabled ? p.ink : p.inkSoft,
                            ),
                          ),
                        ),
                      ),
                    ),
                  ),
              ],
            ),
          ),
          Text(
            'Usamos la hora de tu dispositivo: ${zone.split('/').last.replaceAll('_', ' ')}.',
            style: Theme.of(context).textTheme.bodySmall,
          ),
          ActionButton('Guardar horario', wide: true, onPressed: _save),
        ],
      ),
    );
  }
}
