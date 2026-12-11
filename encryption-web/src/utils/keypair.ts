import type { EncryptResult, KeyPairResult } from '../types/cipher'
import { postJson } from './api'

export function generateKeyPair(algorithm: number): Promise<KeyPairResult> {
  return postJson<KeyPairResult>('api/KeyPair/Generate', { algorithm })
}

export function encryptWithPublicKey(algorithm: number, publicKey: string, text: string): Promise<EncryptResult> {
  return postJson<EncryptResult>('api/KeyPair/Encrypt', { algorithm, publicKey, text })
}
