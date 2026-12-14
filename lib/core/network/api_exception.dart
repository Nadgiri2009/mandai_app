import 'package:dio/dio.dart';

class ApiException implements Exception {
  const ApiException(this.message, {this.statusCode});

  final String message;
  final int? statusCode;

  factory ApiException.fromDio(DioException error) {
    final response = error.response;
    final data = response?.data;
    final serverMessage = data is Map<String, dynamic>
        ? data['message'] ?? data['title']
        : null;
    if (serverMessage is String && serverMessage.trim().isNotEmpty) {
      return ApiException(serverMessage, statusCode: response?.statusCode);
    }

    final message = switch (error.type) {
      DioExceptionType.connectionTimeout ||
      DioExceptionType.sendTimeout ||
      DioExceptionType.receiveTimeout =>
        'The request timed out. Check your connection and try again.',
      DioExceptionType.connectionError =>
        'Could not reach the Mandai server. Check your connection.',
      _ => 'The request could not be completed. Try again.',
    };
    return ApiException(message, statusCode: response?.statusCode);
  }

  @override
  String toString() => message;
}
