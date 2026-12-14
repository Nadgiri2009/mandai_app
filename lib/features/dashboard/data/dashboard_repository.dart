import '../../../core/network/api_client.dart';

class DashboardRepository {
  const DashboardRepository(this._apiClient);

  final ApiClient _apiClient;

  Future<DashboardSummary> load({
    required DateTime fromDate,
    required DateTime toDate,
  }) async {
    final response = await _apiClient.get<Map<String, dynamic>>(
      '/api/v1/dashboard',
      queryParameters: {
        'fromDate': _dateOnly(fromDate),
        'toDate': _dateOnly(toDate),
      },
    );
    final data = response.data;
    if (data == null) {
      throw const FormatException('The dashboard response was empty.');
    }
    return DashboardSummary.fromJson(data);
  }
}

class DashboardSummary {
  const DashboardSummary({
    required this.todayTotal,
    required this.monthTotal,
    required this.cashTotal,
    required this.onlineTotal,
    required this.paidReceiptCount,
    required this.pendingReceiptCount,
    required this.markets,
    required this.employees,
  });

  final double todayTotal;
  final double monthTotal;
  final double cashTotal;
  final double onlineTotal;
  final int paidReceiptCount;
  final int pendingReceiptCount;
  final List<CollectionBreakdown> markets;
  final List<CollectionBreakdown> employees;

  factory DashboardSummary.fromJson(Map<String, dynamic> json) =>
      DashboardSummary(
        todayTotal: _requiredDouble(json, 'todayTotal'),
        monthTotal: _requiredDouble(json, 'monthTotal'),
        cashTotal: _requiredDouble(json, 'cashTotal'),
        onlineTotal: _requiredDouble(json, 'onlineTotal'),
        paidReceiptCount: _requiredInt(json, 'paidReceiptCount'),
        pendingReceiptCount: _requiredInt(json, 'pendingReceiptCount'),
        markets: _breakdowns(json, 'markets'),
        employees: _breakdowns(json, 'employees'),
      );
}

class CollectionBreakdown {
  const CollectionBreakdown({
    required this.name,
    required this.amount,
    required this.receiptCount,
  });

  final String name;
  final double amount;
  final int receiptCount;

  factory CollectionBreakdown.fromJson(Map<String, dynamic> json) =>
      CollectionBreakdown(
        name: _requiredString(json, 'name'),
        amount: _requiredDouble(json, 'totalAmount'),
        receiptCount: _requiredInt(json, 'receiptCount'),
      );
}

List<CollectionBreakdown> _breakdowns(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is! List) {
    throw FormatException('The dashboard response is missing $key.');
  }
  return value
      .map((item) {
        if (item is! Map<String, dynamic>) {
          throw FormatException('Invalid $key dashboard row.');
        }
        return CollectionBreakdown.fromJson(item);
      })
      .toList(growable: false);
}

String _dateOnly(DateTime value) =>
    '${value.year.toString().padLeft(4, '0')}-'
    '${value.month.toString().padLeft(2, '0')}-'
    '${value.day.toString().padLeft(2, '0')}';

double _requiredDouble(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is num) return value.toDouble();
  throw FormatException('The dashboard response is missing $key.');
}

int _requiredInt(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is int) return value;
  throw FormatException('The dashboard response is missing $key.');
}

String _requiredString(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is String) return value;
  throw const FormatException('Invalid dashboard label.');
}
