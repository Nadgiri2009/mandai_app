import '../../../core/network/api_client.dart';

class Market {
  const Market({
    required this.marketId,
    required this.marketCode,
    required this.marketName,
    required this.marketNameMr,
    required this.address,
    required this.ward,
    required this.isActive,
  });

  final int marketId;
  final String marketCode;
  final String marketName;
  final String? marketNameMr;
  final String? address;
  final String? ward;
  final bool isActive;

  factory Market.fromJson(Map<String, dynamic> json) => Market(
    marketId: _requiredInt(json, 'marketId'),
    marketCode: _requiredString(json, 'marketCode'),
    marketName: _requiredString(json, 'marketName'),
    marketNameMr: json['marketNameMr'] as String?,
    address: json['address'] as String?,
    ward: json['ward'] as String?,
    isActive: json['isActive'] == true,
  );
}

class MarketRepository {
  const MarketRepository(this._apiClient);

  final ApiClient _apiClient;

  Future<List<Market>> list() async {
    return _loadMarkets('/api/v1/markets');
  }

  Future<List<Market>> listForManagement() async {
    return _loadMarkets('/api/v1/masters/markets');
  }

  Future<void> create(Map<String, dynamic> values) async {
    await _apiClient.post<dynamic>('/api/v1/masters/markets', data: values);
  }

  Future<void> update(int marketId, Map<String, dynamic> values) async {
    await _apiClient.put<dynamic>(
      '/api/v1/masters/markets/$marketId',
      data: values,
    );
  }

  Future<void> deactivate(int marketId) async {
    await _apiClient.post<dynamic>(
      '/api/v1/masters/markets/$marketId/deactivate',
    );
  }

  Future<List<Market>> _loadMarkets(String path) async {
    final response = await _apiClient.get<List<dynamic>>(path);
    final data = response.data;
    if (data == null) {
      throw const FormatException('The market response was empty.');
    }
    return data.map((item) {
      if (item is! Map<String, dynamic>) {
        throw const FormatException('The market response has an invalid item.');
      }
      return Market.fromJson(item);
    }).toList(growable: false);
  }
}

int _requiredInt(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is int) return value;
  throw FormatException('The market response is missing $key.');
}

String _requiredString(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is String) return value;
  throw FormatException('The market response is missing $key.');
}
