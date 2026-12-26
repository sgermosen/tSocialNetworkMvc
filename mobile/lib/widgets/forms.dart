import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';

import '../services/api_client.dart';
import '../theme.dart';
import '../utils/dates.dart';
import '../utils/navigation.dart';
import 'pieces.dart';

class Labeled extends StatelessWidget {
  final String label;
  final bool optional;
  final String? help;
  final Widget child;

  const Labeled(this.label, {super.key, this.optional = false, this.help, required this.child});

  @override
  Widget build(BuildContext context) {
    final p = Palette.of(context);
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        ExcludeSemantics(
          child: Text.rich(
            TextSpan(
              text: label,
              children: [
                if (optional)
                  TextSpan(
                    text: ' (opcional)',
                    style: TextStyle(fontWeight: FontWeight.w400, color: p.inkSoft),
                  ),
              ],
            ),
            style: const TextStyle(fontWeight: FontWeight.w700),
          ),
        ),
        if (help != null) Text(help!, style: Theme.of(context).textTheme.bodySmall),
        const SizedBox(height: 6),
        child,
      ],
    );
  }
}

class TextBox extends StatelessWidget {
  final String label;
  final bool showLabel;
  final TextEditingController controller;
  final String? hint;
  final String? help;
  final bool optional;
  final int lines;
  final int? maxLength;
  final TextInputType? keyboard;
  final TextInputAction? action;
  final TextCapitalization capitals;
  final Iterable<String>? autofill;
  final FormFieldValidator<String>? validator;
  final ValueChanged<String>? onChanged;
  final VoidCallback? onSubmitted;
  final bool autofocus;
  final bool enabled;

  const TextBox({
    super.key,
    required this.label,
    this.showLabel = true,
    required this.controller,
    this.hint,
    this.help,
    this.optional = false,
    this.lines = 1,
    this.maxLength,
    this.keyboard,
    this.action,
    this.capitals = TextCapitalization.sentences,
    this.autofill,
    this.validator,
    this.onChanged,
    this.onSubmitted,
    this.autofocus = false,
    this.enabled = true,
  });

  @override
  Widget build(BuildContext context) {
    final field = Semantics(
      label: label,
      child: TextFormField(
        controller: controller,
        enabled: enabled,
        autofocus: autofocus,
        minLines: lines,
        maxLines: lines == 1 ? 1 : lines + 8,
        maxLength: maxLength,
        buildCounter: _hideCounter,
        keyboardType: keyboard ?? (lines > 1 ? TextInputType.multiline : TextInputType.text),
        textInputAction: action ?? (lines > 1 ? TextInputAction.newline : TextInputAction.next),
        textCapitalization: capitals,
        autocorrect: keyboard != TextInputType.emailAddress,
        autofillHints: autofill,
        validator: validator,
        onChanged: onChanged,
        onFieldSubmitted: onSubmitted == null ? null : (_) => onSubmitted!(),
        decoration: InputDecoration(hintText: hint),
      ),
    );
    return showLabel ? Labeled(label, optional: optional, help: help, child: field) : field;
  }
}

Widget? _hideCounter(
  BuildContext context, {
  required int currentLength,
  required bool isFocused,
  required int? maxLength,
}) => maxLength == null || currentLength < maxLength * .9
    ? null
    : Text('$currentLength de $maxLength', style: Theme.of(context).textTheme.bodySmall);

class PasswordBox extends StatefulWidget {
  final String label;
  final TextEditingController controller;
  final String? help;
  final bool isNew;
  final TextInputAction action;
  final FormFieldValidator<String>? validator;
  final VoidCallback? onSubmitted;

  const PasswordBox({
    super.key,
    this.label = 'Contraseña',
    required this.controller,
    this.help,
    this.isNew = false,
    this.action = TextInputAction.done,
    this.validator,
    this.onSubmitted,
  });

  @override
  State<PasswordBox> createState() => _PasswordBoxState();
}

class _PasswordBoxState extends State<PasswordBox> {
  bool _hidden = true;

