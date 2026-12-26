import 'package:flutter/services.dart';
import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';
import 'package:qr_flutter/qr_flutter.dart';
import 'package:share_plus/share_plus.dart' show ShareParams, SharePlus;

import '../models/classroom.dart';
import '../state/session_state.dart';
import '../theme.dart';
import '../utils/navigation.dart';
import '../widgets/cover.dart';
import '../widgets/dialogs.dart';
import '../widgets/forms.dart';
import '../widgets/pieces.dart';
import 'class_screen.dart';

class InviteScreen extends StatefulWidget {
  final ClassDetail item;
  final bool isNew;

  const InviteScreen({super.key, required this.item, this.isNew = false});

  @override
  State<InviteScreen> createState() => _InviteScreenState();
}

class _InviteScreenState extends State<InviteScreen> {
  late ClassDetail _item = widget.item;

  String get _link =>
      _item.inviteUrl ?? '${context.read<SessionState>().api.client.url('/unirse/${_item.code}')}';

  Future<void> _copy() async {
    await Clipboard.setData(ClipboardData(text: _link));
    showMessage('Enlace copiado.');
  }

  Future<void> _copyCode() async {
    await Clipboard.setData(ClipboardData(text: _item.code ?? ''));
    showMessage('Código copiado.');
  }

  Future<void> _share() async {
    final name = '${_item.name} ${_item.section ?? ''}'.trim();
    await SharePlus.instance.share(
      ShareParams(
        text: 'Entra a la clase $name con este enlace: $_link (código ${_item.code})',
        subject: name,
      ),
    );
  }

  Future<void> _changeCode() async {
    final api = context.read<SessionState>().api;
    final sure = await confirm(
      context,
      title: '¿Cambiar el código?',
      detail: 'El código y el enlace actuales dejan de funcionar. Quienes ya entraron siguen en la clase.',
      yes: 'Cambiar código',
    );
    if (sure) {
      await attempt(() async {
        final next = await api.changeCode(_item.id);
        if (mounted) {
          setState(() => _item = next);
        }
      }, done: 'Listo. Comparte el código nuevo.');
    }
  }

  @override
  Widget build(BuildContext context) {
    final tone = ClassColor.of(_item.color);
    final section = _item.section ?? '';
    final code = _item.code ?? '';
    return Scaffold(
      appBar: AppBar(title: const Text('Invitar')),
      body: PageBody(
        children: [
          if (widget.isNew)
            NoticeBox.text(
              'Tu clase está lista. Comparte el código para que entren tus estudiantes.',
              icon: LucideIcons.circleCheck,
              tone: TagTone.green,
            ),
          if (!_item.codeEnabled)
            NoticeBox.text(
              'El código está desactivado y nadie puede entrar. Actívalo en los ajustes de la clase.',
              icon: LucideIcons.lock,
              tone: TagTone.yellow,
            ),
          ClipRRect(
            borderRadius: BorderRadius.circular(12),
            child: ColoredBox(
              color: tone.color,
              child: CustomPaint(
                painter: PatternPainter(_item.pattern, tone.on.withValues(alpha: .22)),
                child: Padding(
                  padding: const EdgeInsets.all(18),
                  child: Container(
                    width: double.infinity,
                    padding: const EdgeInsets.all(18),
                    decoration: BoxDecoration(
                      color: Palette.label,
                      borderRadius: BorderRadius.circular(8),
                    ),
                    child: DefaultTextStyle.merge(
                      style: const TextStyle(color: Palette.labelInk),
                      textAlign: TextAlign.center,
                      child: Column(
                        children: [
                          Text(
                            _item.name,
                            style: const TextStyle(
                              fontFamily: 'Gabarito',
                              fontWeight: FontWeight.w700,
                              fontSize: 25,
                              height: 1.15,
                            ),
                          ),
                          const SizedBox(height: 3),
                          Text(
                            section.isEmpty ? _item.owner.name : '$section · ${_item.owner.name}',
                          ),
                          const SizedBox(height: 14),
                          QrImageView(
                            data: _link,
                            size: 212,
                            padding: EdgeInsets.zero,
                            backgroundColor: Palette.label,
                            eyeStyle: const QrEyeStyle(
                              eyeShape: QrEyeShape.square,
                              color: Palette.labelInk,
                            ),
                            dataModuleStyle: const QrDataModuleStyle(
                              dataModuleShape: QrDataModuleShape.square,
                              color: Palette.labelInk,
                            ),
                            semanticsLabel: 'Código QR para entrar a la clase',
                          ),
                          const SizedBox(height: 12),
                          const Text('Escanea el QR o escribe este código'),
                          const SizedBox(height: 4),
                          Semantics(
                            container: true,
                            button: true,
                            label: 'Copiar el código ${code.split('').join(' ')}',
                            excludeSemantics: true,
                            onTap: _copyCode,
                            child: Material(
                              color: Colors.transparent,
                              child: InkWell(
                                borderRadius: BorderRadius.circular(8),
                                onTap: _copyCode,
                                child: Padding(
                                  padding: const EdgeInsets.symmetric(horizontal: 10),
                                  child: FittedBox(
                                    child: Text(
                                      code,
                                      style: const TextStyle(
                                        fontFamily: 'AtkinsonMono',
                                        fontWeight: FontWeight.w700,
                                        fontSize: 38,
                                        letterSpacing: 6,
                                        color: Palette.labelInk,
                                      ),
                                    ),
                                  ),
                                ),
                              ),
                            ),
                          ),
                        ],
                      ),
                    ),
                  ),
                ),
              ),
            ),
          ),
          ActionButton(
            'Compartir la invitación',
            icon: LucideIcons.share2,
            wide: true,
            onPressed: _share,
          ),
          ActionButton(
            'Copiar enlace',
            icon: LucideIcons.link,
            look: ActionLook.outlined,
            wide: true,
            onPressed: _copy,
          ),
          if (widget.isNew)
            ActionButton(
              'Ir a la clase',
              look: ActionLook.outlined,
              wide: true,
              onPressed: () async => Navigator.of(
                context,
              ).pushReplacement(MaterialPageRoute<void>(builder: (_) => ClassScreen(id: _item.id))),
            ),
          if (_item.canManage && !widget.isNew)
            ActionButton(
              'Cambiar el código',
              icon: LucideIcons.refreshCw,
              look: ActionLook.plain,
              onPressed: _changeCode,
            ),
        ],
      ),
    );
  }
}
