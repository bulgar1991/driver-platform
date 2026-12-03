import { ChangeDetectionStrategy, Component, inject } from '@angular/core'
import { BRAND } from '@/core/brand'
import { SiteContentService } from '@/core/services/site-content.service'
import { IconComponent } from '@/shared/components/icon/icon.component'
import { LogoComponent } from '@/shared/components/logo/logo.component'
import { MAINTENANCE_TEXT } from './maintenance-texts'

/** What visitors see while the site is in maintenance mode. */
@Component({
  selector: 'app-maintenance',
  imports: [LogoComponent, IconComponent],
  templateUrl: './maintenance.component.html',
  styleUrl: './maintenance.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MaintenanceComponent {
  protected readonly content = inject(SiteContentService)
  protected readonly text = MAINTENANCE_TEXT
  protected readonly contact = BRAND.contact
}
