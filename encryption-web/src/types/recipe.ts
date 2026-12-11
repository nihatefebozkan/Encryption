/** "Kendi Şifreni Kur" tipleri. Sunucudaki Recipe DTO'larıyla aynı. */

export type RecipeSlot = 'keySource' | 'cipher' | 'signature'

export type RecipeSelection = {
  keySource: number
  cipher: number
  /** 0 = imzasız */
  signature: number
}

export type RecipeOption = {
  slot: RecipeSlot
  /** Zarfa yazılan numara. */
  id: number
  /** Enum adı; çeviri anahtarı. */
  key: string
  name: string
  /** Anahtar yuvasında "password" | "keypair". */
  family: 'password' | 'keypair' | null
  quantumSafe: boolean
  available: boolean
  ready: boolean
  warning: string | null
}

export type RecipeSummary = {
  recipe: RecipeSelection
  /** Zarftaki tarif baytları, ör. "030101". */
  code: string
  name: string
  family: 'password' | 'keypair'
  quantumSafe: boolean
  authenticatesSender: boolean
  warnings: string[]
}

export type RecipePart = {
  key: string
  kind: 'hdr' | 'salt' | 'wrap' | 'nonce' | 'sig' | 'body' | 'tag'
  bytes: number
  /** Önizlemede boş. */
  hex: string
}

export type RecipeSignatureCheck = {
  algorithm: string
  senderFingerprint: string
  /** true: beklenen gönderen · null: beklenen gönderen verilmedi. */
  senderMatched: boolean | null
}

export type RecipeDescribeResult = {
  summary: RecipeSummary
  layout: RecipePart[]
  envelopeBytes: number
}

export type RecipeEncryptResult = RecipeDescribeResult & {
  share: string
  ms: number
  signature: RecipeSignatureCheck | null
}

export type RecipeDecryptResult = RecipeDescribeResult & {
  text: string
  ms: number
  signature: RecipeSignatureCheck | null
}

export type RecipeCompareRow = {
  summary: RecipeSummary
  available: boolean
  envelopeBytes: number
  overheadBytes: number
  encryptMs: number
  decryptMs: number
}

export type RecipeCompareResult = {
  textBytes: number
  rows: RecipeCompareRow[]
  totalMs: number
}
