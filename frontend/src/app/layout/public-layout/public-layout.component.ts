import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DOCUMENT,
  effect,
  inject,
} from '@angular/core'
import { toSignal } from '@angular/core/rxjs-interop'
import {
  NavigationEnd,
  Router,
  RouterLink,
  RouterOutlet,
} from '@angular/router'
import { filter, map } from 'rxjs'
import { AuthService } from '@/core/services/auth.service'
import { ConsentService } from '@/core/services/consent.service'
import { SiteStatusService } from '@/core/services/site-status.service'
import { VisitTrackerService } from '@/core/services/visit-tracker.service'
import { MaintenanceComponent } from '@/features/maintenance/maintenance.component'
import { CookieBannerComponent } from '../cookie-banner/cookie-banner.component'
import { SiteFooterComponent } from '../site-footer/site-footer.component'
import { SiteHeaderComponent } from '../site-header/site-header.component'

@Component({
  selector: 'app-public-layout',
  imports: [
    RouterOutlet,
    RouterLink,
    SiteHeaderComponent,
    SiteFooterComponent,
    CookieBannerComponent,
    MaintenanceComponent,
  ],
  templateUrl: './public-layout.component.html',
  styleUrl: './public-layout.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PublicLayoutComponent {
  private readonly router = inject(Router)
  private readonly auth = inject(AuthService)
  private readonly status = inject(SiteStatusService)

  /** Personal links (a client's booking, a review) stay open during maintenance. */
  private readonly openPage = toSignal(
    this.router.events.pipe(
      filter(e => e instanceof NavigationEnd),
      map(() => this.isOpenPage())
    ),
    { initialValue: this.isOpenPage() }
  )

  /** In maintenance mode: visitors get the "back soon" page. */
  protected readonly closed = computed(
    () =>
      this.status.maintenance() &&
      !this.auth.isAuthenticated() &&
      !this.openPage()
  )
  /** Signed-in staff see the site, with a reminder that visitors don't. */
  protected readonly staffPreview = computed(
    () => this.status.maintenance() && this.auth.isAuthenticated()
  )

  constructor() {
    // The early cover (src/site-status.js) hides the site before the app starts; from here
    // on the app decides: it shows its own card (which removes the cover) or the site.
    const document = inject(DOCUMENT)
    effect(() => {
      if (!this.status.known()) return
      const closed = this.closed()
      document.documentElement.classList.toggle('site-closed', closed)
      if (!closed) document.getElementById('maintenance-cover')?.remove()
    })
    // Google Tag Manager on the public pages, when this site has a container (GTM_ID).
    inject(ConsentService).start()
    // Our own visitor statistics (Admin → Visitors).
    inject(VisitTrackerService).start()
  }

  private isOpenPage(): boolean {
    let route = this.router.routerState.snapshot.root
    while (route.firstChild) route = route.firstChild
    return route.data['openInMaintenance'] === true
  }
}
