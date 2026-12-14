class PagedResult<T> {
  const PagedResult({
    required this.items,
    required this.totalCount,
    required this.page,
    required this.pageSize,
  });

  final List<T> items;
  final int totalCount;
  final int page;
  final int pageSize;

  factory PagedResult.fromJson(
    Map<String, dynamic> json,
    T Function(Map<String, dynamic>) parseItem,
  ) {
    final rawItems = json['items'];
    if (rawItems is! List) {
      throw const FormatException('The list response is missing items.');
    }
    return PagedResult(
      items: rawItems.map((item) {
        if (item is! Map<String, dynamic>) {
          throw const FormatException('The list response contains an invalid item.');
        }
        return parseItem(item);
      }).toList(growable: false),
      totalCount: _requiredInt(json, 'totalCount'),
      page: _requiredInt(json, 'page'),
      pageSize: _requiredInt(json, 'pageSize'),
    );
  }
}

int _requiredInt(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is int && value >= 0) return value;
  throw FormatException('The list response is missing $key.');
}
