import 'package:material_ui/material_ui.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../app/providers.dart';
import '../../../features/auth/application/auth_controller.dart';
import '../../../l10n/generated/app_localizations.dart';

class ProfileScreen extends ConsumerWidget {
  const ProfileScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final strings = AppLocalizations.of(context)!;
    final session = ref.watch(authControllerProvider).asData?.value;
    final user = session?.user;
    if (user == null) {
      return Scaffold(
        appBar: AppBar(title: Text(strings.profile)),
        body: const Center(child: CircularProgressIndicator()),
      );
    }

    return Scaffold(
      appBar: AppBar(title: Text(strings.profile)),
      body: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          Card(
            child: Padding(
              padding: const EdgeInsets.all(20),
              child: Column(
                children: [
                  CircleAvatar(
                    radius: 34,
                    child: Text(
                      user.fullName.isEmpty
                          ? '?'
                          : user.fullName.characters.first.toUpperCase(),
                      style: Theme.of(context).textTheme.headlineSmall,
                    ),
                  ),
                  const SizedBox(height: 12),
                  Text(
                    user.fullName,
                    style: Theme.of(context).textTheme.titleLarge,
                  ),
                  Text(user.role),
                ],
              ),
            ),
          ),
          Card(
            child: Column(
              children: [
                ListTile(
                  leading: const Icon(Icons.badge_outlined),
                  title: const Text('Employee serial number'),
                  subtitle: Text(user.employeeSerialNo.toString()),
                ),
                ListTile(
                  leading: const Icon(Icons.phone_outlined),
                  title: Text(strings.mobileNumber),
                  subtitle: Text(user.mobileNumber),
                ),
                ListTile(
                  leading: const Icon(Icons.storefront_outlined),
                  title: const Text('Assigned markets'),
                  subtitle: Text(
                    user.assignedMarkets.isEmpty
                        ? strings.noData
                        : user.assignedMarkets
                              .map((market) => market.marketName)
                              .join(', '),
                  ),
                ),
              ],
            ),
          ),
          Card(
            child: Column(
              children: [
                ListTile(
                  leading: const Icon(Icons.language),
                  title: Text(strings.language),
                  trailing: DropdownButton<String>(
                    value: ref.watch(localeProvider),
                    items: [
                      DropdownMenuItem(
                        value: 'en',
                        child: Text(strings.english),
                      ),
                      DropdownMenuItem(
                        value: 'mr',
                        child: Text(strings.marathi),
                      ),
                    ],
                    onChanged: (value) {
                      if (value != null) {
                        ref.read(localeProvider.notifier).setLocale(value);
                      }
                    },
                  ),
                ),
                const Divider(height: 1),
                ListTile(
                  leading: const Icon(Icons.verified_user_outlined),
                  title: const Text('Permissions'),
                  subtitle: Text(
                    user.permissions.isEmpty
                        ? strings.noData
                        : (user.permissions.toList()..sort()).join(', '),
                  ),
                ),
              ],
            ),
          ),
          const SizedBox(height: 12),
          OutlinedButton.icon(
            onPressed: () async {
              await ref.read(authControllerProvider.notifier).signOut();
            },
            icon: const Icon(Icons.logout),
            label: Text(strings.logout),
          ),
        ],
      ),
    );
  }
}
