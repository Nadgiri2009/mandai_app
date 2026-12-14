import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../app/providers.dart';
import '../../../shared/models/paged_result.dart';
import '../data/audit_log_repository.dart';

final auditLogRepositoryProvider = Provider<AuditLogRepository>(
  (ref) => AuditLogRepository(ref.watch(apiClientProvider)),
);

final auditLogProvider = FutureProvider.autoDispose
    .family<PagedResult<AuditLogItem>, AuditLogQuery>(
      (ref, query) => ref.watch(auditLogRepositoryProvider).search(query),
    );
