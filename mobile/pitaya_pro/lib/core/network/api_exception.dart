/// Raised for any non-2xx API response. Carries the backend's ProblemDetails
/// fields so screens can show the right message (and, for forgot-password,
/// read [errorCode]/[attemptsLeft]/[retryAfterSeconds] to react per-case,
/// matching how AuthController differentiates its error responses).
class ApiException implements Exception {
  ApiException({
    required this.statusCode,
    required this.message,
    this.errorCode,
    this.attemptsLeft,
    this.retryAfterSeconds,
  });

  final int statusCode;
  final String message;
  final String? errorCode;
  final int? attemptsLeft;
  final int? retryAfterSeconds;

  bool get isUnauthorized => statusCode == 401;
  bool get isConflict => statusCode == 409;
  bool get isNotFound => statusCode == 404;
  bool get isServiceUnavailable => statusCode == 503;

  @override
  String toString() => message;
}

/// Raised when a request needed a valid session but the refresh token itself
/// has expired or been revoked - the UI should treat this as a forced logout.
class SessionExpiredException extends ApiException {
  SessionExpiredException() : super(statusCode: 401, message: 'Your session has expired. Please log in again.');
}
