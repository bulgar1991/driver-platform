import { DatePipe } from '@angular/common'
import {
  ChangeDetectionStrategy,
  Component,
  inject,
  OnInit,
  signal,
} from '@angular/core'
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms'
import { MatError, MatFormField, MatLabel } from '@angular/material/form-field'
import { MatInput } from '@angular/material/input'
import { MatOption, MatSelect } from '@angular/material/select'
import { MatCheckbox } from '@angular/material/checkbox'
import {
  DialogComponent,
  DialogOpenDirective,
} from '@/shared/components/dialog'
import { finalize } from 'rxjs'
import {
  BookingComSyncResult,
  Partner,
  PartnerKind,
  WebhookDelivery,
} from '@/core/models'
import { AdminPartnersService } from '@/core/services/admin-partners.service'
import { ToastService } from '@/core/services/toast.service'
import { saveCsvAsXlsx } from '@/core/utils/xlsx'
import { todayInOffice } from '@/core/utils/local-time'
import { problemMessage } from '@/core/utils/problem'
import { ButtonComponent } from '@/shared/components/button/button.component'
import { IconComponent } from '@/shared/components/icon/icon.component'
import { ADMIN_TEXT } from '@/features/admin/admin-texts'
import { DatePickerDirective } from '@/shared/components/date-picker'

