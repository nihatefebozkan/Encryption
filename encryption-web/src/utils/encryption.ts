import type { DecryptResult, EncryptResult } from '../types/cipher'
import { postJson } from './api'

export function encrypt(algorithm: number, password: string, text: string): Promise<EncryptResult> {
  return postJson<EncryptResult>('api/Encryption/Encrypt', { algorithm, password, text })
}

/**
 * Çözerken yöntem seçilmez: zarfın başlığı hangi yöntemle kilitlendiğini söyler.
 * Parola ile kilitli zarflar için password, açık anahtarlı zarflar için privateKey.
 */
export function decrypt(cipherHex: string, keys: { password?: string; privateKey?: string }): Promise<DecryptResult> {
  return postJson<DecryptResult>('api/Encryption/Decrypt', { cipherHex, ...keys })
}
