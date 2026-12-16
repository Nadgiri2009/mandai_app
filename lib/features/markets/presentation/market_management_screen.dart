import 'package:material_ui/material_ui.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../app/providers.dart';
import '../../../core/network/api_exception.dart';
import '../../../features/auth/application/auth_controller.dart';
import '../../../l10n/generated/app_localizations.dart';
import '../application/market_providers.dart';
import '../data/market_repository.dart';

class MarketManagementScreen extends ConsumerWidget {
  const MarketManagementScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final strings = AppLocalizations.of(context)!;
    final role = ref.watch(authControllerProvider).asData?.value?.user.role;
    if (role != 'SuperAdmin' && role != 'Admin') {
      return Scaffold(
        appBar: AppBar(title: Text(strings.manageMarkets)),
        body: Center(child: Text(strings.accessDenied)),
      );
    }

    final markets = ref.watch(marketManagementListProvider);
    return Scaffold(
      appBar: AppBar(
        title: Text(strings.manageMarkets),
        actions: [
          IconButton(
            tooltip: strings.refresh,
            onPressed: () => ref.invalidate(marketManagementListProvider),
            icon: const Icon(Icons.refresh),
          ),
        ],
      ),
      floatingActionButton: FloatingActionButton.extended(
        onPressed: () => _editMarket(context, ref),
        icon: const Icon(Icons.add),
        label: Text(strings.createMarket),
      ),
      body: markets.when(
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (error, stackTrace) => _MarketManagementError(
          message: error is ApiException ? error.message : strings.marketLoadFailed,
          onRetry: () => ref.invalidate(marketManagementListProvider),
        ),
        data: (items) {
          if (items.isEmpty) return Center(child: Text(strings.noData));
          return ListView.separated(
            padding: const EdgeInsets.symmetric(vertical: 8),
            itemCount: items.length,
            separatorBuilder: (context, index) => const Divider(height: 1),
            itemBuilder: (context, index) {
              final market = items[index];
              return ListTile(
                leading: CircleAvatar(
                  child: Icon(
                    market.isActive ? Icons.storefront_outlined : Icons.store,
                  ),
                ),
                title: Row(
                  children: [
                    Expanded(
                      child: Text(
                        market.marketName,
                        maxLines: 1,
                        overflow: TextOverflow.ellipsis,
                      ),
                    ),
                    if (!market.isActive) ...[
                      const SizedBox(width: 8),
                      Chip(label: Text(strings.inactive)),
                    ],
                  ],
                ),
                subtitle: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Text(
                      [
                        market.marketCode,
                        if (market.ward?.isNotEmpty == true) market.ward!,
                      ].join(' · '),
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                    ),
                    if (market.address?.isNotEmpty == true)
                      Text(
                        market.address!,
                        maxLines: 1,
                        overflow: TextOverflow.ellipsis,
                      ),
                  ],
                ),
                trailing: Row(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    IconButton(
                      tooltip: strings.editMarket,
                      onPressed: () => _editMarket(context, ref, market),
                      icon: const Icon(Icons.edit_outlined),
                    ),
                    if (market.isActive)
                      IconButton(
                        tooltip: strings.deactivate,
                        onPressed: () =>
                            _deactivateMarket(context, ref, market),
                        icon: const Icon(Icons.block_outlined),
                      ),
                  ],
                ),
              );
            },
          );
        },
      ),
    );
  }

  Future<void> _editMarket(
    BuildContext context,
    WidgetRef ref, [
    Market? market,
  ]) async {
    final strings = AppLocalizations.of(context)!;
    final values = await showDialog<_MarketValues>(
      context: context,
      builder: (context) => _MarketFormDialog(market: market),
    );
    if (values == null || !context.mounted) return;

    final repository = ref.read(marketRepositoryProvider);
    try {
      if (market == null) {
        await repository.create(values.toJson());
      } else {
        await repository.update(market.marketId, values.toJson());
      }
      if (!context.mounted) return;
      ref.invalidate(marketManagementListProvider);
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text(strings.marketSaved)),
      );
    } on ApiException catch (error) {
      if (!context.mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text(error.message)),
      );
    }
  }

  Future<void> _deactivateMarket(
    BuildContext context,
    WidgetRef ref,
    Market market,
  ) async {
    final strings = AppLocalizations.of(context)!;
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (context) => AlertDialog(
        title: Text(strings.deactivate),
        content: Text(strings.deactivateMarketConfirmation),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(context, false),
            child: Text(strings.cancel),
          ),
          FilledButton(
            onPressed: () => Navigator.pop(context, true),
            child: Text(strings.deactivate),
          ),
        ],
      ),
    );
    if (confirmed != true || !context.mounted) return;

    try {
      await ref.read(marketRepositoryProvider).deactivate(market.marketId);
      if (!context.mounted) return;
      ref.invalidate(marketManagementListProvider);
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text(strings.marketDeactivated)),
      );
    } on ApiException catch (error) {
      if (!context.mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text(error.message)),
      );
    }
  }
}

