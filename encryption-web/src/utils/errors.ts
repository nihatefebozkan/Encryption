import { ApiError } from './api'

/** Sunucunun ErrorCodes listesi → çeviri anahtarı. */
const codeKeys: Record<string, string> = {
  NETWORK_ERROR: 'errors.network',
  INVALID_RESPONSE: 'errors.invalidResponse',
  INTERNAL_SERVER_ERROR: 'errors.unexpected',
  BAD_REQUEST: 'errors.badRequest',

  TEXT_REQUIRED: 'errors.textRequired',
  PASSWORD_REQUIRED: 'errors.passwordRequired',
  CIPHERTEXT_REQUIRED: 'errors.cipherTextRequired',
  INVALID_HEX: 'errors.invalidHex',

  UNKNOWN_ALGORITHM: 'errors.unknownAlgorithm',
  ALGORITHM_NOT_SUPPORTED: 'errors.algorithmNotSupported',
  ALGORITHM_UNAVAILABLE: 'errors.algorithmUnavailable',
  ALGORITHM_MISMATCH: 'errors.algorithmMismatch',
  FLOW_NOT_AVAILABLE: 'errors.flowNotAvailable',

  ENVELOPE_TOO_SHORT: 'errors.envelopeTooShort',
  UNKNOWN_ENVELOPE_VERSION: 'errors.unknownEnvelopeVersion',
  UNKNOWN_ALGORITHM_ID: 'errors.unknownAlgorithmId',

  AUTHENTICATION_FAILED: 'errors.authenticationFailed',
  KEY_UNWRAP_FAILED: 'errors.keyUnwrapFailed',

  PUBLIC_KEY_REQUIRED: 'errors.publicKeyRequired',
  PRIVATE_KEY_REQUIRED: 'errors.privateKeyRequired',
  PRIVATE_KEY_GIVEN_AS_PUBLIC: 'errors.privateKeyGivenAsPublic',
  PUBLIC_KEY_GIVEN_AS_PRIVATE: 'errors.publicKeyGivenAsPrivate',
  INVALID_PUBLIC_KEY: 'errors.invalidPublicKey',
  INVALID_PRIVATE_KEY: 'errors.invalidPrivateKey',
  KEY_TOO_SMALL: 'errors.keyTooSmall',
  KEY_ALGORITHM_MISMATCH: 'errors.keyAlgorithmMismatch',

  SIGNING_KEY_REQUIRED: 'errors.signingKeyRequired',
  SIGNATURE_INVALID: 'errors.signatureInvalid',
  SENDER_MISMATCH: 'errors.senderMismatch',
  RECIPE_ENVELOPE: 'errors.recipeEnvelope',

  INVALID_CAESAR_KEY: 'errors.invalidCaesarKey',
  INVALID_VIGENERE_KEY: 'errors.invalidVigenereKey',
  IDENTITY_VIGENERE_KEY: 'errors.identityVigenereKey',

  INVALID_SALT: 'errors.invalidSalt',
  INVALID_KEY_SIZE: 'errors.invalidKeySize',
  COUNTER_OVERFLOW: 'errors.counterOverflow',
}

const statusKeys: Record<number, string> = {
  0: 'errors.network',
  400: 'errors.badRequest',
  404: 'errors.notFound',
  500: 'errors.unexpected',
}

/** Hata nesnesini çeviri anahtarına çevirir. */
export function getErrorKey(error: unknown): string {
  if (!(error instanceof ApiError)) return 'errors.unexpected'

  return codeKeys[error.code]
    ?? statusKeys[error.status]
    ?? 'errors.unexpected'
}

/**
 * Mühür tutmadı mı? Parola yanlış ya da veri değiştirilmiş demektir;
 * ekranlar bunu ayrı vurgular.
 */
export function isAuthenticationFailure(error: unknown): boolean {
  return error instanceof ApiError
    && (error.code === 'AUTHENTICATION_FAILED' || error.code === 'KEY_UNWRAP_FAILED')
}
