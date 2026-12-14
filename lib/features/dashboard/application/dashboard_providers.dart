import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../app/providers.dart';
import '../data/dashboard_repository.dart';

final dashboardProvider = FutureProvider.autoDispose
    .family<DashboardSummary, String>((ref, dateRange) {
      final dates = dateRange.split('|');
      if (dates.length != 2) {
        throw const FormatException('Invalid dashboard date range.');
      }
      final fromDate = DateTime.parse(dates[0]);
      final toDate = DateTime.parse(dates[1]);
      return ref
          .watch(dashboardRepositoryProvider)
          .load(fromDate: fromDate, toDate: toDate);
    });
