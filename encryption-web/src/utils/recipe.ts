import type { KeyPairResult } from '../types/cipher'
import type {
  RecipeCompareResult,
  RecipeDecryptResult,
  RecipeDescribeResult,
  RecipeEncryptResult,
  RecipeOption,
  RecipeSelection,
} from '../types/recipe'
import { apiRequest, postJson } from './api'

export function getRecipeOptions(signal?: AbortSignal): Promise<RecipeOption[]> {
  return apiRequest<RecipeOption[]>('api/Recipe/Options', { signal })
}

export function describeRecipe(recipe: RecipeSelection, textBytes: number, signal?: AbortSignal): Promise<RecipeDescribeResult> {
  return postJson<RecipeDescribeResult>('api/Recipe/Describe', { recipe, textBytes }, signal)
}

export function generateSigningKey(signature: number): Promise<KeyPairResult> {
  return postJson<KeyPairResult>('api/Recipe/SigningKey', { signature })
}

export function encryptWithRecipe(
  recipe: RecipeSelection,
  text: string,
  keys: { password?: string; publicKey?: string; signingKey?: string },
): Promise<RecipeEncryptResult> {
  return postJson<RecipeEncryptResult>('api/Recipe/Encrypt', { recipe, text, ...keys })
}

export function decryptWithRecipe(
  cipherHex: string,
  keys: { password?: string; privateKey?: string; senderPublicKey?: string },
): Promise<RecipeDecryptResult> {
  return postJson<RecipeDecryptResult>('api/Recipe/Decrypt', { cipherHex, ...keys })
}

export function compareRecipes(textBytes: number): Promise<RecipeCompareResult> {
  return postJson<RecipeCompareResult>('api/Recipe/Compare', { textBytes })
}

/**
 * Yapıştırılan zarfın tarifini tarayıcıda okur: [01 | 09 | anahtar | şifre | imza | …].
 * Hangi alanların (parola / gizli anahtar / gönderen) gösterileceğine karar vermek için.
 */
export function readRecipeFromHex(hex: string): RecipeSelection | null {
  const clean = hex.replace(/\s+/g, '')
  if (!/^[0-9a-fA-F]+$/.test(clean) || clean.length < 10 || clean.slice(0, 4) !== '0109') return null

  return {
    keySource: parseInt(clean.slice(4, 6), 16),
    cipher: parseInt(clean.slice(6, 8), 16),
    signature: parseInt(clean.slice(8, 10), 16),
  }
}

/** Metnin UTF-8 bayt sayısı (Türkçe harfler 2 bayt). */
export function utf8Bytes(text: string): number {
  return new TextEncoder().encode(text).length
}
