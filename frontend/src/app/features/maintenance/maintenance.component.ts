import {
  ChangeDetectionStrategy,
  Component,
  inject,
  OnInit,
  PLATFORM_ID,
} from '@angular/core'
import { DOCUMENT, isPlatformBrowser } from '@angular/common'
import { BRAND } from '@/core/brand'
import { SiteContentService } from '@/core/services/site-content.service'
import { IconComponent } from '@/shared/components/icon/icon.component'
import { LogoComponent } from '@/shared/components/logo/logo.component'
import { MAINTENANCE_TEXT } from './maintenance-texts'

/**
 * What visitors see while the site is in maintenance mode. Styles in styles/_maintenance.scss,
 * shared with the cover src/site-status.js draws before the app starts; this card replaces it.
 */
@Component({
  selector: 'app-maintenance',
  imports: [LogoComponent, IconComponent],
  templateUrl: './maintenance.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MaintenanceComponent implements OnInit {
  private readonly document = inject(DOCUMENT)
  private readonly browser = isPlatformBrowser(inject(PLATFORM_ID))
  protected readonly content = inject(SiteContentService)
  protected readonly text = MAINTENANCE_TEXT
  protected readonly contact = BRAND.contact

  ngOnInit(): void {
    if (this.browser)
      this.document.getElementById('maintenance-cover')?.remove()
  }
}