/** Business plan §6: companies and Booking that send bookings through the API. */
@Component({
  selector: 'app-partners',
  imports: [
    DatePickerDirective,
    MatFormField,
    MatLabel,
    MatError,
    MatInput,
    MatSelect,
    MatOption,
    MatCheckbox,
    DialogComponent,
    DialogOpenDirective,
    DatePipe,
    ReactiveFormsModule,
    ButtonComponent,
    IconComponent,
  ],
  templateUrl: './partners.component.html',
  styleUrl: './partners.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PartnersComponent implements OnInit {
  protected readonly text = ADMIN_TEXT
  protected readonly tx = {
    newPartner: $localize`New partner`,
    httpsOnly: $localize`Use an https:// address`,
  }

  private readonly toast = inject(ToastService)
  protected readonly api = inject(AdminPartnersService)
  private readonly fb = inject(FormBuilder).nonNullable

  protected readonly partners = signal<Partner[]>([])
  protected readonly loading = signal(true)
  protected readonly error = signal<string | null>(null)
  protected readonly editing = signal<Partner | null | undefined>(undefined)
  protected readonly saving = signal(false)
  protected readonly formError = signal<string | null>(null)

  /** Integration panel of the partner being edited. */
  protected readonly newKey = signal<string | null>(null)
  protected readonly secret = signal<string | null>(null)
  protected readonly deliveries = signal<WebhookDelivery[]>([])
  protected readonly notice = signal<string | null>(null)
  protected statementMonth = todayInOffice().slice(0, 7)

  /** "Sync Booking.com": runs a round now instead of waiting for the next minute. */
  protected readonly syncing = signal(false)
  protected readonly syncResult = signal<{
    ok: boolean
    message: string
  } | null>(null)

  protected readonly form = this.fb.group({
    name: ['', [Validators.required, Validators.maxLength(120)]],
    kind: this.fb.control<PartnerKind>('Company'),
    contactEmail: ['', [Validators.required, Validators.email]],
    priceAdjustmentPercent: [0, [Validators.min(-50), Validators.max(50)]],
    commissionPercent: [0, [Validators.min(0), Validators.max(50)]],
    monthlyInvoicing: [true],
    notifyPassengers: [true],
    webhookUrl: ['', Validators.pattern(/^(https:\/\/|http:\/\/localhost).+/)],
    isActive: [true],
  })

  ngOnInit(): void {
    this.load()
  }

  protected open(partner: Partner | null): void {
    this.formError.set(null)
    this.newKey.set(null)
    this.secret.set(null)
    this.notice.set(null)
    this.deliveries.set([])
    this.form.reset({
      name: partner?.name ?? '',
      kind: partner?.kind ?? 'Company',
      contactEmail: partner?.contactEmail ?? '',
      priceAdjustmentPercent: partner?.priceAdjustmentPercent ?? 0,
      commissionPercent: partner?.commissionPercent ?? 0,
      monthlyInvoicing: partner?.monthlyInvoicing ?? true,
      notifyPassengers: partner?.notifyPassengers ?? true,
      webhookUrl: partner?.webhookUrl ?? '',
      isActive: partner?.isActive ?? true,
    })
    this.editing.set(partner)
    if (partner?.webhookUrl) {
      this.api
        .deliveries(partner.id)
        .subscribe({ next: d => this.deliveries.set(d) })
    }
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched()
      return
    }
    const v = this.form.getRawValue()
    this.saving.set(true)
    this.formError.set(null)
    this.api
      .save(
        { ...v, name: v.name.trim(), webhookUrl: v.webhookUrl.trim() || null },
        this.editing()?.id
      )
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: saved => {
          this.load()
          // A new partner stays open so the API key can be created right away.
          if (!this.editing()) {
            this.editing.set(saved)
            this.notice.set(
              $localize`Partner saved. Create the API key below and send it to their developers.`
            )
          } else {
            this.editing.set(undefined)
          }
        },
        error: err => this.formError.set(problemMessage(err)),
      })
  }

  protected createKey(): void {
    const partner = this.editing()
    if (!partner) {
      return
    }
    this.api.createKey(partner.id).subscribe({
      next: key => {
        this.newKey.set(key.apiKey)
        this.toast.success(
          partner.apiKeyPrefix
            ? $localize`New key created; the old one no longer works.`
            : $localize`Key created.`
        )
        this.load()
      },
      error: err => this.notice.set(problemMessage(err)),
    })
  }

  protected revokeKey(): void {
    const partner = this.editing()
    if (partner) {
      this.api.revokeKey(partner.id).subscribe({
        next: () => {
          this.newKey.set(null)
          this.toast.success(
            $localize`Key revoked: the partner can no longer call the API.`
          )
          this.editing.set({ ...partner, apiKeyPrefix: null })
          this.load()
        },
        error: err => this.notice.set(problemMessage(err)),
      })
    }
  }

  protected showSecret(rotate = false): void {
    const partner = this.editing()
    if (partner) {
      this.api.webhookSecret(partner.id, rotate).subscribe({
        next: r => {
          this.secret.set(r.secret)
          if (rotate) {
            this.toast.success(
              $localize`New webhook secret: the partner must update it on their side.`
            )
          }
        },
        error: err => this.notice.set(problemMessage(err)),
      })
    }
  }

  protected copy(value: string): void {
    void navigator.clipboard?.writeText(value).then(
      () => this.toast.success($localize`Copied.`),
      () => this.toast.info($localize`Select the text and copy it.`)
    )
  }

  protected downloadStatement(): void {
    const partner = this.editing()
    const [year, month] = this.statementMonth.split('-').map(Number)
    if (partner && year && month) {
      this.api.statement(partner.id, year, month).subscribe({
        next: blob =>
          void saveCsvAsXlsx(
            blob,
            `statement-${partner.name}-${this.statementMonth}.xlsx`
          ),
        error: err => this.notice.set(problemMessage(err)),
      })
    }
  }

  protected syncBookingCom(): void {
    this.syncing.set(true)
    this.syncResult.set(null)
    this.api
      .syncBookingCom()
      .pipe(finalize(() => this.syncing.set(false)))
      .subscribe({
        next: r => {
          this.syncResult.set({ ok: r.errors === 0, message: this.describe(r) })
          // The first ride creates the "Booking.com" partner.
          this.load()
        },
        error: err =>
          this.syncResult.set({
            ok: false,
            message: $localize`Booking.com sync failed: ${problemMessage(err)}:reason:`,
          }),
      })
  }

  private describe(r: BookingComSyncResult): string {
    const summary = $localize`Booking.com: ${r.fetched}:fetched: rides checked, ${r.imported}:imported: new, ${r.amended}:amended: changed, ${r.cancelled}:cancelled: cancelled, ${r.accepted}:accepted: accepted, ${r.rejected}:rejected: rejected, ${r.driversSent}:drivers: drivers sent, ${r.eventsSent}:events: ride updates sent.`
    return r.errors > 0
      ? `${summary} ${$localize`Rides with an error: ${r.errors}:errors:. They are retried automatically.`}`
      : summary
  }

  private load(): void {
    this.loading.set(true)
    this.api
      .list()
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: list => this.partners.set(list),
        error: err => this.error.set(problemMessage(err)),
      })
  }
}
