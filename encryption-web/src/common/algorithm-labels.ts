import type { CipherFamily } from '../types/cipher'

/** Yöntem ailesinin başlık çeviri anahtarı. */
export const familyKeys: Record<CipherFamily, string> = {
  password: 'families.password',
  keypair: 'families.keypair',
  classic: 'families.classic',
  '?': 'families.unknown',
}

/** Zarf parçası etiketleri sunucudan Türkçe gelmez; kind'a göre çevrilir. */
export const partKeys: Record<string, string> = {
  hdr: 'parts.header',
  salt: 'parts.salt',
  nonce: 'parts.nonce',
  wrap: 'parts.wrapped',
  body: 'parts.body',
  tag: 'parts.tag',
}
