import '../../../core/network/api_client.dart';
import '../../../shared/models/paged_result.dart';

class CustomerProperty {
  const CustomerProperty({required this.number, required this.marketName});

  final String number;
  final String marketName;

  factory CustomerProperty.fromJson(Map<String, dynamic> json) =>
      CustomerProperty(
        number: _requiredString(json, 'otaGaleNo'),
        marketName: _requiredString(json, 'marketName'),
      );
}

class CustomerReceipt {
  const CustomerReceipt({
    required this.receiptId,
    required this.receiptNumber,
    required this.issueDate,
    required this.totalAmount,
    required this.status,
  });

  final int receiptId;
  final String receiptNumber;
  final DateTime issueDate;
  final double totalAmount;
  final String status;

  factory CustomerReceipt.fromJson(Map<String, dynamic> json) =>
      CustomerReceipt(
        receiptId: _requiredInt(json, 'receiptId'),
        receiptNumber: _requiredString(json, 'receiptNumber'),
        issueDate: _requiredDate(json, 'issueDate'),
        totalAmount: _requiredDouble(json, 'totalAmount'),
        status: _requiredString(json, 'status'),
      );
}

class Customer {
  const Customer({
    required this.customerId,
    required this.fullName,
    required this.mobileNumber,
    required this.email,
  });

  final int customerId;
  final String fullName;
  final String mobileNumber;
  final String? email;

  factory Customer.fromJson(Map<String, dynamic> json) => Customer(
    customerId: _requiredInt(json, 'customerId'),
    fullName: _requiredString(json, 'fullName'),
    mobileNumber: _requiredString(json, 'mobileNumber'),
    email: json['email'] as String?,
  );
}

class CustomerDetails {
  const CustomerDetails({
    required this.customerId,
    required this.fullName,
    required this.mobileNumber,
    required this.email,
    required this.properties,
    required this.receiptHistory,
  });

  final int customerId;
  final String fullName;
  final String mobileNumber;
  final String? email;
  final List<CustomerProperty> properties;
  final List<CustomerReceipt> receiptHistory;

  factory CustomerDetails.fromJson(Map<String, dynamic> json) =>
      CustomerDetails(
        customerId: _requiredInt(json, 'customerId'),
        fullName: _requiredString(json, 'fullName'),
        mobileNumber: _requiredString(json, 'mobileNumber'),
        email: json['email'] as String?,
        properties: _requiredList(
          json,
          'properties',
          CustomerProperty.fromJson,
        ),
        receiptHistory: _requiredList(
          json,
          'receiptHistory',
          CustomerReceipt.fromJson,
        ),
      );
}

class CustomerLookup {
  const CustomerLookup({
    required this.sourceType,
    required this.ptnNumber,
    required this.marathiName,
    required this.mobileNumber,
    required this.galeNumber,
    required this.otaNumber,
    required this.propertyNumber,
    required this.businessType,
    required this.customerId,
    required this.propertyId,
    this.marketId,
    this.mandaiCode,
    this.isMarket2 = false,
    this.propertyMatchCount = 0,
    this.identityMatchCount = 0,
    this.isAmbiguous = false,
  });

  final String sourceType;
  final String ptnNumber;
  final String? marathiName;
  final String? mobileNumber;
  final String? galeNumber;
  final String? otaNumber;
  final String? propertyNumber;
  final String? businessType;
  final int? customerId;
  final int? propertyId;
  final int? marketId;
  final String? mandaiCode;
  final bool isMarket2;
  final int propertyMatchCount;
  final int identityMatchCount;
  final bool isAmbiguous;

