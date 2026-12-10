import { HttpClient } from '@angular/common/http'
import { isPlatformBrowser } from '@angular/common'
import {
  computed,
  inject,
  Injectable,
  PLATFORM_ID,
  signal,
} from '@angular/core'
import { Observable, tap } from 'rxjs'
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
   * Once per visit, in the browser; if the API is down the site stays open. On the server visitors
   * get the separate maintenance page before the app starts (deploy/Caddyfile); this covers the rest
   * (development, a visitor who moves on from a personal link).
   */
  load(): void {
    if (!this.browser) {
      return
    }
    this.http.get<SiteStatus>(`${this.apiUrl}/site-status`).subscribe({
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
