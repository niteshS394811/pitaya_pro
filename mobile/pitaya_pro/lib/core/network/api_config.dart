/// The backend's base URL. Swap this for a build-time flavor/--dart-define
/// once there's a separate staging URL to point at.
class ApiConfig {
  ApiConfig._();

  static const baseUrl = 'http://localhost:8080';
}
