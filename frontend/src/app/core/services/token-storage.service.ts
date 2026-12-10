import { Injectable } from '@angular/core'

const TOKEN_KEY = 'md.access_token'
const EXPIRES_KEY = 'md.access_token_expires'
/**
 * While signed in: tells the web server to show the site, not the maintenance page, to this
 * browser (deploy/Caddyfile). Only a view: the API checks the token for everything else.
 */
const STAFF_COOKIE = 'md_staff'

/** Keeps the staff access token between page reloads. */
@Injectable({ providedIn: 'root' })
export class TokenStorageService {
  save(token: string, expiresAt: string): void {
    staffCookie(expiresAt)
    try {
      localStorage.setItem(TOKEN_KEY, token)
      localStorage.setItem(EXPIRES_KEY, expiresAt)
    } catch {
      // Storage can be unavailable (private mode); the session then lasts until reload.
    }
  }

  /** The token, or null when missing or expired. */
  get(): string | null {
    try {
      const token = localStorage.getItem(TOKEN_KEY)
      const expiresAt = localStorage.getItem(EXPIRES_KEY)
      if (!token || !expiresAt || Date.parse(expiresAt) <= Date.now()) {
        staffCookie(null)
        return null
      }
      staffCookie(expiresAt)
      return token
    } catch {
      return null
    }
  }

  clear(): void {
    staffCookie(null)
    try {
      localStorage.removeItem(TOKEN_KEY)
      localStorage.removeItem(EXPIRES_KEY)
    } catch {
      // Nothing to clear.
    }
  }
}

/** Sets the staff cookie until the token expires, or removes it (null). */
function staffCookie(expiresAt: string | null): void {
  if (typeof document === 'undefined') return
  const secure = location.protocol === 'https:' ? '; Secure' : ''
  const until = expiresAt ? Date.parse(expiresAt) : NaN
  document.cookie =
    Number.isFinite(until) && until > Date.now()
      ? `${STAFF_COOKIE}=1; path=/; expires=${new Date(until).toUTCString()}; SameSite=Lax${secure}`
      : `${STAFF_COOKIE}=; path=/; max-age=0; SameSite=Lax${secure}`
}
