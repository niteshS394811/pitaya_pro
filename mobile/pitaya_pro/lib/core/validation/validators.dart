/// Every rule here mirrors a real constraint on the backend - either a
/// DataAnnotation on a request DTO (AuthContracts.cs / FarmContracts.cs /
/// FarmBlockContracts.cs) or a database-level precision/check-constraint
/// (FarmConfiguration.cs / FarmBlockConfiguration.cs). Nothing here is
/// invented - if the API doesn't enforce it, this file doesn't either, so a
/// form never rejects input the server would actually accept.
class Validators {
  Validators._();

  // Deliberately permissive - just "looks like an email", matching the
  // leniency of ASP.NET's own [EmailAddress] attribute rather than full RFC 5322.
  static final _emailPattern = RegExp(r'^[^@\s]+@[^@\s]+\.[^@\s]+$');

  // Mirrors RegisterRequest/ResetPasswordRequest's password RegularExpression:
  // at least one lowercase, one uppercase and one digit.
  static final _passwordPattern = RegExp(r'^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).+$');

  // Mirrors ResetPasswordRequest.Code's RegularExpression: exactly 6 digits.
  static final _resetCodePattern = RegExp(r'^\d{6}$');

  // Loose match for ASP.NET's [Phone] attribute - digits, spaces and the
  // usual phone punctuation. Kept permissive on purpose: the server's own
  // check is lenient, so a stricter client regex would reject input the API
  // would actually accept.
  static final _phonePattern = RegExp(r'^[0-9+\-()\s]+$');

  static String? required(String? value, String message) {
    if (value == null || value.trim().isEmpty) return message;
    return null;
  }

  static String? maxLength(String? value, int max, String label) {
    if (value != null && value.length > max) {
      return '$label must be $max characters or fewer';
    }
    return null;
  }

  /// For an optional field: valid when empty, otherwise checked against [max].
  static String? optionalMaxLength(String? value, int max, String label) {
    if (value == null || value.trim().isEmpty) return null;
    return maxLength(value, max, label);
  }

  static String? email(String? value) {
    final requiredError = required(value, 'Enter your email');
    if (requiredError != null) return requiredError;
    final trimmed = value!.trim();
    if (trimmed.length > 256) return 'Email must be 256 characters or fewer';
    if (!_emailPattern.hasMatch(trimmed)) return 'Enter a valid email';
    return null;
  }

  /// For Register/ResetPassword's new-password fields.
  static String? password(String? value) {
    if (value == null || value.isEmpty) return 'Enter a password';
    if (value.length < 8) return 'At least 8 characters';
    if (value.length > 100) return 'Password must be 100 characters or fewer';
    if (!_passwordPattern.hasMatch(value)) return 'Needs an uppercase letter, a lowercase letter and a digit';
    return null;
  }

  /// For Login, where any password that was accepted at registration is
  /// valid - the server, not this form, is the source of truth for whether
  /// it's correct.
  static String? requiredPassword(String? value) => required(value, 'Enter your password');

  static String? confirmPassword(String? value, String original) {
    if (value == null || value.isEmpty) return 'Confirm your password';
    if (value != original) return 'Passwords do not match';
    return null;
  }

  static String? requiredName(String? value, String fieldName) {
    final requiredError = required(value, 'Enter your $fieldName');
    if (requiredError != null) return requiredError;
    return maxLength(value, 100, fieldName);
  }

  /// RegisterRequest.PhoneNumber is optional - [Phone, MaxLength(30)].
  static String? optionalPhone(String? value) {
    if (value == null || value.trim().isEmpty) return null;
    final trimmed = value.trim();
    if (trimmed.length > 30) return 'Phone number must be 30 characters or fewer';
    if (!_phonePattern.hasMatch(trimmed)) return 'Enter a valid phone number';
    return null;
  }

  static String? resetCode(String? value) {
    if (value == null || !_resetCodePattern.hasMatch(value.trim())) {
      return 'Enter the 6-digit code';
    }
    return null;
  }

  /// For an optional numeric field: valid when empty, otherwise must parse
  /// and fall within [min, max] inclusive (matching a [Range] attribute or a
  /// database CHECK constraint).
  static String? optionalRange(String? value, {required double min, required double max, required String label}) {
    if (value == null || value.trim().isEmpty) return null;
    final parsed = double.tryParse(value.trim());
    if (parsed == null) return 'Enter a number';
    if (parsed < min || parsed > max) return '$label must be between $min and $max';
    return null;
  }

  /// Latitude and longitude are each independently optional on the backend,
  /// but a location with only one of the pair set is meaningless - so, unlike
  /// every other optional field here, this one rule isn't mirrored from a
  /// backend attribute. It's a UX safeguard: once either is filled in, the
  /// other becomes required too.
  static String? optionalCoordinate(
    String? value, {
    required double min,
    required double max,
    required String label,
    required String? pairedValue,
    required String pairedLabel,
  }) {
    final rangeError = optionalRange(value, min: min, max: max, label: label);
    if (rangeError != null) return rangeError;

    final hasValue = value != null && value.trim().isNotEmpty;
    final pairedHasValue = pairedValue != null && pairedValue.trim().isNotEmpty;
    if (hasValue && !pairedHasValue) {
      return '$pairedLabel is required when $label is set';
    }
    return null;
  }
}