  @override
  Widget build(BuildContext context) {
    return Labeled(
      widget.label,
      help: widget.help,
      child: Semantics(
        label: widget.label,
        child: TextFormField(
          controller: widget.controller,
          obscureText: _hidden,
          autocorrect: false,
          enableSuggestions: false,
          textInputAction: widget.action,
          autofillHints: [widget.isNew ? AutofillHints.newPassword : AutofillHints.password],
          validator: widget.validator ?? notEmpty('Escribe tu contraseña.'),
          onFieldSubmitted: widget.onSubmitted == null ? null : (_) => widget.onSubmitted!(),
          decoration: InputDecoration(
            suffixIcon: IconButton(
              tooltip: _hidden ? 'Mostrar contraseña' : 'Ocultar contraseña',
              icon: Icon(_hidden ? LucideIcons.eye : LucideIcons.eyeOff, size: 21),
              onPressed: () => setState(() => _hidden = !_hidden),
            ),
          ),
        ),
      ),
    );
  }
}

FormFieldValidator<String> notEmpty(String message) =>
    (value) => value == null || value.trim().isEmpty ? message : null;

String? validateNewPassword(String? value) {
  if (value == null || value.isEmpty) {
    return 'Escribe una contraseña.';
  }
  return value.length < 8 || !value.contains(RegExp(r'\d'))
      ? 'Usa al menos 8 caracteres y un número.'
      : null;
}

String? validateEmail(String? value) {
  if (value == null || value.trim().isEmpty) {
    return 'Escribe tu correo.';
  }
  return RegExp(r'^[^@\s]+@[^@\s]+$').hasMatch(value.trim())
      ? null
      : 'Revisa el correo: le falta algo.';
}

class ChoiceTile extends StatelessWidget {
  final String title;
  final String? subtitle;
  final bool selected;
  final VoidCallback? onTap;

  const ChoiceTile({
    super.key,
    required this.title,
    this.subtitle,
    required this.selected,
    required this.onTap,
  });

  @override
  Widget build(BuildContext context) {
    final p = Palette.of(context);
    return Semantics(
      inMutuallyExclusiveGroup: true,
      checked: selected,
      child: Material(
        color: selected ? p.tint : p.sheet,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(8),
          side: BorderSide(color: selected ? p.boardText : p.lineStrong, width: selected ? 2 : 1),
        ),
        clipBehavior: Clip.antiAlias,
        child: InkWell(
          onTap: onTap,
          child: ConstrainedBox(
            constraints: const BoxConstraints(minHeight: 52),
            child: Padding(
              padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 10),
              child: Row(
                children: [
                  Icon(
                    selected ? Icons.radio_button_checked : Icons.radio_button_unchecked,
                    size: 22,
                    color: selected ? p.boardText : p.lineStrong,
                  ),
                  const SizedBox(width: 12),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          title,
                          style: TextStyle(
                            fontWeight: subtitle == null ? FontWeight.w400 : FontWeight.w700,
                          ),
                        ),
                        if (subtitle != null)
                          Text(subtitle!, style: Theme.of(context).textTheme.bodySmall),
                      ],
                    ),
                  ),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }
}

class CheckRow extends StatelessWidget {
  final bool value;
  final ValueChanged<bool>? onChanged;
  final Widget child;

  const CheckRow({super.key, required this.value, required this.onChanged, required this.child});

