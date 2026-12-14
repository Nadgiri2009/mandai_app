import 'package:material_ui/material_ui.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/network/api_exception.dart';
import '../../../l10n/generated/app_localizations.dart';
import '../application/market_providers.dart';

class MarketListScreen extends ConsumerWidget {
  const MarketListScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final strings = AppLocalizations.of(context)!;
    final markets = ref.watch(marketListProvider);
    return Scaffold(
      appBar: AppBar(
        title: Text(strings.markets),
        actions: [
          IconButton(
            tooltip: strings.refresh,
            onPressed: () => ref.invalidate(marketListProvider),
            icon: const Icon(Icons.refresh),
          ),
        ],
      ),
      body: markets.when(
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (error, stackTrace) => _MarketError(
          message: error is ApiException
              ? error.message
              : 'Could not load markets.',
          onRetry: () => ref.invalidate(marketListProvider),
        ),
        data: (items) {
          if (items.isEmpty) {
            return Center(child: Text(strings.noData));
          }
          return LayoutBuilder(
            builder: (context, constraints) {
              final columns = constraints.maxWidth >= 1000
                  ? 3
                  : constraints.maxWidth >= 640
                  ? 2
                  : 1;
              return GridView.builder(
                padding: const EdgeInsets.all(16),
                gridDelegate: SliverGridDelegateWithFixedCrossAxisCount(
                  crossAxisCount: columns,
                  crossAxisSpacing: 12,
                  mainAxisSpacing: 12,
                  mainAxisExtent: 140,
                ),
                itemCount: items.length,
                itemBuilder: (context, index) {
                  final market = items[index];
                  final localizedName =
                      Localizations.localeOf(context).languageCode == 'mr' &&
                          market.marketNameMr != null &&
                          market.marketNameMr!.isNotEmpty
                      ? market.marketNameMr!
                      : market.marketName;
                  return Card(
                    child: Padding(
                      padding: const EdgeInsets.all(16),
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Text(
                            localizedName,
                            style: Theme.of(context).textTheme.titleMedium,
                          ),
                          const SizedBox(height: 8),
                          Text('${market.marketCode} · ${market.ward ?? ''}'),
                          if (market.address != null)
                            Text(
                              market.address!,
                              maxLines: 2,
                              overflow: TextOverflow.ellipsis,
                            ),
                        ],
                      ),
                    ),
                  );
                },
              );
            },
          );
        },
      ),
    );
  }
}

class _MarketError extends StatelessWidget {
  const _MarketError({required this.message, required this.onRetry});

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
