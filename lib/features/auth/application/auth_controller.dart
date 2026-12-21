import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../app/providers.dart';
import '../data/auth_models.dart';
import '../data/auth_repository.dart';

final authControllerProvider =
    AsyncNotifierProvider<AuthController, AuthSession?>(AuthController.new);

class AuthController extends AsyncNotifier<AuthSession?> {
  late AuthRepository _repository;

  @override
  Future<AuthSession?> build() async {
    _repository = ref.watch(authRepositoryProvider);
    try {
      final storage = ref.read(tokenStorageProvider);
      final tokens = await storage.read().timeout(
        const Duration(seconds: 5),
        onTimeout: () => null,
      );
      if (tokens == null) return null;

      final user = await _repository.currentUser().timeout(
        const Duration(seconds: 8),
      );
      return AuthSession(
        accessToken: tokens.accessToken,
        refreshToken: tokens.refreshToken,
        user: user,
      );
    } catch (_) {
      await ref
          .read(tokenStorageProvider)
          .clear()
          .timeout(const Duration(seconds: 5), onTimeout: () {});
      return null;
    }
  }

  Future<String> requestOtp(String mobileNumber) =>
      _repository.requestOtp(mobileNumber);

  Future<void> verifyOtp(String mobileNumber, String otp) async {
    state = const AsyncLoading();
    state = await AsyncValue.guard(
      () => _repository.verifyOtp(mobileNumber, otp),
    );
  }

  Future<void> signOut() async {
    try {
      await _repository.signOut();
    } finally {
      state = const AsyncData(null);
    }
  }
}
