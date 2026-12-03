import { HttpClient } from '@angular/common/http'
import { isPlatformBrowser } from '@angular/common'
import {
  computed,
  inject,
  Injectable,
  PLATFORM_ID,
  signal,
} from '@angular/core'
import { from, Observable, tap } from 'rxjs'
import { SiteStatus } from '../models'
import { API_BASE_URL } from '../tokens/api-base-url.token'

/**
 * Maintenance mode. While it is on, visitors see a "back soon" page instead of the public site
 * (and the API refuses their quotes, bookings and driver applications); signed-in staff, the panel
 * and the personal links (driver, client booking, review) keep working.
 */
@Injectable({ providedIn: 'root' })
export class SiteStatusService {
  private readonly http = inject(HttpClient)
  private readonly apiUrl = inject(API_BASE_URL)
  private readonly browser = isPlatformBrowser(inject(PLATFORM_ID))
  private readonly status = signal<SiteStatus | null>(null)

  /** The API has answered (until then the site counts as open). */
  readonly known = computed(() => this.status() !== null)
  readonly maintenance = computed(() => this.status()?.maintenance ?? false)
  readonly maintenanceSince = computed(
    () => this.status()?.maintenanceSince ?? null
  )

  /**
   * Once per visit, in the browser; if the API is down the site stays open. The answer usually
   * comes from src/site-status.js, which asked before the app started.
   */
  load(): void {
    if (!this.browser) {
      return
    }
    const early = (window as { __siteStatus?: Promise<SiteStatus | null> })
      .__siteStatus
    const request = early
      ? from(early)
      : this.http.get<SiteStatus>(`${this.apiUrl}/site-status`)
    request.subscribe({
      next: s =>
        this.status.set(s ?? { maintenance: false, maintenanceSince: null }),
      error: () =>
        this.status.set({ maintenance: false, maintenanceSince: null }),
    })
  }

  /** Admin only. */
  setMaintenance(on: boolean): Observable<SiteStatus> {
    return this.http
      .put<SiteStatus>(`${this.apiUrl}/admin/content/maintenance`, {
        maintenance: on,
      })
      .pipe(tap(s => this.status.set(s)))
  }
}