  factory CustomerLookup.fromJson(Map<String, dynamic> json) => CustomerLookup(
    sourceType: _requiredString(json, 'sourceType'),
    ptnNumber: _requiredString(json, 'ptnNumber'),
    marathiName: json['marathiName'] as String?,
    mobileNumber: json['mobileNumber'] as String?,
    galeNumber: json['galeNumber'] as String?,
    otaNumber: json['otaNumber'] as String?,
    propertyNumber: json['propertyNumber'] as String?,
    businessType: json['businessType'] as String?,
    customerId: _optionalInt(json, 'customerId'),
    propertyId: _optionalInt(json, 'propertyId'),
    marketId: _optionalInt(json, 'marketId'),
    mandaiCode: json['mandaiCode'] as String?,
    isMarket2: json['isMarket2'] == true,
    propertyMatchCount: _optionalInt(json, 'propertyMatchCount') ?? 0,
    identityMatchCount: _optionalInt(json, 'identityMatchCount') ?? 0,
    isAmbiguous: json['isAmbiguous'] == true,
  );
}

class PropertyDetailsLookup {
  const PropertyDetailsLookup({
    required this.propertyId,
    required this.marketId,
    required this.otaGaleNo,
    this.galeLocation,
    this.galeOwner,
    this.ownerAddress,
    this.ownerMobileNumber,
    this.ownerPermanentLocation,
    this.gstRegistered,
    this.gstin,
    this.bankAccountNumber,
    this.accountHolderName,
    this.ifscCode,
    this.branch,
    this.rentType,
    this.rentAmount,
  });

  final int propertyId;
  final int marketId;
  final String otaGaleNo;
  final String? galeLocation;
  final String? galeOwner;
  final String? ownerAddress;
  final String? ownerMobileNumber;
  final String? ownerPermanentLocation;
  final bool? gstRegistered;
  final String? gstin;
  final String? bankAccountNumber;
  final String? accountHolderName;
  final String? ifscCode;
  final String? branch;
  final String? rentType;
  final double? rentAmount;

  factory PropertyDetailsLookup.fromJson(Map<String, dynamic> json) =>
      PropertyDetailsLookup(
        propertyId: _requiredInt(json, 'propertyId'),
        marketId: _requiredInt(json, 'marketId'),
        otaGaleNo: _requiredString(json, 'otaGaleNo'),
        galeLocation: _optionalString(json, 'galeLocation'),
        galeOwner: _optionalString(json, 'galeOwner'),
        ownerAddress: _optionalString(json, 'ownerAddress'),
        ownerMobileNumber: _optionalString(json, 'ownerMobileNumber'),
        ownerPermanentLocation: _optionalString(json, 'ownerPermanentLocation'),
        gstRegistered: json['gstRegistered'] is bool
            ? json['gstRegistered'] as bool
            : null,
        gstin: _optionalString(json, 'gstin'),
        bankAccountNumber: _optionalString(json, 'bankAccountNumber'),
        accountHolderName: _optionalString(json, 'accountHolderName'),
        ifscCode: _optionalString(json, 'ifscCode'),
        branch: _optionalString(json, 'branch'),
        rentType: _optionalString(json, 'rentType'),
        rentAmount: _optionalDouble(json, 'rentAmount'),
      );
}

class CustomerRepository {
  const CustomerRepository(this._apiClient);

  final ApiClient _apiClient;

  Future<PagedResult<Customer>> search(
    String query, {
    int page = 1,
    int pageSize = 20,
  }) async {
    final response = await _apiClient.get<Map<String, dynamic>>(
      '/api/v1/customers',
      queryParameters: {'search': query, 'page': page, 'pageSize': pageSize},
    );
    final data = response.data;
    if (data == null) {
      throw const FormatException('The customer response was empty.');
    }
    return PagedResult.fromJson(data, Customer.fromJson);
  }

  Future<PagedResult<Customer>> searchForManagement(
    String query, {
    int page = 1,
    int pageSize = 50,
  }) async {
    final parameters = <String, dynamic>{'page': page, 'pageSize': pageSize};
    if (query.trim().isNotEmpty) parameters['query'] = query.trim();
    final response = await _apiClient.get<Map<String, dynamic>>(
      '/api/v1/masters/customers',
      queryParameters: parameters,
    );
    final data = response.data;
    if (data == null) {
      throw const FormatException(
        'The customer management response was empty.',
      );
    }
    return PagedResult.fromJson(data, Customer.fromJson);
  }

