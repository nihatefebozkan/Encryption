/** Hex dizgesini okunur gruplara böler: "A1B2C3D4" -> "A1B2 C3D4". */
export function groupHex(hex: string, size = 4): string {
  return (hex.match(new RegExp(`.{1,${size}}`, 'g')) ?? []).join(' ')
}

/** Hex dizgesinin kaç bayt olduğu. */
export function hexBytes(hex: string): number {
  return Math.floor(hex.length / 2)
}

/** Uzun değerleri kısaltır: "A1B2…F9E8". */
export function shortenHex(hex: string, head = 16, tail = 8): string {
  if (hex.length <= head + tail + 1) return hex
  return `${hex.slice(0, head)}…${hex.slice(-tail)}`
}

export async function copyToClipboard(value: string): Promise<boolean> {
  try {
    await navigator.clipboard.writeText(value)
    return true
  } catch {
    return false
  }
}