class _MarketFormDialog extends StatefulWidget {
  const _MarketFormDialog({this.market});

  final Market? market;

  @override
  State<_MarketFormDialog> createState() => _MarketFormDialogState();
}

class _MarketFormDialogState extends State<_MarketFormDialog> {
  final _formKey = GlobalKey<FormState>();
  late final TextEditingController _codeController;
  late final TextEditingController _nameController;
  late final TextEditingController _nameMrController;
  late final TextEditingController _addressController;
  late final TextEditingController _wardController;

  @override
  void initState() {
    super.initState();
    final market = widget.market;
    _codeController = TextEditingController(text: market?.marketCode ?? '');
    _nameController = TextEditingController(text: market?.marketName ?? '');
    _nameMrController = TextEditingController(text: market?.marketNameMr ?? '');
    _addressController = TextEditingController(text: market?.address ?? '');
    _wardController = TextEditingController(text: market?.ward ?? '');
  }

  @override
  void dispose() {
    _codeController.dispose();
    _nameController.dispose();
    _nameMrController.dispose();
    _addressController.dispose();
    _wardController.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final strings = AppLocalizations.of(context)!;
    return AlertDialog(
      title: Text(widget.market == null ? strings.createMarket : strings.editMarket),
      content: SizedBox(
        width: 480,
        child: SingleChildScrollView(
          child: Form(
            key: _formKey,
            child: Column(
              mainAxisSize: MainAxisSize.min,
              children: [
                TextFormField(
                  controller: _codeController,
                  maxLength: 10,
                  textCapitalization: TextCapitalization.characters,
                  decoration: InputDecoration(labelText: strings.marketCode),
                  validator: (value) => value == null || value.trim().isEmpty
                      ? strings.marketCodeRequired
                      : null,
                ),
                TextFormField(
                  controller: _nameController,
                  maxLength: 150,
                  decoration: InputDecoration(labelText: strings.marketName),
                  validator: (value) => value == null || value.trim().isEmpty
                      ? strings.marketNameRequired
                      : null,
                ),
                TextFormField(
                  controller: _nameMrController,
                  maxLength: 150,
                  decoration: InputDecoration(
                    labelText: strings.marketNameMarathi,
                  ),
                ),
                TextFormField(
                  controller: _addressController,
                  maxLength: 300,
                  decoration: InputDecoration(labelText: strings.address),
                ),
                TextFormField(
                  controller: _wardController,
                  maxLength: 50,
                  decoration: InputDecoration(labelText: strings.ward),
                ),
              ],
            ),
          ),
        ),
      ),
      actions: [
        TextButton(
          onPressed: () => Navigator.pop(context),
          child: Text(strings.cancel),
        ),
        FilledButton(
          onPressed: _submit,
          child: Text(strings.save),
        ),
      ],
    );
  }

  void _submit() {
    if (!_formKey.currentState!.validate()) return;
    Navigator.pop(
      context,
      _MarketValues(
        marketCode: _codeController.text.trim().toUpperCase(),
        marketName: _nameController.text.trim(),
        marketNameMr: _nameMrController.text.trim(),
        address: _addressController.text.trim(),
        ward: _wardController.text.trim(),
      ),
    );
  }
}

class _MarketValues {
  const _MarketValues({
    required this.marketCode,
    required this.marketName,
    required this.marketNameMr,
    required this.address,
    required this.ward,
  });

  final String marketCode;
  final String marketName;
  final String marketNameMr;
  final String address;
  final String ward;

  Map<String, dynamic> toJson() => {
    'marketCode': marketCode,
    'marketName': marketName,
    'marketNameMr': marketNameMr,
    'address': address,
    'ward': ward,
  };
}

class _MarketManagementError extends StatelessWidget {
  const _MarketManagementError({required this.message, required this.onRetry});

  final String message;
  final VoidCallback onRetry;

  @override
  Widget build(BuildContext context) => Center(
    child: Padding(
      padding: const EdgeInsets.all(24),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          Text(message, textAlign: TextAlign.center),
          const SizedBox(height: 16),
          OutlinedButton(
            onPressed: onRetry,
            child: Text(AppLocalizations.of(context)!.retry),
          ),
        ],
      ),
    ),
  );
}
