import 'dart:math';

const _keyCharacters =
    'ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789';

String createIdempotencyKey() {
  final random = Random.secure();
  return List.generate(
    32,
    (_) => _keyCharacters[random.nextInt(_keyCharacters.length)],
  ).join();
}
