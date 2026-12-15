import 'package:flutter_test/flutter_test.dart';
import 'package:mandai/core/network/idempotency_key.dart';

void main() {
  test('generates a valid API idempotency key', () {
    final key = createIdempotencyKey();

    expect(key, hasLength(32));
    expect(key, matches(RegExp(r'^[A-Za-z0-9]+$')));
  });

  test('generates a fresh key for a new operation', () {
    expect(createIdempotencyKey(), isNot(createIdempotencyKey()));
  });
}
