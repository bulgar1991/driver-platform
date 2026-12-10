import { ChangeDetectionStrategy, Component, inject } from '@angular/core'
import { BRAND } from '@/core/brand'
import { SiteContentService } from '@/core/services/site-content.service'
import { IconComponent } from '@/shared/components/icon/icon.component'
import { LogoComponent } from '@/shared/components/logo/logo.component'
import { MAINTENANCE_TEXT } from './maintenance-texts'

/**
 * What visitors see while the site is in maintenance mode: a page of its own, without the site's
 * header and footer. On the server it is prerendered at /maintenance and served by the web server
 * in place of every public page (scripts/maintenance-page.mjs, deploy/Caddyfile); in the app the
 * public layout shows it instead of the site. Styles in styles/_maintenance.scss.
 */
@Component({
  selector: 'app-maintenance',
  imports: [LogoComponent, IconComponent],
  templateUrl: './maintenance.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MaintenanceComponent {
  protected readonly content = inject(SiteContentService)
  protected readonly text = MAINTENANCE_TEXT
  protected readonly contact = BRAND.contact
}
