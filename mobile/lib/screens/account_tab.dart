import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../config.dart';
import '../models/session.dart';
import '../services/api_client.dart';
import '../state/phone_state.dart';
import '../state/session_state.dart';
import '../state/settings_state.dart';
import '../theme.dart';
import '../utils/dates.dart';
import '../utils/navigation.dart';
import '../widgets/attachments.dart';
import '../widgets/avatar.dart';
import '../widgets/dialogs.dart';
import '../widgets/forms.dart';
import '../widgets/linked_text.dart';
import '../widgets/phone_card.dart';
import '../widgets/pieces.dart';
import 'blocked_screen.dart';
import 'delete_account_screen.dart';
import 'hours_screen.dart';
import 'password_screen.dart';
import 'person_screen.dart';
import 'profile_form_screen.dart';

class AccountTab extends StatefulWidget {
  const AccountTab({super.key});

  @override
  State<AccountTab> createState() => _AccountTabState();
}

class _AccountTabState extends State<AccountTab> {
  late final SessionState _session = context.read<SessionState>();
  bool _loaded = false;

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    if (TabScope.isActive(context) && !_loaded) {
      _loaded = true;
      _refresh();
    }
  }

  Future<void> _refresh() async {
    try {
      await _session.updateAccount(await _session.api.getAccount());
    } on ApiException catch (error) {
      debugPrint('Tu cuenta: $error');
    }
  }

  Future<void> _changePicture() async {
    final files = await pickFiles(context, onlyPhoto: true);
    if (files.isNotEmpty) {
      await attempt(
        () async => _session.updateAccount(await _session.api.setPicture(files.first)),
        done: 'Foto cambiada.',
      );
    }
  }

  Future<void> _removePicture() async {
    final sure = await confirm(context, title: '¿Quitar tu foto?', yes: 'Quitar');
    if (sure) {
      await attempt(() async => _session.updateAccount(await _session.api.removePicture()));
    }
  }

  Future<void> _theme(SettingsState settings) async {
    const options = {
      ThemeMode.system: 'Como mi dispositivo',
      ThemeMode.light: 'Papel (clara)',
      ThemeMode.dark: 'Pizarra (oscura)',
    };
    final mode = await showModalBottomSheet<ThemeMode>(
      context: context,
      builder: (context) => SafeArea(
        child: Padding(
          padding: const EdgeInsets.fromLTRB(16, 0, 16, 18),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            spacing: 8,
            children: [
              for (final entry in options.entries)
                ChoiceTile(
                  title: entry.value,
                  selected: settings.themeMode == entry.key,
                  onTap: () => Navigator.pop(context, entry.key),
                ),
            ],
          ),
        ),
      ),
    );
    if (mode != null) {
      await settings.setThemeMode(mode);
    }
  }

  Future<void> _logout() async {
    final settings = context.read<SettingsState>();
    final sure = await confirm(
      context,
      title: '¿Cerrar sesión?',
      detail: 'Para volver a entrar necesitas tu correo y tu contraseña.',
      yes: 'Cerrar sesión',
      danger: false,
    );
    if (sure) {
      await settings.clearDrafts();
      await _session.logout();
    }
  }

  Future<void> _phoneNotices(PhoneState phone) async {
    if (phone.status != PhoneNotices.on) {
      await attempt(() => PhoneCard.turnOn(phone));
      return;
    }
    final sure = await confirm(
      context,
      title: '¿Desactivar los avisos en este teléfono?',
      detail: 'Verás lo nuevo solo cuando abras la app.',
      yes: 'Desactivar',
      danger: false,
    );
    if (sure) {
      await phone.turnOff();
    }
  }

  static String _hoursOf(OfficeHours hours) => hours.enabled
      ? 'De ${Dates.clock(hours.from)} a ${Dates.clock(hours.to)}'
      : 'Sin horario: te avisamos siempre';

  @override
  Widget build(BuildContext context) {
    final account = context.watch<SessionState>().account;
    final settings = context.watch<SettingsState>();
    final phone = context.watch<PhoneState>();
    final p = Palette.of(context);
    if (account == null) {
      return const SizedBox.shrink();
    }

    Widget entry(
      IconData icon,
      String text,
      VoidCallback onTap, {
      String? detail,
      bool danger = false,
    }) => ListTile(
      leading: Icon(icon, size: 22, color: danger ? p.pen : null),
      title: Text(text, style: danger ? TextStyle(color: p.pen) : null),
      subtitle: detail == null ? null : Text(detail, style: Theme.of(context).textTheme.bodySmall),
      trailing: danger ? null : Icon(LucideIcons.chevronRight, size: 19, color: p.inkSoft),
      onTap: onTap,
    );
    void open(Widget screen) => openScreen<void>(context, screen);

    return Scaffold(
      appBar: AppBar(title: const Text('Tu cuenta')),
      body: RefreshIndicator(
        onRefresh: _refresh,
        child: PageBody(
          children: [
            if (!account.emailConfirmed && account.canSendMail) _confirmMail(account),
            Sheet(
              child: Row(
                children: [
                  Semantics(
                    button: true,
                    label: 'Cambiar foto',
                    child: InkWell(
                      onTap: _changePicture,
                      customBorder: const CircleBorder(),
                      child: Stack(
                        children: [
                          Avatar(account.person, size: 80),
                          Positioned(
                            right: 0,
                            bottom: 0,
                            child: Container(
                              padding: const EdgeInsets.all(7),
                              decoration: BoxDecoration(
                                color: p.board,
                                shape: BoxShape.circle,
                                border: Border.all(color: p.sheet, width: 2),
                              ),
                              child: const Icon(LucideIcons.camera, size: 18, color: Colors.white),
                            ),
                          ),
                        ],
                      ),
                    ),
                  ),
                  const SizedBox(width: 16),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(account.person.name, style: Theme.of(context).textTheme.titleLarge),
                        Text(
                          account.isTeacher ? 'Docente' : 'Estudiante',
                          style: Theme.of(context).textTheme.bodySmall,
                        ),
                        Text(account.email, style: Theme.of(context).textTheme.bodySmall),
                        if (account.person.pictureUrl != null)
                          TextButton(
                            style: TextButton.styleFrom(padding: EdgeInsets.zero),
                            onPressed: _removePicture,
                            child: const Text('Quitar foto'),
                          ),
                      ],
                    ),
                  ),
                ],
              ),
            ),
            SheetList(
              children: [
                entry(
                  LucideIcons.userRound,
                  'Ver mi perfil',
                  () => open(PersonScreen(id: account.person.id)),
                  detail: 'Así te ven en tus clases',
                ),
                entry(LucideIcons.pencil, 'Tus datos', () => open(const ProfileFormScreen())),
                if (phone.status != PhoneNotices.missing)
                  entry(
                    LucideIcons.bellRing,
                    'Avisos en este teléfono',
                    () => _phoneNotices(phone),
                    detail: switch (phone.status) {
                      PhoneNotices.on => 'Activados',
                      PhoneNotices.blocked => 'Bloqueados en los ajustes del teléfono',
                      _ => 'Desactivados',
                    },
                  ),
                entry(
                  LucideIcons.moon,
                  'Horario de atención',
                  () => open(const HoursScreen()),
                  detail: _hoursOf(account.hours),
                ),
                entry(
                  LucideIcons.contrast,
                  'Apariencia',
                  () => _theme(settings),
                  detail: switch (settings.themeMode) {
                    ThemeMode.light => 'Papel (clara)',
                    ThemeMode.dark => 'Pizarra (oscura)',
                    _ => 'Como mi dispositivo',
                  },
                ),
                if (account.blocked.isNotEmpty)
                  entry(
                    LucideIcons.ban,
                    'Personas bloqueadas',
                    () => open(const BlockedScreen()),
                    detail: '${account.blocked.length}',
                  ),
              ],
            ),
            SheetList(
              children: [
                entry(
                  LucideIcons.keyRound,
                  'Cambiar contraseña',
                  () => open(const PasswordScreen()),
                ),
                entry(
                  LucideIcons.shieldCheck,
                  'Privacidad',
                  () => openLink(_session.api.client.url('/privacidad')),
                ),
                entry(
                  LucideIcons.fileText,
                  'Términos',
                  () => openLink(_session.api.client.url('/terminos')),
                ),
                entry(
                  LucideIcons.scale,
                  'Licencias',
                  () => showLicensePage(context: context, applicationName: AppConfig.name),
                ),
                entry(LucideIcons.logOut, 'Cerrar sesión', _logout),
              ],
            ),
            SheetList(
              children: [
                entry(
                  LucideIcons.trash2,
                  'Eliminar mi cuenta',
                  () => open(const DeleteAccountScreen()),
                  danger: true,
                ),
              ],
            ),
          ],
        ),
      ),
    );
  }

  Widget _confirmMail(Account account) => NoticeBox(
    icon: LucideIcons.mail,
    tone: TagTone.yellow,
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(
          'Confirma tu correo ${account.email} para poder recuperar tu cuenta si olvidas la contraseña.',
        ),
        ActionButton(
          'Enviarme el enlace otra vez',
          look: ActionLook.plain,
          onPressed: () async {
            await _session.api.sendConfirmation();
            showMessage('Te enviamos el enlace. Revisa tu correo.');
          },
        ),
      ],
    ),
  );
}
