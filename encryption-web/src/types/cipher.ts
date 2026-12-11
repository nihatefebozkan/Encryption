/** Zarftaki yöntem numarası. Sunucudaki CipherAlgorithm ile aynı. */
export const CipherAlgorithms = {
  MyFeistel: 1,
  AesGcm: 2,
  ChaCha20Poly1305: 3,
  Caesar: 4,
  Vigenere: 5,
  RsaOaepAesGcm: 6,
  MlKemAesGcm: 7,
} as const

export type CipherAlgorithm = typeof CipherAlgorithms[keyof typeof CipherAlgorithms]

/** Yöntem ailesi; menüyü gruplamak için. */
export type CipherFamily = 'password' | 'classic' | 'keypair' | '?'

export type AlgorithmItem = {
  id: CipherAlgorithm
  key: string
  name: string
  family: CipherFamily
  /** İşletim sistemi bu yöntemi destekliyor mu? */
  available: boolean
}

export type EncryptResult = {
  /** Paylaşılacak tek değer: zarfın onaltılık gösterimi. */
  share: string
  flow: unknown
}

export type DecryptResult = {
  text: string
  flow: unknown
}

export type ClassicResult = {
  text: string
  flow: unknown
}

export type KeyPairResult = {
  publicKey: string
  privateKey: string
  /** Ekranda gösterilecek kısa bilgi, ör. "RSA 3072 bit". */
  label: string
  fingerprint: string
  ms: number
}
