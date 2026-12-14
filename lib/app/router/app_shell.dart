import 'package:material_ui/material_ui.dart';
import 'package:go_router/go_router.dart';

import '../../l10n/generated/app_localizations.dart';

class AppShell extends StatelessWidget {
  const AppShell({
    required this.location,
    required this.child,
    super.key,
  });

  final Widget child;
  final String location;

  static const _destinations = [
    _Destination('/dashboard', Icons.dashboard_outlined),
    _Destination('/receipts', Icons.receipt_long_outlined),
    _Destination('/markets', Icons.storefront_outlined),
    _Destination('/customers', Icons.people_outline),
    _Destination('/more', Icons.more_horiz),
  ];

  int get _selectedIndex {
    final path = Uri.tryParse(location)?.path ?? location;
    for (var index = 0; index < _destinations.length; index++) {
      if (path == _destinations[index].location ||
          path.startsWith('${_destinations[index].location}/')) {
        return index;
      }
    }
    return 4;
  }

  void _navigate(BuildContext context, int index) {
    context.go(_destinations[index].location);
  }

  @override
  Widget build(BuildContext context) {
    final strings = AppLocalizations.of(context)!;
    final labels = [
      strings.dashboard,
      strings.receipts,
      strings.markets,
      strings.customers,
      'More',
    ];
    final selected = _selectedIndex;
    return LayoutBuilder(
      builder: (context, constraints) {
        if (constraints.maxWidth >= 760) {
          return Scaffold(
            body: Row(
              children: [
                NavigationRail(
                  selectedIndex: selected,
                  onDestinationSelected: (index) => _navigate(context, index),
                  labelType: NavigationRailLabelType.all,
                  destinations: [
                    for (var index = 0; index < _destinations.length; index++)
                      NavigationRailDestination(
                        icon: Icon(_destinations[index].icon),
                        label: Text(labels[index]),
                      ),
                  ],
                ),
                const VerticalDivider(width: 1),
                Expanded(child: child),
              ],
            ),
          );
        }
        return Scaffold(
          body: child,
          bottomNavigationBar: NavigationBar(
            selectedIndex: selected,
            onDestinationSelected: (index) => _navigate(context, index),
            destinations: [
              for (var index = 0; index < _destinations.length; index++)
                NavigationDestination(
                  icon: Icon(_destinations[index].icon),
                  label: labels[index],
                ),
            ],
          ),
        );
      },
    );
  }
}

class _Destination {
  const _Destination(this.location, this.icon);

  final String location;
  final IconData icon;
}
