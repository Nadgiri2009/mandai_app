import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../app/providers.dart';
import '../../../shared/models/paged_result.dart';
import '../data/receipt_repository.dart';

final receiptTypeListProvider = FutureProvider.autoDispose(
  (ref) => ref.watch(receiptTypeRepositoryProvider).list(),
);

final pethListProvider = FutureProvider.autoDispose(
  (ref) => ref.watch(receiptMasterRepositoryProvider).peths(),
);

final zoneListProvider = FutureProvider.autoDispose(
  (ref) => ref.watch(receiptMasterRepositoryProvider).zones(),
);

final receiptFieldConfigurationProvider = FutureProvider.autoDispose(
  (ref) => ref.watch(receiptFieldConfigurationRepositoryProvider).list(),
);

final receiptListProvider = FutureProvider.autoDispose
    .family<PagedResult<ReceiptListItem>, ReceiptQuery>((ref, query) {
      return ref
          .watch(receiptRepositoryProvider)
          .search(
            query: query.search,
            marketId: query.marketId,
            receiptTypeId: query.receiptTypeId,
            status: query.status,
            paymentMode: query.paymentMode,
            fromDate: query.fromDate,
            toDate: query.toDate,
            dashboardMetric: query.dashboardMetric,
            page: query.page,
            pageSize: query.pageSize,
          );
    });

final receiptDetailsProvider = FutureProvider.autoDispose
    .family<ReceiptDetails, int>(
      (ref, receiptId) =>
          ref.watch(receiptRepositoryProvider).details(receiptId),
    );

class ReceiptQuery {
  const ReceiptQuery({
    this.search = '',
    this.marketId,
    this.receiptTypeId,
    this.status,
    this.paymentMode,
    this.fromDate,
    this.toDate,
    this.dashboardMetric,
    this.page = 1,
    this.pageSize = 20,
  });

  final String search;
  final int? marketId;
  final int? receiptTypeId;
  final String? status;
  final String? paymentMode;
  final DateTime? fromDate;
  final DateTime? toDate;
  final String? dashboardMetric;
  final int page;
  final int pageSize;

  @override
  bool operator ==(Object other) =>
      other is ReceiptQuery &&
      other.search == search &&
      other.marketId == marketId &&
      other.receiptTypeId == receiptTypeId &&
      other.status == status &&
      other.paymentMode == paymentMode &&
      other.fromDate == fromDate &&
      other.toDate == toDate &&
      other.dashboardMetric == dashboardMetric &&
      other.page == page &&
      other.pageSize == pageSize;

  @override
  int get hashCode => Object.hash(
    search,
    marketId,
    receiptTypeId,
    status,
    paymentMode,
    fromDate,
    toDate,
    dashboardMetric,
    page,
    pageSize,
  );
}
