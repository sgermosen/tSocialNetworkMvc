import 'package:material_ui/material_ui.dart';

final RouteObserver<ModalRoute<void>> routeObserver = RouteObserver<ModalRoute<void>>();
final GlobalKey<NavigatorState> navigatorKey = GlobalKey<NavigatorState>();
final GlobalKey<ScaffoldMessengerState> messengerKey = GlobalKey<ScaffoldMessengerState>();

Future<T?> openScreen<T>(BuildContext context, Widget screen) =>
    Navigator.of(context).push<T>(MaterialPageRoute(builder: (_) => screen));

void showMessage(String text, {bool bad = false}) {
  final messenger = messengerKey.currentState;
  messenger?.hideCurrentSnackBar();
  messenger?.showSnackBar(
    SnackBar(
      content: Text(text),
      duration: Duration(seconds: bad ? 6 : 4),
      showCloseIcon: bad,
    ),
  );
}

class TabScope extends InheritedWidget {
  final bool active;

  const TabScope({super.key, required this.active, required super.child});

  static bool isActive(BuildContext context) =>
      context.dependOnInheritedWidgetOfExactType<TabScope>()?.active ?? true;

  @override
  bool updateShouldNotify(TabScope old) => old.active != active;
}
