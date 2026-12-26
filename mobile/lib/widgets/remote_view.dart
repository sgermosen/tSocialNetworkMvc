import 'dart:async';

import 'package:lucide_icons_flutter/lucide_icons.dart';
import 'package:material_ui/material_ui.dart';
import 'package:provider/provider.dart';

import '../services/api_client.dart';
import '../state/session_state.dart';
import '../theme.dart';
import '../utils/navigation.dart';
import 'pieces.dart';

class Remote<T> extends ChangeNotifier {
  final Future<T> Function() _fetch;
  T? data;
  ApiException? error;
  DateTime loadedAt = DateTime(2000);
  int _turn = 0;
  bool _closed = false;

  Remote(this._fetch);

  Future<void> load() async {
    final turn = ++_turn;
    loadedAt = DateTime.now();
    try {
      final value = await _fetch();
      if (turn != _turn || _closed) {
        return;
      }
      data = value;
      error = null;
    } on ApiException catch (problem) {
      if (turn != _turn || _closed) {
        return;
      }
      error = problem;
      if (problem.isGone) {
        data = null;
      }
    }
    notifyListeners();
  }

  void put(T value) {
    if (_closed) {
      return;
    }
    _turn++;
    data = value;
    error = null;
    notifyListeners();
  }

  @override
  void dispose() {
    _closed = true;
    super.dispose();
  }
}

class RemoteView<T> extends StatefulWidget {
  final Remote<T> remote;
  final Widget Function(BuildContext context, T data) builder;
  final Widget Function(Widget content)? placeholder;
  final bool live;
  final bool refreshable;

  const RemoteView({
    super.key,
    required this.remote,
    required this.builder,
    this.placeholder,
    this.live = true,
    this.refreshable = true,
  });

  @override
  State<RemoteView<T>> createState() => _RemoteViewState<T>();
}

class _RemoteViewState<T> extends State<RemoteView<T>> with RouteAware {
  late final SessionState _session = context.read<SessionState>();
  final List<StreamSubscription<Object?>> _subscriptions = [];
  ModalRoute<void>? _route;
  bool _active = true;
  bool _stale = false;
  Timer? _timer;

  bool get _visible => _active && (_route?.isCurrent ?? true);

  @override
  void initState() {
    super.initState();
    widget.remote.load();
    _session.api.client.changes.addListener(_changed);
    _subscriptions.addAll([
      _session.live.notices.listen((_) => _arrived()),
      _session.live.classes.listen((_) => _arrived()),
      _session.live.reconnections.listen((_) => _arrived()),
    ]);
  }

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    final route = ModalRoute.of(context);
    if (route != null && route != _route) {
      routeObserver.unsubscribe(this);
      _route = route;
      routeObserver.subscribe(this, route);
    }
    _active = TabScope.isActive(context);
    if (_active && _stale) {
      _reload();
    }
  }

  @override
  void didPopNext() {
    if (_stale && _active) {
      _reload();
    }
  }

  void _changed() {
    if (!_visible) {
      _stale = true;
    }
  }

  void _arrived() {
    if (!widget.live) {
      return;
    }
    if (!_visible) {
      _stale = true;
      return;
    }
    final rest = const Duration(seconds: 3) - DateTime.now().difference(widget.remote.loadedAt);
    _timer ??= Timer(
      rest > const Duration(milliseconds: 500) ? rest : const Duration(milliseconds: 500),
      _reload,
    );
  }

  void _reload() {
    _timer?.cancel();
    _timer = null;
    _stale = false;
    if (mounted) {
      widget.remote.load();
    }
  }

  @override
  void dispose() {
    _timer?.cancel();
    for (final subscription in _subscriptions) {
      subscription.cancel();
    }
    _session.api.client.changes.removeListener(_changed);
    routeObserver.unsubscribe(this);
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return ListenableBuilder(
      listenable: widget.remote,
      builder: (context, _) {
        final data = widget.remote.data;
        final error = widget.remote.error;
        if (data == null) {
          final content = error == null
              ? const LoadingPage()
              : ErrorPage(error: error, onRetry: widget.remote.load);
          return widget.placeholder?.call(content) ?? content;
        }

        final content = widget.builder(context, data);
        if (!widget.refreshable) {
          return content;
        }
        return Column(
          children: [
            if (error != null) const OfflineBanner(),
            Expanded(
              child: RefreshIndicator(
                color: Palette.of(context).boardText,
                backgroundColor: Palette.of(context).sheet,
                onRefresh: widget.remote.load,
                child: content,
              ),
            ),
          ],
        );
      },
    );
  }
}

class OfflineBanner extends StatelessWidget {
  const OfflineBanner({super.key});

  @override
  Widget build(BuildContext context) {
    final p = Palette.of(context);
    return Container(
      width: double.infinity,
      color: p.warnSoft,
      padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
      child: Text(
        'Sin conexión. Esto es lo último que se cargó.',
        textAlign: TextAlign.center,
        style: TextStyle(fontSize: 14.5, fontWeight: FontWeight.w600, color: p.warn),
      ),
    );
  }
}

class LoadingPage extends StatefulWidget {
  const LoadingPage({super.key});

  @override
  State<LoadingPage> createState() => _LoadingPageState();
}

class _LoadingPageState extends State<LoadingPage> with SingleTickerProviderStateMixin {
  late final AnimationController _pulse = AnimationController(
    vsync: this,
    duration: const Duration(milliseconds: 900),
    lowerBound: .45,
  );

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    if (MediaQuery.disableAnimationsOf(context)) {
      _pulse.value = .8;
    } else {
      _pulse.repeat(reverse: true);
    }
  }

  @override
  void dispose() {
    _pulse.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final p = Palette.of(context);
    Widget bar(double height, [double factor = 1]) => FractionallySizedBox(
      widthFactor: factor,
      child: Container(
        height: height,
        decoration: BoxDecoration(color: p.well, borderRadius: BorderRadius.circular(8)),
      ),
    );

    return Semantics(
      label: 'Cargando',
      child: FadeTransition(
        opacity: _pulse,
        child: SingleChildScrollView(
          physics: const NeverScrollableScrollPhysics(),
          padding: const EdgeInsets.all(16),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              bar(120),
              const SizedBox(height: 22),
              bar(22, .45),
              const SizedBox(height: 14),
              for (var i = 0; i < 4; i++) ...[bar(74), const SizedBox(height: 12)],
            ],
          ),
        ),
      ),
    );
  }
}

class ErrorPage extends StatelessWidget {
  final ApiException error;
  final Future<void> Function() onRetry;

  const ErrorPage({super.key, required this.error, required this.onRetry});

  @override
  Widget build(BuildContext context) {
    return RefreshIndicator(
      onRefresh: onRetry,
      child: PageBody(
        children: [
          const SizedBox(height: 24),
          EmptyState(
            icon: error.isOffline ? LucideIcons.wifiOff : LucideIcons.searchX,
            title: error.isOffline ? 'No hay conexión' : 'No pudimos abrir esto',
            text: error.isOffline
                ? 'Revisa tu internet. Lo que ya escribiste no se pierde.'
                : error.message,
            actions: [
              OutlinedButton.icon(
                onPressed: onRetry,
                icon: const Icon(LucideIcons.refreshCw, size: 19),
                label: const Text('Intentar otra vez'),
              ),
            ],
          ),
        ],
      ),
    );
  }
}