  @override
  Widget build(BuildContext context) {
    return MergeSemantics(
      child: InkWell(
        onTap: onChanged == null ? null : () => onChanged!(!value),
        borderRadius: BorderRadius.circular(8),
        child: Padding(
          padding: const EdgeInsets.symmetric(vertical: 4),
          child: Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              SizedBox(
                width: 40,
                height: 40,
                child: Checkbox(
                  value: value,
                  onChanged: onChanged == null ? null : (next) => onChanged!(next ?? false),
                ),
              ),
              const SizedBox(width: 4),
              Expanded(
                child: Padding(padding: const EdgeInsets.only(top: 8), child: child),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

Future<TimeOfDay?> pickTime(BuildContext context, TimeOfDay start, String title) => showTimePicker(
  context: context,
  initialTime: start,
  helpText: title,
  cancelText: 'Cancelar',
  confirmText: 'Listo',
);

class DateTimeBox extends StatelessWidget {
  final String label;
  final DateTime? value;
  final ValueChanged<DateTime?> onChanged;

  const DateTimeBox({super.key, required this.label, required this.value, required this.onChanged});

  Future<void> _pick(BuildContext context) async {
    final now = DateTime.now();
    final start = value ?? DateTime(now.year, now.month, now.day + 1, 18);
    final day = await showDatePicker(
      context: context,
      initialDate: start,
      firstDate: start.isBefore(now) ? start : now,
      lastDate: DateTime(now.year + 2, 12, 31),
      helpText: label,
      cancelText: 'Cancelar',
      confirmText: 'Seguir',
    );
    if (day == null || !context.mounted) {
      return;
    }
    final time = await pickTime(context, TimeOfDay.fromDateTime(start), 'Hora');
    if (time != null) {
      onChanged(DateTime(day.year, day.month, day.day, time.hour, time.minute));
    }
  }

  @override
  Widget build(BuildContext context) {
    final p = Palette.of(context);
    return Labeled(
      label,
      optional: true,
      child: Row(
        children: [
          Expanded(
            child: OutlinedButton.icon(
              style: OutlinedButton.styleFrom(
                alignment: Alignment.centerLeft,
                backgroundColor: p.sheet,
              ),
              onPressed: () => _pick(context),
              icon: const Icon(LucideIcons.calendarClock, size: 20),
              label: Text(
                value == null ? 'Sin fecha' : Dates.capital(Dates.when(value!)),
                style: const TextStyle(fontWeight: FontWeight.w600),
              ),
            ),
          ),
          if (value != null)
            IconButton(
              tooltip: 'Quitar la fecha',
              onPressed: () => onChanged(null),
              icon: const Icon(LucideIcons.x, size: 21),
            ),
        ],
      ),
    );
  }
}

enum ActionLook { filled, outlined, plain, yellow, danger }

class ActionButton extends StatefulWidget {
  final String text;
  final IconData? icon;
  final ActionLook look;
  final bool wide;
  final Future<void> Function()? onPressed;

  const ActionButton(
    this.text, {
    super.key,
    this.icon,
    this.look = ActionLook.filled,
    this.wide = false,
    required this.onPressed,
  });

  @override
  State<ActionButton> createState() => _ActionButtonState();
}

class _ActionButtonState extends State<ActionButton> {
  bool _busy = false;

  Future<void> _run() async {
    if (_busy) {
      return;
    }
    setState(() => _busy = true);
    try {
      await widget.onPressed!();
    } on ApiException catch (error) {
      showMessage(error.message, bad: true);
    } finally {
      if (mounted) {
        setState(() => _busy = false);
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    final p = Palette.of(context);
    final onPressed = widget.onPressed == null ? null : _run;
    final busy = _busy && (ModalRoute.isCurrentOf(context) ?? true);
    final icon = busy
        ? const SizedBox(width: 19, height: 19, child: CircularProgressIndicator(strokeWidth: 2.4))
        : widget.icon == null
        ? null
        : Icon(widget.icon, size: 20);
    final label = Text(widget.text, textAlign: TextAlign.center);
    final size = widget.wide ? const Size(double.infinity, 52) : null;

    return switch (widget.look) {
      ActionLook.outlined => OutlinedButton.icon(
        onPressed: onPressed,
        style: OutlinedButton.styleFrom(minimumSize: size),
        icon: icon,
        label: label,
      ),
      ActionLook.plain => TextButton.icon(
        onPressed: onPressed,
        style: TextButton.styleFrom(minimumSize: size),
        icon: icon,
        label: label,
      ),
      ActionLook.danger => OutlinedButton.icon(
        onPressed: onPressed,
        style: OutlinedButton.styleFrom(
          minimumSize: size,
          foregroundColor: p.pen,
          side: BorderSide(color: p.pen),
        ),
        icon: icon,
        label: label,
      ),
      _ => FilledButton.icon(
        onPressed: onPressed,
        style: FilledButton.styleFrom(
          minimumSize: size,
          backgroundColor: widget.look == ActionLook.yellow ? Palette.pencil : null,
          foregroundColor: widget.look == ActionLook.yellow ? Palette.onPencil : null,
          iconColor: widget.look == ActionLook.yellow ? Palette.onPencil : Colors.white,
        ),
        icon: icon == null || !busy
            ? icon
            : SizedBox(
                width: 19,
                height: 19,
                child: CircularProgressIndicator(
                  strokeWidth: 2.4,
                  color: widget.look == ActionLook.yellow ? Palette.onPencil : Colors.white,
                ),
              ),
        label: label,
      ),
    };
  }
}

class FormError extends StatelessWidget {
  final String? message;

  const FormError(this.message, {super.key});

  @override
  Widget build(BuildContext context) {
    if (message == null) {
      return const SizedBox.shrink();
    }
    return Padding(
      padding: const EdgeInsets.only(bottom: 16),
      child: Semantics(
        liveRegion: true,
        child: NoticeBox.text(message!, icon: LucideIcons.circleAlert, tone: TagTone.red),
      ),
    );
  }
}
