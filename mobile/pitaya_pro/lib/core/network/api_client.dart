import 'dart:convert';

import 'package:http/http.dart' as http;

import '../storage/token_storage.dart';
import 'api_config.dart';
import 'api_exception.dart';

/// Thin wrapper around [http.Client] that talks to PitayaPro.Api: attaches
/// the bearer token, decodes JSON, and turns every non-2xx response into an
/// [ApiException] carrying the backend's ProblemDetails fields.
///
/// On a 401 from an authenticated request, it calls [refreshTokenHandler]
/// once to try to get a new access token, then retries the request exactly
/// once. [refreshTokenHandler] is set by AuthRepository after construction -
/// it owns the actual /auth/refresh call, so ApiClient doesn't need to know
/// about AuthRepository (which itself depends on ApiClient).
class ApiClient {
  ApiClient({required this.tokenStorage, http.Client? httpClient, String? baseUrl})
      : _httpClient = httpClient ?? http.Client(),
        baseUrl = baseUrl ?? ApiConfig.baseUrl;

  final String baseUrl;
  final TokenStorage tokenStorage;
  final http.Client _httpClient;

  Future<bool> Function()? refreshTokenHandler;

  Future<dynamic> get(String path, {bool requiresAuth = true}) => _send('GET', path, requiresAuth: requiresAuth);

  Future<dynamic> post(String path, {Object? body, bool requiresAuth = true}) =>
      _send('POST', path, body: body, requiresAuth: requiresAuth);

  Future<dynamic> put(String path, {Object? body, bool requiresAuth = true}) =>
      _send('PUT', path, body: body, requiresAuth: requiresAuth);

  Future<dynamic> delete(String path, {bool requiresAuth = true}) => _send('DELETE', path, requiresAuth: requiresAuth);

  Future<dynamic> _send(
    String method,
    String path, {
    Object? body,
    bool requiresAuth = true,
    bool isRetryAfterRefresh = false,
  }) async {
    final headers = <String, String>{'Content-Type': 'application/json', 'Accept': 'application/json'};
    if (requiresAuth) {
      final token = await tokenStorage.readAccessToken();
      if (token != null) {
        headers['Authorization'] = 'Bearer $token';
      }
    }

    final uri = Uri.parse('$baseUrl$path');
    final encodedBody = body == null ? null : jsonEncode(body);

    http.Response response;
    try {
      switch (method) {
        case 'GET':
          response = await _httpClient.get(uri, headers: headers);
        case 'POST':
          response = await _httpClient.post(uri, headers: headers, body: encodedBody);
        case 'PUT':
          response = await _httpClient.put(uri, headers: headers, body: encodedBody);
        case 'DELETE':
          response = await _httpClient.delete(uri, headers: headers);
        default:
          throw ArgumentError('Unsupported method: $method');
      }
    } on ArgumentError {
      rethrow;
    } catch (_) {
      throw ApiException(statusCode: 0, message: 'Could not reach the server. Check your connection and try again.');
    }

    if (response.statusCode == 401 &&
        requiresAuth &&
        !isRetryAfterRefresh &&
        refreshTokenHandler != null) {
      final refreshed = await refreshTokenHandler!();
      if (refreshed) {
        return _send(method, path, body: body, requiresAuth: requiresAuth, isRetryAfterRefresh: true);
      }
      throw SessionExpiredException();
    }

    if (response.statusCode >= 200 && response.statusCode < 300) {
      if (response.body.isEmpty) {
        return null;
      }
      return jsonDecode(response.body);
    }

    throw _parseError(response);
  }

  ApiException _parseError(http.Response response) {
    Map<String, dynamic>? body;
    if (response.body.isNotEmpty) {
      try {
        final decoded = jsonDecode(response.body);
        if (decoded is Map<String, dynamic>) {
          body = decoded;
        }
      } catch (_) {
        // Not JSON (e.g. a raw error page from the host) - fall through to a generic message.
      }
    }

    if (body == null) {
      return ApiException(statusCode: response.statusCode, message: 'Something went wrong (${response.statusCode}).');
    }

    // ASP.NET's ValidationProblemDetails shape: { "title": "...", "errors": { "Field": ["message"] } }
    final errors = body['errors'];
    if (errors is Map && errors.isNotEmpty) {
      final firstFieldMessages = errors.values.first;
      final firstMessage =
          firstFieldMessages is List && firstFieldMessages.isNotEmpty ? firstFieldMessages.first.toString() : null;
      return ApiException(
        statusCode: response.statusCode,
        message: firstMessage ?? body['title']?.toString() ?? 'Please check your input and try again.',
      );
    }

    // Our own Problem()-based responses: { "title": "...", "detail": "...", "errorCode": "...", ... }
    return ApiException(
      statusCode: response.statusCode,
      message: body['detail']?.toString() ?? body['title']?.toString() ?? 'Something went wrong (${response.statusCode}).',
      errorCode: body['errorCode']?.toString(),
      attemptsLeft: body['attemptsLeft'] is int ? body['attemptsLeft'] as int : null,
      retryAfterSeconds: body['retryAfterSeconds'] is int ? body['retryAfterSeconds'] as int : null,
    );
  }
}
