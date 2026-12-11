/** "NIST Standartları" modülündeki algoritmaların anahtarları. Sunucudaki NistAlgorithm ile aynı. */
export const NistKeys = ['ml-kem', 'ml-dsa', 'slh-dsa', 'aes-gcm', 'hmac-sha256', 'argon2id'] as const

export type NistKey = typeof NistKeys[number]

export type NistStandard = {
  key: NistKey
  name: string
  /** Yayımlayan belge, ör. "FIPS 203". */
  standard: string
  /** Argon2id NIST standardı değil (RFC 9106); karşılaştırma için listede. */
  isNist: boolean
  quantumSafe: boolean
  /** İşletim sistemi bu algoritmayı destekliyor mu? */
  available: boolean
  variants: string[]
  /** Bozulabilecek parçalar; ilk eleman her zaman "none". */
  tamperTargets: string[]
}

export type NistValue = {
  key: string
  value: string
  kind: 'hex' | 'text' | 'fingerprint' | 'bool'
}

export type NistMeasure = {
  key: string
  value: number
}

export type NistRunResult = {
  algorithm: NistKey
  parameters: string
  /** Alıcı tarafındaki doğrulama geçti mi? */
  verified: boolean
  tampered: string
  values: NistValue[]
  /** Bayt cinsinden. */
  sizes: NistMeasure[]
  /** Milisaniye cinsinden. */
  timings: NistMeasure[]
}