  Future<void> create(Map<String, dynamic> values) async {
    await _apiClient.post<dynamic>('/api/v1/masters/customers', data: values);
  }

  Future<void> update(int customerId, Map<String, dynamic> values) async {
    await _apiClient.put<dynamic>(
      '/api/v1/masters/customers/$customerId',
      data: values,
    );
  }

  Future<void> delete(int customerId) async {
    await _apiClient.delete<dynamic>('/api/v1/masters/customers/$customerId');
  }

  Future<CustomerDetails> details(int customerId) async {
    final response = await _apiClient.get<Map<String, dynamic>>(
      '/api/v1/customers/$customerId',
    );
    final data = response.data;
    if (data == null) {
      throw const FormatException('The customer details response was empty.');
    }
    return CustomerDetails.fromJson(data);
  }

  Future<List<CustomerLookup>> lookupByPtn(
    String ptnNumber, {
    int? marketId,
  }) async {
    final parameters = <String, dynamic>{'ptnNumber': ptnNumber.trim()};
    if (marketId != null) parameters['marketId'] = marketId;
    final response = await _apiClient.get<List<dynamic>>(
      '/api/v1/customers/lookup',
      queryParameters: parameters,
    );
    final data = response.data;
    if (data == null) {
      throw const FormatException('The customer lookup response was empty.');
    }
    return data
        .map((item) {
          if (item is! Map<String, dynamic>) {
            throw const FormatException(
              'The customer lookup response was invalid.',
            );
          }
          return CustomerLookup.fromJson(item);
        })
        .toList(growable: false);
  }

  Future<PropertyDetailsLookup> propertyDetails({
    int? propertyId,
    int? marketId,
    String? sourceNumber,
  }) async {
    final parameters = <String, dynamic>{};
    if (propertyId != null) parameters['propertyId'] = propertyId;
    if (marketId != null) parameters['marketId'] = marketId;
    if (sourceNumber?.trim().isNotEmpty == true) {
      parameters['sourceNumber'] = sourceNumber!.trim();
    }
    final response = await _apiClient.get<Map<String, dynamic>>(
      '/api/v1/properties/details',
      queryParameters: parameters,
    );
    final data = response.data;
    if (data == null) {
      throw const FormatException('The property details response was empty.');
    }
    return PropertyDetailsLookup.fromJson(data);
  }
}

List<T> _requiredList<T>(
  Map<String, dynamic> json,
  String key,
  T Function(Map<String, dynamic>) parse,
) {
  final raw = json[key];
  if (raw is! List) {
    throw FormatException('The customer response is missing $key.');
  }
  return raw
      .map((item) {
        if (item is! Map<String, dynamic>) {
          throw FormatException(
            'The customer response has an invalid $key item.',
          );
        }
        return parse(item);
      })
      .toList(growable: false);
}

int _requiredInt(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is int) return value;
  throw FormatException('The response is missing $key.');
}

double _requiredDouble(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is num) return value.toDouble();
  throw FormatException('The response is missing $key.');
}

String _requiredString(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is String) return value;
  throw FormatException('The response is missing $key.');
}

int? _optionalInt(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value == null) return null;
  if (value is int) return value;
  throw FormatException('The response has an invalid $key.');
}

String? _optionalString(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value == null) return null;
  if (value is String) return value;
  throw FormatException('The response has an invalid $key.');
}

double? _optionalDouble(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value == null) return null;
  if (value is num) return value.toDouble();
  throw FormatException('The response has an invalid $key.');
}

DateTime _requiredDate(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is String) return DateTime.parse(value);
  throw FormatException('The response is missing $key.');
}
