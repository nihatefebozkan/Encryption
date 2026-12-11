import type { NistKey, NistRunResult, NistStandard } from '../types/nist'
import { apiRequest, postJson } from './api'

export function getNistStandards(signal?: AbortSignal): Promise<NistStandard[]> {
  return apiRequest<NistStandard[]>('api/Nist/GetAll', { signal })
}

export function runNist(algorithm: NistKey, text: string, tamper: string, variant?: string): Promise<NistRunResult> {
  return postJson<NistRunResult>('api/Nist/Run', { algorithm, text, tamper, variant })
}
