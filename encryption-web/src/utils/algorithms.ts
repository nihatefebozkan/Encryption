import type { AlgorithmItem } from '../types/cipher'
import { apiRequest } from './api'

export function getAlgorithms(signal?: AbortSignal): Promise<AlgorithmItem[]> {
  return apiRequest<AlgorithmItem[]>('api/Algorithm/GetAll', { signal })
}
