import 'dart:async';

import 'package:dio/dio.dart';

import '../config/api_config.dart';
import '../storage/token_storage.dart';
import 'api_exception.dart';

class ApiClient {
  ApiClient({
    required this._config,
    required this._tokenStorage,
    required this._onSessionExpired,
  }) {
    _dio = Dio(
      BaseOptions(
        connectTimeout: const Duration(seconds: 20),
        receiveTimeout: const Duration(seconds: 30),
        sendTimeout: const Duration(seconds: 30),
        headers: const {'Accept': 'application/json'},
      ),
    );
    _dio.interceptors.add(
      InterceptorsWrapper(onRequest: _onRequest, onError: _onError),
    );
  }

  final ApiConfig _config;
  final TokenStorage _tokenStorage;
  final void Function() _onSessionExpired;
  late final Dio _dio;
  Future<String?>? _refreshInProgress;

  Future<Response<T>> get<T>(
    String path, {
    Map<String, dynamic>? queryParameters,
    Options? options,
  }) async {
    try {
      return await _dio.get<T>(
        path,
        queryParameters: queryParameters,
        options: options,
      );
    } on DioException catch (error) {
      throw _toApiException(error);
    }
  }

  Future<Response<T>> post<T>(
    String path, {
    Object? data,
    Options? options,
  }) async {
    try {
      return await _dio.post<T>(path, data: data, options: options);
    } on DioException catch (error) {
      throw _toApiException(error);
    }
  }

  Future<Response<T>> put<T>(
    String path, {
    Object? data,
    Options? options,
  }) async {
    try {
      return await _dio.put<T>(path, data: data, options: options);
    } on DioException catch (error) {
      throw _toApiException(error);
    }
  }

  Future<Response<T>> delete<T>(String path, {Options? options}) =>
      _delete<T>(path, options: options);

  Future<Response<T>> _delete<T>(String path, {Options? options}) async {
    try {
      return await _dio.delete<T>(path, options: options);
    } on DioException catch (error) {
      throw _toApiException(error);
    }
  }

  Future<void> close() async => _dio.close(force: true);

  Future<void> _onRequest(
    RequestOptions options,
    RequestInterceptorHandler handler,
  ) async {
    final baseUrl = _config.baseUrl;
    if (!_config.isConfigured || baseUrl == null) {
      handler.reject(
        DioException(
          requestOptions: options,
          error: ApiException(_config.configurationHint),
          type: DioExceptionType.unknown,
        ),
      );
      return;
    }

    options.baseUrl = baseUrl;
    final tokens = options.extra['skipAuth'] == true
        ? null
        : await _tokenStorage.read();
    if (tokens != null) {
      options.headers['Authorization'] = 'Bearer ${tokens.accessToken}';
    }
    handler.next(options);
  }

  Future<void> _onError(
    DioException error,
    ErrorInterceptorHandler handler,
  ) async {
    final options = error.requestOptions;
    if (error.response?.statusCode != 401 ||
        options.path.endsWith('/auth/refresh') ||
        options.extra['skipAuthRefresh'] == true ||
        options.extra['authRetry'] == true) {
      handler.next(error);
      return;
    }

    try {
      final accessToken = await _refreshAccessToken();
      if (accessToken == null) {
        await _tokenStorage.clear();
        _onSessionExpired();
        handler.next(error);
        return;
      }

      final response = await _dio.request<dynamic>(
        options.path,
        data: options.data,
        queryParameters: options.queryParameters,
        cancelToken: options.cancelToken,
        onReceiveProgress: options.onReceiveProgress,
        onSendProgress: options.onSendProgress,
        options: Options(
          method: options.method,
          headers: {...options.headers, 'Authorization': 'Bearer $accessToken'},
          contentType: options.contentType,
          responseType: options.responseType,
          followRedirects: options.followRedirects,
          receiveDataWhenStatusError: options.receiveDataWhenStatusError,
          validateStatus: options.validateStatus,
          sendTimeout: options.sendTimeout,
          receiveTimeout: options.receiveTimeout,
          extra: {...options.extra, 'authRetry': true},
        ),
      );
      handler.resolve(response);
    } on DioException {
      await _tokenStorage.clear();
      _onSessionExpired();
      handler.next(error);
    } on ApiException {
      await _tokenStorage.clear();
      _onSessionExpired();
      handler.next(error);
    } on FormatException {
      await _tokenStorage.clear();
      _onSessionExpired();
      handler.next(error);
    }
  }

  Future<String?> _refreshAccessToken() async {
    final existing = _refreshInProgress;
    if (existing != null) return existing;

    final completer = Completer<String?>();
    _refreshInProgress = completer.future;
    try {
      final tokens = await _tokenStorage.read();
      if (tokens == null || tokens.refreshToken.isEmpty) {
        completer.complete(null);
      } else {
        final response = await _dio.post<Map<String, dynamic>>(
          '/api/v1/auth/refresh',
          data: {'refreshToken': tokens.refreshToken},
          options: Options(extra: const {'skipAuthRefresh': true}),
        );
        final body = response.data;
        final accessToken = body?['accessToken'];
        final refreshToken = body?['refreshToken'];
        if (accessToken is! String || refreshToken is! String) {
          throw const FormatException('Invalid token refresh response.');
        }
        await _tokenStorage.save(
          StoredTokens(accessToken: accessToken, refreshToken: refreshToken),
        );
        completer.complete(accessToken);
      }
    } catch (error, stackTrace) {
      completer.completeError(error, stackTrace);
    } finally {
      _refreshInProgress = null;
    }
    return completer.future;
  }

  Exception _toApiException(DioException error) {
    final underlying = error.error;
    if (underlying is ApiException) return underlying;
    return ApiException.fromDio(error);
  }
}
