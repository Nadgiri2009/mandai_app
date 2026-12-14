import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../app/providers.dart';
import '../data/report_repository.dart';

final reportRepositoryProvider = Provider<ReportRepository>(
  (ref) => ReportRepository(ref.watch(apiClientProvider)),
);

final reportProvider = FutureProvider.autoDispose
    .family<ReportResult, ReportQuery>(
      (ref, query) => ref.watch(reportRepositoryProvider).load(query),
    );
