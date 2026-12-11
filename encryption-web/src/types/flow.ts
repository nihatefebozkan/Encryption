/**
 * Akış verisi: sunucunun yaptığı işin ara değerleri. Yalnızca ekranda
 * çizmek içindir; paylaşılacak değer her zaman zarfın kendisidir.
 */

/** Zarfın bir parçası. kind, şeritteki rengi belirler. */
export type LayoutPart = {
  label: string
  kind: 'hdr' | 'salt' | 'nonce' | 'body' | 'tag' | 'wrap'
  hex: string
}

export type KdfSubKey = {
  label: string
  /** HKDF etiketi, ör. "MyFeistel v1 enc". */
  info: string
  bits: number
  hex: string
}

export type KdfInfo = {
  algorithm: string
  memoryMiB: number
  iterations: number
  ms: number
  saltHex: string
  subkeys: KdfSubKey[]
}

export type AeadInfo = {
  engine: string
  kind: string
  mac: string
  nonceBits: number
  tagBits: number
  aadHex: string
  aadExtra?: string
}

export type FeistelRound = {
  round: number
  l: string
  r: string
  k: string
  x: string
  s: string
  f: string
  newL: string
  newR: string
}

export type CtrBlock = {
  index: number
  counter: string
  keystream: string
  plainHex: string
  plainText: string
  cipherHex: string
}

export type FeistelFlow = {
  family: 'feistel'
  algorithm: string
  name: string
  kdf: KdfInfo
  layout: LayoutPart[]
  mac: { algorithm: string; covers: string; tagHex: string; ok: boolean }
  roundKeys: string[]
  nonceHex: string
  block0: { counter: string; left0: string; right0: string; rounds: FeistelRound[]; output: string }
  blocks: CtrBlock[]
  sbox: number[]
  totalBlocks: number
  bytes: number
  envelopeBytes: number
}

export type AeadFlow = {
  family: 'aead'
  algorithm: string
  name: string
  kdf: KdfInfo
  layout: LayoutPart[]
  aead: AeadInfo
  bytes: number
  totalBlocks: number
  envelopeBytes: number
}

export type RsaDetail = {
  bits: number
  fingerprint: string
  exponent: string
  modulusHead: string
  modulusDigits: number
  padding: string
  dataKeyBits: number
  wrappedBytes: number
  maxDirectBytes: number
  wrappedHex: string
}

export type KemDetail = {
  name: string
  fingerprint: string
  publicKeyBytes: number
  privateKeyBytes: number
  capsuleBytes: number
  secretBits: number
  aesKeyBits: number
  capsuleHex: string
}

export type KeyPairFlow = {
  family: 'keypair'
  algorithm: string
  name: string
  key: { label: string; fingerprint: string }
  rsa?: RsaDetail
  kem?: KemDetail
  layout: LayoutPart[]
  aead: AeadInfo
  bytes: number
  envelopeBytes: number
}

export type TraceStep = {
  input: string
  keyLetter: string
  shift: number
  output: string
}

export type BruteCandidate = {
  rank: number
  shift: number
  keyLetter: string
  candidate: string
  score: number
}

export type ClassicFlow = {
  family: 'classic'
  algorithm: string
  name: string
  alphabet: string
  shifts: number[]
  keyLetters: string
  caesarRow: string | null
  trace: TraceStep[]
  letters: number
  freqPlain: number[]
  freqCipher: number[]
  freqTurkish: number[]
  brute: BruteCandidate[] | null
}

export type EnvelopeFlow = FeistelFlow | AeadFlow | KeyPairFlow

export function isFeistel(flow: EnvelopeFlow): flow is FeistelFlow {
  return flow.family === 'feistel'
}

export function isAead(flow: EnvelopeFlow): flow is AeadFlow {
  return flow.family === 'aead'
}

export function isKeyPair(flow: EnvelopeFlow): flow is KeyPairFlow {
  return flow.family === 'keypair'
}
