import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../app/providers.dart';
import '../../../shared/models/paged_result.dart';
import '../data/employee_repository.dart';

final employeeSearchProvider = FutureProvider.autoDispose
    .family<PagedResult<Employee>, ({String query, int page})>((ref, request) {
      return ref
          .watch(employeeRepositoryProvider)
          .search(request.query, page: request.page);
    });

final employeeRolesProvider = FutureProvider.autoDispose(
  (ref) => ref.watch(employeeRepositoryProvider).roles(),
);
