import { lazy } from 'react'

export const PasswordPage = lazy(() => import('./password/password'))
export const KeyPairPage = lazy(() => import('./keypair/keypair'))
export const ClassicPage = lazy(() => import('./classic/classic'))
export const NistPage = lazy(() => import('./nist/nist'))
export const RecipePage = lazy(() => import('./recipe/recipe'))
export const NotFoundPage = lazy(() => import('./not-found/not-found'))
