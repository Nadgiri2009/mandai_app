import '../../../core/network/api_client.dart';

class Peth {
  const Peth({
    required this.pethId,
    required this.externalPethId,
    required this.nameMr,
    required this.nameEn,
  });

  final int pethId;
  final int externalPethId;
  final String nameMr;
  final String nameEn;

  factory Peth.fromJson(Map<String, dynamic> json) => Peth(
    pethId: _requiredInt(json, 'pethId'),
    externalPethId: _requiredInt(json, 'externalPethId'),
    nameMr: _requiredString(json, 'pethNameMr'),
    nameEn: _requiredString(json, 'pethNameEn'),
  );
}

class Zone {
  const Zone({required this.zoneId, required this.name, required this.nameMr});

  final int zoneId;
  final String name;
  final String? nameMr;

  factory Zone.fromJson(Map<String, dynamic> json) => Zone(
    zoneId: _requiredInt(json, 'zoneId'),
    name: _requiredString(json, 'zoneName'),
    nameMr: json['zoneNameMr'] as String?,
  );
}

class ReceiptMasterRepository {
  const ReceiptMasterRepository(this._apiClient);

  final ApiClient _apiClient;

  Future<List<Peth>> peths() async {
    final response = await _apiClient.get<List<dynamic>>('/api/v1/peths');
    final data = response.data;
    if (data == null) {
      throw const FormatException('The Peth list response was empty.');
    }
    return data
        .map((item) {
          if (item is! Map<String, dynamic>) {
            throw const FormatException('The Peth list response was invalid.');
          }
          return Peth.fromJson(item);
        })
        .toList(growable: false);
  }

  Future<List<Zone>> zones() async {
    final response = await _apiClient.get<List<dynamic>>('/api/v1/zones');
    final data = response.data;
    if (data == null) {
      throw const FormatException('The Zone list response was empty.');
    }
    return data
        .map((item) {
          if (item is! Map<String, dynamic>) {
            throw const FormatException('The Zone list response was invalid.');
          }
          return Zone.fromJson(item);
        })
        .toList(growable: false);
  }
}

int _requiredInt(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is int) return value;
  throw FormatException('The master response is missing $key.');
}

String _requiredString(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is String) return value;
  throw FormatException('The master response is missing $key.');
}
