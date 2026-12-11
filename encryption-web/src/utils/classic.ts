import type { ClassicResult } from '../types/cipher'
import { postJson } from './api'

export function runClassic(algorithm: number, key: string, text: string, decrypt: boolean): Promise<ClassicResult> {
  return postJson<ClassicResult>('api/Classic/Run', { algorithm, key, text, decrypt })
}
