import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../app/providers.dart';
import '../../../shared/models/paged_result.dart';
import '../data/customer_repository.dart';

final customerSearchProvider = FutureProvider.autoDispose
    .family<PagedResult<Customer>, String>((ref, query) {
      if (query.trim().isEmpty) {
        return const PagedResult(
          items: [],
          totalCount: 0,
          page: 1,
          pageSize: 20,
        );
      }
      return ref.watch(customerRepositoryProvider).search(query);
    });

final customerDetailsProvider = FutureProvider.autoDispose
    .family<CustomerDetails, int>(
      (ref, customerId) =>
          ref.watch(customerRepositoryProvider).details(customerId),
    );

final customerManagementProvider = FutureProvider.autoDispose
    .family<PagedResult<Customer>, ({String query, int page})>((ref, request) {
      return ref
          .watch(customerRepositoryProvider)
          .searchForManagement(request.query, page: request.page);
    });
